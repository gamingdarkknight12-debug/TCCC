using UnityEngine;
using Cricket.Core.AI;
using Cricket.Core.Data;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;
using Cricket.Core.Fielding;
using Cricket.Core.Presentation;
using Cricket.Gameplay.Presentation;
using Cricket.Gameplay.Career;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Phase 3: a genuine two-innings match (team A bats and sets a target, team B chases it),
    /// with wides, no-balls + free hits, byes, stumping, and an AI opponent for whichever side
    /// isn't human - all built on the Phase 1/2 physics, resolution and fielding pipelines. See
    /// the README for what's still simplified (bowler rotation/limits, powerplays, DRS, and the
    /// Test format being a fixed-overs skeleton rather than genuine multi-day rules).
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        private enum State
        {
            WaitingForBowlerInput,
            BallInFlight,
            MatchComplete,
        }

        private enum InningsNumber
        {
            First,
            Second,
        }

        private const int BallsPerOver = 6;
        private const float AiBowlingThinkSecondsDefault = 0.6f;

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

        [Header("Team A")]
        [SerializeField] private string teamAName = "Team A";
        [SerializeField] private PlayerDefinition[] teamABattingOrder = System.Array.Empty<PlayerDefinition>();
        [SerializeField] private PlayerDefinition teamABowler;
        [SerializeField] private bool humanControlsTeamA = true;

        [Header("Team B")]
        [SerializeField] private string teamBName = "Team B";
        [SerializeField] private PlayerDefinition[] teamBBattingOrder = System.Array.Empty<PlayerDefinition>();
        [SerializeField] private PlayerDefinition teamBBowler;
        [SerializeField] private bool humanControlsTeamB = false;

        [Header("Shared data")]
        [SerializeField] private PlayerDefinition defaultFielder;
        [SerializeField] private PitchDefinition pitch;
        [SerializeField] private DifficultyDefinition difficulty;
        [SerializeField] private MatchFormatDefinition matchFormat;
        [SerializeField] private ShotDefinition[] shotDefinitions = System.Array.Empty<ShotDefinition>();
        [SerializeField] private DeliveryDefinition[] deliveryDefinitions = System.Array.Empty<DeliveryDefinition>();

        [Header("Tuning")]
        [SerializeField] private float autoLeaveMarginMeters = 1.5f;
        [SerializeField] private float aiBowlingThinkSeconds = AiBowlingThinkSecondsDefault;

        [Header("Phase 4 presentation (all optional - safe to leave unassigned)")]
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private ReplayController replayController;
        [SerializeField] private WagonWheelDisplay wagonWheel;
        [SerializeField] private CommentaryDisplay commentaryDisplay;

        [Header("Phase 5 career tracking (optional)")]
        [SerializeField] private CareerController careerController;

        private State _state = State.WaitingForBowlerInput;
        private readonly IRandomSource _random = new SystemRandomSource();

        private DeliveryEvaluationResult _currentEvaluation;
        private DeliveryDefinition _lastDeliveryDefinition;
        private bool _unplayedResolved;
        private bool _cosmeticFlightActive;
        private bool _noBallThisDelivery;
        private bool _freeHitActive;
        private float _aiActionTimer;

        private Vector3[] _fielderPositions;
        private PlayerDefinition[] _fielders;
        private PlayerDefinition _wicketkeeperPlayer;

        private InningsNumber _currentInnings;
        private int _firstInningsRuns;
        private int _firstInningsWickets;

        private PlayerDefinition[] _currentBattingOrder;
        private PlayerDefinition _currentBowler;
        private bool _battingIsHuman;
        private bool _bowlingIsHuman;

        private int _totalRuns;
        private int _wickets;
        private int _oversBowled;
        private int _ballsThisOver;
        private int _strikerIndex;
        private int _nonStrikerIndex;
        private int _nextBatterIndex;

        private PlayerDefinition CurrentStriker => _currentBattingOrder[_strikerIndex];
        private PlayerDefinition CurrentNonStriker => _currentBattingOrder[_nonStrikerIndex];

        private void Awake()
        {
            if (MatchSetupOptions.HasPendingSelection)
            {
                if (MatchSetupOptions.SelectedFormat != null) matchFormat = MatchSetupOptions.SelectedFormat;
                humanControlsTeamA = MatchSetupOptions.HumanControlsTeamA;
                humanControlsTeamB = MatchSetupOptions.HumanControlsTeamB;
                MatchSetupOptions.Clear();
            }

            Vector3[] outfield = StandardFieldLayout.GetOutfieldPositions();
            _fielderPositions = new Vector3[outfield.Length + 1];
            outfield.CopyTo(_fielderPositions, 0);
            _fielderPositions[outfield.Length] = StandardFieldLayout.WicketkeeperPosition();

            _wicketkeeperPlayer = defaultFielder;
            _fielders = new PlayerDefinition[_fielderPositions.Length];
            for (int i = 0; i < _fielders.Length; i++)
            {
                _fielders[i] = defaultFielder;
            }

            StartInnings(InningsNumber.First);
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
            if (_state == State.WaitingForBowlerInput && !_bowlingIsHuman)
            {
                _aiActionTimer -= Time.deltaTime;
                if (_aiActionTimer <= 0f)
                {
                    PerformAiDelivery();
                }
            }

            if (_state == State.BallInFlight)
            {
                TickBallInFlight();

                if (_state == State.BallInFlight && !_battingIsHuman)
                {
                    _aiActionTimer -= Time.deltaTime;
                    if (_aiActionTimer <= 0f)
                    {
                        PerformAiShot();
                    }
                }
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

        private void StartInnings(InningsNumber which)
        {
            _currentInnings = which;

            if (which == InningsNumber.First)
            {
                _currentBattingOrder = teamABattingOrder;
                _currentBowler = teamBBowler;
                _battingIsHuman = humanControlsTeamA;
                _bowlingIsHuman = humanControlsTeamB;
            }
            else
            {
                _currentBattingOrder = teamBBattingOrder;
                _currentBowler = teamABowler;
                _battingIsHuman = humanControlsTeamB;
                _bowlingIsHuman = humanControlsTeamA;
            }

            _totalRuns = 0;
            _wickets = 0;
            _oversBowled = 0;
            _ballsThisOver = 0;
            _strikerIndex = 0;
            _nonStrikerIndex = Mathf.Min(1, _currentBattingOrder.Length - 1);
            _nextBatterIndex = 2;
            _freeHitActive = false;
            _noBallThisDelivery = false;

            scoreboard?.UpdateScore(_totalRuns, _wickets, _oversBowled, _ballsThisOver);
            wagonWheel?.Clear();

            _state = State.WaitingForBowlerInput;
            batting.ResetForNextDelivery();
            bowling.ResetForNextDelivery();
            cameraRig?.ShowBowlerEndView();

            if (!_bowlingIsHuman)
            {
                _aiActionTimer = aiBowlingThinkSeconds;
            }
        }

        private void TickBallInFlight()
        {
            ball.Tick(Time.deltaTime);

            float contactPlaneZ = batting.ContactPlaneZ;
            if (!_unplayedResolved && ball.Simulator.Position.z >= contactPlaneZ + autoLeaveMarginMeters)
            {
                HandleUnplayedBall();
            }
        }

        private void HandleDeliveryCommitted(DeliveryPlan plan)
        {
            if (!_bowlingIsHuman || _state != State.WaitingForBowlerInput) return;
            ResolveDelivery(plan);
        }

        private void PerformAiDelivery()
        {
            if (_bowlingIsHuman || _state != State.WaitingForBowlerInput) return;
            DeliveryPlan plan = BowlingAI.Decide(deliveryDefinitions, difficulty, _random);
            ResolveDelivery(plan);
        }

        private void ResolveDelivery(DeliveryPlan plan)
        {
            _noBallThisDelivery = false;

            _currentEvaluation = BowlingAccuracyEvaluator.Evaluate(
                plan, _currentBowler, pitch, difficulty, CurrentStriker.battingHand, _random);
            _lastDeliveryDefinition = plan.Delivery;

            if (_currentEvaluation.IsWide)
            {
                _totalRuns += 1;
                resultDisplay.ShowDelivery(_currentEvaluation);
                resultDisplay.ShowRuns(1);
                AdvanceBall(legalDelivery: false);
                return;
            }

            resultDisplay.ShowDelivery(_currentEvaluation);
            bowlerVisual?.SetFace(_currentBowler);
            bowlerVisual?.PlayBowlingAction(_currentBowler.bowlingStyle, plan.RoundTheWicket);
            strikerVisual?.SetFace(CurrentStriker);
            ball.BeginDelivery(_currentEvaluation.Physics);
            cameraRig?.FollowBall();

            _unplayedResolved = false;
            _noBallThisDelivery = _currentEvaluation.IsNoBall;
            if (_noBallThisDelivery)
            {
                _totalRuns += 1;
            }

            _state = State.BallInFlight;
            if (!_battingIsHuman)
            {
                float flightTime = PitchGeometry.PitchLength / Mathf.Max(1f, _currentEvaluation.ReleaseSpeedMetersPerSecond);
                _aiActionTimer = Mathf.Clamp(flightTime * 0.65f, 0.2f, 1.2f);
            }
        }

        private void HandleShotCommitted(ShotInput input)
        {
            if (!_battingIsHuman || _state != State.BallInFlight) return;
            ResolveShot(input);
        }

        private void PerformAiShot()
        {
            if (_battingIsHuman || _state != State.BallInFlight) return;
            ShotInput input = BattingAI.Decide(
                CurrentStriker, difficulty, _currentEvaluation.ActualLine, _currentEvaluation.ActualLength, shotDefinitions, _random);
            ResolveShot(input);
        }

        private void ResolveShot(ShotInput input)
        {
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
                if (!_freeHitActive)
                {
                    HandleWicket(outcome.Dismissal, strikerIsOut: true);
                }

                ball.Stop();
                AdvanceBall(legalDelivery: true);
                return;
            }

            if (outcome.ExitVelocity.sqrMagnitude > 0.01f)
            {
                ResolveHitBall(outcome);
                return;
            }

            if (!_freeHitActive && DismissalChecks.TryStumping(input.Footwork, _lastDeliveryDefinition.style, _wicketkeeperPlayer, _random))
            {
                resultDisplay.ShowDismissal(DismissalType.Stumped);
                HandleWicket(DismissalType.Stumped, strikerIsOut: true);
                ball.Stop();
                AdvanceBall(legalDelivery: true);
                return;
            }

            ResolveByes();
        }

        private void HandleUnplayedBall()
        {
            _unplayedResolved = true;

            var outcome = ShotOutcome.Create(ContactResult.Leave, TimingResult.TooLate, Vector3.zero, false, DismissalType.None);
            resultDisplay.ShowShotOutcome(outcome);

            Footwork footwork = _battingIsHuman ? batting.CurrentFootwork : Footwork.FrontFoot;
            if (!_freeHitActive && DismissalChecks.TryStumping(footwork, _lastDeliveryDefinition.style, _wicketkeeperPlayer, _random))
            {
                resultDisplay.ShowDismissal(DismissalType.Stumped);
                HandleWicket(DismissalType.Stumped, strikerIsOut: true);
                ball.Stop();
                AdvanceBall(legalDelivery: true);
                return;
            }

            ResolveByes();
        }

        private void ResolveHitBall(ShotOutcome outcome)
        {
            Vector3 origin = new Vector3(0f, 0.8f, batting.ContactPlaneZ);
            FieldingOutcome fielding = FieldingResolver.Resolve(origin, outcome.ExitVelocity, _fielderPositions, _fielders, _random);
            audioManager?.PlayBatHit();

            if (fielding.WasCaught && !_freeHitActive)
            {
                resultDisplay.ShowDismissal(DismissalType.Caught);
                HandleWicket(DismissalType.Caught, strikerIsOut: true);
            }
            else if (!fielding.WasCaught)
            {
                RunningOutcome running = ApplyRunningOutcome(fielding);
                ShowScoringPresentation(outcome.ExitVelocity, fielding, running);
            }

            ball.BeginPostShotFlight(origin, outcome.ExitVelocity);
            _cosmeticFlightActive = true;
            AdvanceBall(legalDelivery: true);
        }

        private void ShowScoringPresentation(Vector3 exitVelocity, FieldingOutcome fielding, RunningOutcome running)
        {
            bool isSix = fielding.IsBoundary && fielding.BoundaryRuns == 6;
            bool isFour = fielding.IsBoundary && fielding.BoundaryRuns == 4;

            if (isSix) audioManager?.PlayBoundarySix();
            else if (isFour) audioManager?.PlayBoundaryFour();

            commentaryDisplay?.ShowLine(CommentaryGenerator.ForScoringShot(running.RunsCompleted, isFour, isSix, _random));

            if (wagonWheel != null)
            {
                float angleDeg = PitchGeometry.AngleDegFromDirection(exitVelocity);
                float distance = Vector3.Distance(fielding.InterceptionPoint, PitchGeometry.PitchCenter);
                ShotMarkerKind kind = isSix ? ShotMarkerKind.Six : isFour ? ShotMarkerKind.Four : ShotMarkerKind.Runs;
                wagonWheel.AddShot(angleDeg, distance, kind);
            }
        }

        private void ResolveByes()
        {
            Vector3 origin = ball.Simulator.Position;
            Vector3 velocity = ball.Simulator.Velocity;

            if (velocity.sqrMagnitude >= 0.01f)
            {
                FieldingOutcome fielding = FieldingResolver.Resolve(origin, velocity, _fielderPositions, _fielders, _random);
                if (!fielding.WasCaught)
                {
                    ApplyRunningOutcome(fielding);
                }

                ball.BeginPostShotFlight(origin, velocity);
                _cosmeticFlightActive = true;
            }
            else
            {
                ball.Stop();
            }

            AdvanceBall(legalDelivery: true);
        }

        private RunningOutcome ApplyRunningOutcome(FieldingOutcome fielding)
        {
            RunningOutcome running = RunningResolver.Resolve(fielding, CurrentStriker, CurrentNonStriker, _random);
            _totalRuns += running.RunsCompleted;
            resultDisplay.ShowRuns(running.RunsCompleted);

            if (running.IsRunOut)
            {
                resultDisplay.ShowDismissal(DismissalType.RunOut);
                HandleWicket(DismissalType.RunOut, running.BatterRunOut == RunOutBatter.Striker);
            }
            else if (running.RunsCompleted % 2 == 1)
            {
                SwapStrike();
            }

            return running;
        }

        private void HandleWicket(DismissalType dismissal, bool strikerIsOut)
        {
            _wickets++;
            audioManager?.PlayWicketFall();
            commentaryDisplay?.ShowLine(CommentaryGenerator.ForDismissal(dismissal, _random));
            replayController?.PlayReplay(ball.RecordedPath, cameraRig);

            if (_nextBatterIndex < _currentBattingOrder.Length)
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
            _freeHitActive = legalDelivery && _noBallThisDelivery;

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

            if (_currentInnings == InningsNumber.Second && _totalRuns > _firstInningsRuns)
            {
                EndMatch(secondTeamWon: true);
                return;
            }

            bool allOut = _wickets >= _currentBattingOrder.Length - 1;
            bool oversComplete = matchFormat != null && _oversBowled >= matchFormat.oversPerInnings;

            if (allOut || oversComplete)
            {
                if (_currentInnings == InningsNumber.First)
                {
                    _firstInningsRuns = _totalRuns;
                    _firstInningsWickets = _wickets;
                    StartInnings(InningsNumber.Second);
                }
                else
                {
                    EndMatch(secondTeamWon: _totalRuns > _firstInningsRuns);
                }

                return;
            }

            _state = State.WaitingForBowlerInput;
            batting.ResetForNextDelivery();
            bowling.ResetForNextDelivery();

            if (replayController == null || !replayController.IsPlaying)
            {
                cameraRig?.ShowBowlerEndView();
            }

            if (!_bowlingIsHuman)
            {
                _aiActionTimer = aiBowlingThinkSeconds;
            }
        }

        private void EndMatch(bool secondTeamWon)
        {
            _state = State.MatchComplete;
            bool tied = _totalRuns == _firstInningsRuns;

            string summary = tied ? "Match tied" : (secondTeamWon ? $"{teamBName} win" : $"{teamAName} win");

            scoreboard?.ShowFinal(_totalRuns, _wickets);
            Debug.Log($"Match complete: {teamAName} {_firstInningsRuns} vs {teamBName} {_totalRuns}/{_wickets}. {summary}.");

            if (careerController != null && humanControlsTeamA != humanControlsTeamB)
            {
                int humanRunsScored = humanControlsTeamA ? _firstInningsRuns : _totalRuns;
                int humanWicketsTaken = humanControlsTeamA ? _wickets : _firstInningsWickets;
                bool humanWon = !tied && (humanControlsTeamA ? !secondTeamWon : secondTeamWon);
                careerController.RecordMatchResult(humanRunsScored, humanWicketsTaken, humanWon);
            }
        }
    }
}
