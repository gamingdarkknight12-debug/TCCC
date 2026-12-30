using UnityEngine;

namespace Cricket.Core.BallPhysics
{
    /// <summary>
    /// Deterministic ball flight simulation: gravity, drag and swing pre-first-bounce; every
    /// ground crossing applies pace-retention/restitution so the ball keeps bouncing (and
    /// eventually settles) realistically instead of phasing through the pitch, but seam/spin
    /// deviation and the pre-bounce swing accel only ever apply around the first bounce, matching
    /// a real delivery. Pure C# - advance it with Step(dt) from a MonoBehaviour's FixedUpdate, or
    /// from an EditMode test with fixed dt values, with identical results either way.
    /// </summary>
    public sealed class BallTrajectorySimulator
    {
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool HasBounced { get; private set; }
        public Vector3 BouncePosition { get; private set; }
        public float ElapsedTime { get; private set; }

        private BallPhysicsConfig _config;
        private DeliveryParameters _delivery;
        private float _groundY;

        public void Initialize(DeliveryParameters delivery, BallPhysicsConfig config, float groundY = 0f)
        {
            _delivery = delivery;
            _config = config;
            _groundY = groundY;

            Position = delivery.ReleasePosition;
            Velocity = delivery.ReleaseVelocity;
            HasBounced = false;
            BouncePosition = Vector3.zero;
            ElapsedTime = 0f;
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;

            ElapsedTime += dt;

            Vector3 accel = new Vector3(0f, -_config.Gravity, 0f);
            if (!HasBounced)
            {
                accel.x += _delivery.SwingAccel;
            }

            accel -= Velocity * _config.DragCoefficient;

            Vector3 nextVelocity = Velocity + accel * dt;
            Vector3 nextPosition = Position + Velocity * dt + 0.5f * accel * dt * dt;

            float groundLevel = _groundY + _config.BallRadius;
            bool crossesGround = nextPosition.y <= groundLevel && Velocity.y < 0f;

            if (crossesGround)
            {
                float verticalTravel = Position.y - nextPosition.y;
                float overshoot = groundLevel - nextPosition.y;
                float frac = verticalTravel > 0.0001f ? Mathf.Clamp01(1f - overshoot / verticalTravel) : 1f;

                Vector3 bouncePoint = Vector3.Lerp(Position, nextPosition, frac);
                Vector3 velocityAtBounce = Vector3.Lerp(Velocity, nextVelocity, frac);

                bool isFirstBounce = !HasBounced;
                float lateralKick = isFirstBounce ? (_delivery.SeamKick + _delivery.SpinKick) : 0f;

                Position = bouncePoint;
                BouncePosition = bouncePoint;
                HasBounced = true;

                Velocity = new Vector3(
                    velocityAtBounce.x * _delivery.PaceRetention + lateralKick,
                    -velocityAtBounce.y * _delivery.BounceRestitution,
                    velocityAtBounce.z * _delivery.PaceRetention);

                float remaining = dt * (1f - frac);
                if (remaining > 0f)
                {
                    Position += Velocity * remaining;
                }
            }
            else
            {
                Position = nextPosition;
                Velocity = nextVelocity;
            }
        }

        public bool HasReachedPlane(float z)
        {
            return Position.z >= z;
        }

        public bool HasLanded(float groundToleranceY = 0.02f)
        {
            return HasBounced && Position.y <= _groundY + _config.BallRadius + groundToleranceY && Velocity.y <= 0f;
        }
    }
}
