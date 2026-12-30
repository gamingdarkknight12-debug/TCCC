using UnityEngine;
using Cricket.Core.Data;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Phase 1 "nets" loop: bowler delivers, ball flies down, batter plays a shot (or doesn't),
    /// the outcome and shot distance are shown, then it instantly resets for the next ball.
    /// </summary>
    public class NetsMatchController : MonoBehaviour
    {
        private enum State
        {
            WaitingForBowlerInput,
            BallInFlight,
            PostShotFlight,
        }

        [Header("References")]
        [SerializeField] private BallController ball;
        [SerializeField] private BattingController batting;
        [SerializeField] private BowlingController bowling;
        [SerializeField] private ResultDisplay resultDisplay;
        [SerializeField] private CameraRig cameraRig;

        [Header("Visuals (optional - safe to leave unassigned)")]
        [SerializeField] private PlayerVisual bowlerVisual;
        [SerializeField] private PlayerVisual batterVisual;

        [Header("Data")]
        [SerializeField] private PlayerDefinition batter;
        [SerializeField] private PlayerDefinition bowlerPlayer;
        [SerializeField] private PitchDefinition pitch;
        [SerializeField] private DifficultyDefinition difficulty;
        [SerializeField] private ShotDefinition[] shotDefinitions = System.Array.Empty<ShotDefinition>();

        [Header("Tuning")]
        [SerializeField] private float autoLeaveMarginMeters = 1.5f;

        private State _state = State.WaitingForBowlerInput;
        private DeliveryEvaluationResult _currentEvaluation;
        private Vector3 _contactOrigin;
        private bool _unplayedResolved;
        private readonly IRandomSource _random = new SystemRandomSource();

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
            switch (_state)
            {
                case State.BallInFlight:
                    TickBallInFlight();
                    break;
                case State.PostShotFlight:
                    TickPostShotFlight();
                    break;
            }
        }

        private void TickBallInFlight()
        {
            ball.Tick(Time.deltaTime);

            float contactPlaneZ = batting.ContactPlaneZ;
            if (!_unplayedResolved && ball.Simulator.Position.z >= contactPlaneZ + autoLeaveMarginMeters)
            {
                _unplayedResolved = true;
                var outcome = ShotOutcome.Create(ContactResult.Leave, TimingResult.TooLate, Vector3.zero, false, DismissalType.None);
                resultDisplay.ShowShotOutcome(outcome);
                ball.Stop();
                ResetForNextBall();
            }
        }

        private void TickPostShotFlight()
        {
            ball.Tick(Time.deltaTime);

            if (ball.Simulator.HasLanded())
            {
                Vector3 landing = ball.Simulator.Position;
                float distance = Vector2.Distance(
                    new Vector2(_contactOrigin.x, _contactOrigin.z),
                    new Vector2(landing.x, landing.z));

                resultDisplay.ShowShotDistance(distance);
                ball.Stop();
                ResetForNextBall();
            }
        }

        private void HandleDeliveryCommitted(DeliveryPlan plan)
        {
            if (_state != State.WaitingForBowlerInput) return;

            _currentEvaluation = BowlingAccuracyEvaluator.Evaluate(
                plan, bowlerPlayer, pitch, difficulty, batter != null ? batter.battingHand : BatsHand.Right, _random);
            _lastDeliveryDefinition = plan.Delivery;

            resultDisplay.ShowDelivery(_currentEvaluation);
            bowlerVisual?.SetFace(bowlerPlayer);
            bowlerVisual?.PlayBowlingAction(bowlerPlayer != null ? bowlerPlayer.bowlingStyle : BowlingStyle.Pace, plan.RoundTheWicket);
            batterVisual?.SetFace(batter);
            ball.BeginDelivery(_currentEvaluation.Physics);
            cameraRig?.FollowBall();

            _unplayedResolved = false;
            _state = State.BallInFlight;
        }

        private void HandleShotCommitted(ShotInput input)
        {
            if (_state != State.BallInFlight) return;

            _unplayedResolved = true;
            batterVisual?.PlayBattingSwing();

            ShotDefinition shotDefinition = FindShotDefinition(input.ShotType);
            if (shotDefinition == null)
            {
                Debug.LogError($"No ShotDefinition asset configured for {input.ShotType}. Run Cricket > Generate Default Data Assets.");
                ResetForNextBall();
                return;
            }

            var context = new ShotResolutionContext
            {
                Input = input,
                Shot = shotDefinition,
                Delivery = _lastDeliveryDefinition,
                ActualLine = _currentEvaluation.ActualLine,
                ActualLength = _currentEvaluation.ActualLength,
                Batter = batter,
                Difficulty = difficulty,
                BattingHand = batter != null ? batter.battingHand : BatsHand.Right,
                BallSpeedAtContact = ball.Simulator.Velocity.magnitude,
            };

            ShotOutcome outcome = ShotResolver.Resolve(context, _random);
            resultDisplay.ShowShotOutcome(outcome);

            if (outcome.ExitVelocity.sqrMagnitude > 0.01f)
            {
                _contactOrigin = new Vector3(0f, 0.8f, batting.ContactPlaneZ);
                ball.BeginPostShotFlight(_contactOrigin, outcome.ExitVelocity);
                _state = State.PostShotFlight;
            }
            else
            {
                ball.Stop();
                ResetForNextBall();
            }
        }

        private DeliveryDefinition _lastDeliveryDefinition;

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

        private void ResetForNextBall()
        {
            _state = State.WaitingForBowlerInput;
            batting.ResetForNextDelivery();
            bowling.ResetForNextDelivery();
            cameraRig?.ShowBowlerEndView();
        }
    }
}
