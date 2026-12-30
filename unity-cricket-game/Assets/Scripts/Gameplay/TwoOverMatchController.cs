using UnityEngine;
using Cricket.Core.Data;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;
using Cricket.Core.Fielding;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Phase 2: a complete 2-over match with fielding, running between wickets and dismissals,
    /// built directly on the Phase 1 batting/bowling/ball-physics pieces. Running is resolved
    /// automatically (see RunningResolver) rather than with interactive call/cancel/complete
    /// controls - that's a known simplification, not pretended to be the full spec.
    /// </summary>
    public class TwoOverMatchController : MonoBehaviour
    {
        private enum State
        {
            WaitingForBowlerInput,
            BallInFlight,
            MatchComplete,
        }

        private const int OversInMatch = 2;
        private const int BallsPerOver = 6;

        [Header("References")]
        [SerializeField] private BallController ball;
        [SerializeField] private BattingController batting;
        [SerializeField] private BowlingController bowling;
        [SerializeField] private ResultDisplay resultDisplay;
        [SerializeField] private ScoreboardDisplay scoreboard;
        [SerializeField] private CameraRig cameraRig;

        [Header("Visuals (optional - safe to leave unassigned)")]
        [SerializeField] private PlayerVisual bowlerVisual;
        [SerializeField] private PlayerVisual strikerVisual;

        [Header("Data")]
        [SerializeField] private PlayerDefinition[] battingOrder = System.Array.Empty<PlayerDefinition>();
        [SerializeField] private PlayerDefinition bowlerPlayer;
        [SerializeField] private PlayerDefinition defaultFielder;
        [SerializeField] private PitchDefinition pitch;
        [SerializeField] private DifficultyDefinition difficulty;
        [SerializeField] private ShotDefinition[] shotDefinitions = System.Array.Empty<ShotDefinition>();

        [Header("Tuning")]
        [SerializeField] private float autoLeaveMarginMeters = 1.5f;

        private State _state = State.WaitingForBowlerInput;
        private readonly IRandomSource _random = new SystemRandomSource();

        private DeliveryEvaluationResult _currentEvaluation;
        private DeliveryDefinition _lastDeliveryDefinition;
        private Vector3 _contactOrigin;
        private bool _unplayedResolved;
        private bool _cosmeticFlightActive;

        private Vector3[] _fielderPositions;
        private PlayerDefinition[] _fielders;

        private int _totalRuns;
        private int _wickets;
        private int _oversBowled;
        private int _ballsThisOver;
        private int _strikerIndex;
        private int _nonStrikerIndex;
        private int _nextBatterIndex;

        private PlayerDefinition CurrentStriker => battingOrder[_strikerIndex];
        private PlayerDefinition CurrentNonStriker => battingOrder[_nonStrikerIndex];

        private void Awake()
        {
            _strikerIndex = 0;
            _nonStrikerIndex = Mathf.Min(1, battingOrder.Length - 1);
            _nextBatterIndex = 2;

            Vector3[] outfield = StandardFieldLayout.GetOutfieldPositions();
            _fielderPositions = new Vector3[outfield.Length + 1];
            outfield.CopyTo(_fielderPositions, 0);
            _fielderPositions[outfield.Length] = StandardFieldLayout.WicketkeeperPosition();

            _fielders = new PlayerDefinition[_fielderPositions.Length];
            for (int i = 0; i < _fielders.Length; i++)
            {
                _fielders[i] = defaultFielder;
            }
        }

        private void OnEnable()
        {
            if (bowling != null) bowling.OnDeliveryCommitted += HandleDeliveryCommitted;
            if (batting != null) batting.OnShotCommitted += HandleShotCommitted;
        }

        private void OnDisable()
        {
            if (bowling != null) bowling.OnDeliveryCommitted -= HandleDeliveryCommitted;
            if (batting != null) batting.OnShotCommitted -= HandleShotCommitted;
        }

        private void Update()
        {
            if (_state == State.BallInFlight)
            {
                TickBallInFlight();
            }

            if (_cosmeticFlightActive)
            {
                ball.Tick(Time.deltaTime);
                if (ball.Simulator.HasLanded())
                {
                    _cosmeticFlightActive = false;
                    ball.Stop();
                }
            }
        }

        private void TickBallInFlight()
        {
            ball.Tick(Time.deltaTime);

            float contactPlaneZ = batting.ContactPlaneZ;
            if (!_unplayedResolved && ball.Simulator.Position.z >= contactPlaneZ + autoLeaveMarginMeters)
            {
                _unplayedResolved = true;
                resultDisplay.ShowShotOutcome(ShotOutcome.Create(ContactResult.Leave, TimingResult.TooLate, Vector3.zero, false, DismissalType.None));
                ball.Stop();
                AdvanceBall(legalDelivery: true);
            }
        }

        private void HandleDeliveryCommitted(DeliveryPlan plan)
        {
            if (_state != State.WaitingForBowlerInput) return;

            _currentEvaluation = BowlingAccuracyEvaluator.Evaluate(
                plan, bowlerPlayer, pitch, difficulty, CurrentStriker.battingHand, _random);
            _lastDeliveryDefinition = plan.Delivery;

            resultDisplay.ShowDelivery(_currentEvaluation);
            bowlerVisual?.SetFace(bowlerPlayer);
            bowlerVisual?.PlayBowlingAction(bowlerPlayer.bowlingStyle, plan.RoundTheWicket);
            strikerVisual?.SetFace(CurrentStriker);
            ball.BeginDelivery(_currentEvaluation.Physics);
            cameraRig?.FollowBall();

            _unplayedResolved = false;
            _state = State.BallInFlight;
        }

        private void HandleShotCommitted(ShotInput input)
        {
            if (_state != State.BallInFlight) return;

            _unplayedResolved = true;
            strikerVisual?.PlayBattingSwing();

            ShotDefinition shotDefinition = FindShotDefinition(input.ShotType);
            if (shotDefinition == null)
            {
                Debug.LogError($"No ShotDefinition asset configured for {input.ShotType}.");
                AdvanceBall(legalDelivery: true);
                return;
            }

            var context = new ShotResolutionContext
            {
                Input = input,
                Shot = shotDefinition,
                Delivery = _lastDeliveryDefinition,
                ActualLine = _currentEvaluation.ActualLine,
                ActualLength = _currentEvaluation.ActualLength,
                Batter = CurrentStriker,
                Difficulty = difficulty,
                BattingHand = CurrentStriker.battingHand,
                BallSpeedAtContact = ball.Simulator.Velocity.magnitude,
            };

            ShotOutcome outcome = ShotResolver.Resolve(context, _random);
            resultDisplay.ShowShotOutcome(outcome);

            if (outcome.IsWicket)
            {
                HandleWicket(outcome.Dismissal, strikerIsOut: true);
                ball.Stop();
                AdvanceBall(legalDelivery: true);
                return;
            }

            if (outcome.ExitVelocity.sqrMagnitude > 0.01f)
            {
                _contactOrigin = new Vector3(0f, 0.8f, batting.ContactPlaneZ);
                FieldingOutcome fielding = FieldingResolver.Resolve(_contactOrigin, outcome.ExitVelocity, _fielderPositions, _fielders, _random);

                if (fielding.WasCaught)
                {
                    resultDisplay.ShowDismissal(DismissalType.Caught);
                    HandleWicket(DismissalType.Caught, strikerIsOut: true);
                }
                else
                {
                    RunningOutcome running = RunningResolver.Resolve(fielding, CurrentStriker, CurrentNonStriker, _random);
                    _totalRuns += running.RunsCompleted;
                    resultDisplay.ShowRuns(running.RunsCompleted);

                    if (running.IsRunOut)
                    {
                        bool strikerOut = running.BatterRunOut == RunOutBatter.Striker;
                        resultDisplay.ShowDismissal(DismissalType.RunOut);
                        HandleWicket(DismissalType.RunOut, strikerOut);
                    }
                    else if (running.RunsCompleted % 2 == 1)
                    {
                        SwapStrike();
                    }
                }

                ball.BeginPostShotFlight(_contactOrigin, outcome.ExitVelocity);
                _cosmeticFlightActive = true;
                AdvanceBall(legalDelivery: true);
            }
            else
            {
                ball.Stop();
                AdvanceBall(legalDelivery: true);
            }
        }

        private void HandleWicket(DismissalType dismissal, bool strikerIsOut)
        {
            _wickets++;

            if (_nextBatterIndex < battingOrder.Length)
            {
                if (strikerIsOut)
                {
                    _strikerIndex = _nextBatterIndex;
                }
                else
                {
                    _nonStrikerIndex = _nextBatterIndex;
                }

                _nextBatterIndex++;
            }
        }

        private void SwapStrike()
        {
            (_strikerIndex, _nonStrikerIndex) = (_nonStrikerIndex, _strikerIndex);
        }

        private ShotDefinition FindShotDefinition(ShotType shotType)
        {
            foreach (var shot in shotDefinitions)
            {
                if (shot != null && shot.shotType == shotType)
                {
                    return shot;
                }
            }

            return null;
        }

        private void AdvanceBall(bool legalDelivery)
        {
            if (legalDelivery)
            {
                _ballsThisOver++;
                if (_ballsThisOver >= BallsPerOver)
                {
                    _ballsThisOver = 0;
                    _oversBowled++;
                    SwapStrike();
                }
            }

            scoreboard?.UpdateScore(_totalRuns, _wickets, _oversBowled, _ballsThisOver);

            bool allOut = _wickets >= battingOrder.Length - 1;
            bool oversComplete = _oversBowled >= OversInMatch;

            if (allOut || oversComplete)
            {
                _state = State.MatchComplete;
                scoreboard?.ShowFinal(_totalRuns, _wickets);
                return;
            }

            _state = State.WaitingForBowlerInput;
            batting.ResetForNextDelivery();
            bowling.ResetForNextDelivery();
            cameraRig?.ShowBowlerEndView();
        }
    }
}
