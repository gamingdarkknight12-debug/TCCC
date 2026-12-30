using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Cricket.Core.Data;
using Cricket.Core.Batting;

namespace Cricket.Gameplay
{
    public class BattingController : MonoBehaviour
    {
        [Serializable]
        public struct ShotTypeBinding
        {
            public InputActionReference action;
            public ShotType shotType;
        }

        [Header("References")]
        [SerializeField] private BallController ball;
        [SerializeField] private float contactPlaneZ = PitchGeometry.PitchLength - 1.0f;

        [Header("Input")]
        [SerializeField] private InputActionReference toggleFootworkAction;
        [SerializeField] private InputActionReference aimAction;
        [SerializeField] private InputActionReference playShotAction;
        [SerializeField] private ShotTypeBinding[] shotTypeBindings = Array.Empty<ShotTypeBinding>();

        public Footwork CurrentFootwork { get; private set; } = Footwork.FrontFoot;
        public ShotType CurrentShotType { get; private set; } = ShotType.Defence;
        public float ContactPlaneZ => contactPlaneZ;

        public event Action<ShotInput> OnShotCommitted;

        private void OnEnable()
        {
            if (toggleFootworkAction != null)
            {
                toggleFootworkAction.action.performed += HandleToggleFootwork;
                toggleFootworkAction.action.Enable();
            }

            if (aimAction != null)
            {
                aimAction.action.Enable();
            }

            if (playShotAction != null)
            {
                playShotAction.action.performed += HandlePlayShot;
                playShotAction.action.Enable();
            }

            foreach (var binding in shotTypeBindings)
            {
                if (binding.action == null) continue;
                var capturedShotType = binding.shotType;
                binding.action.action.performed += _ => CurrentShotType = capturedShotType;
                binding.action.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (toggleFootworkAction != null)
            {
                toggleFootworkAction.action.performed -= HandleToggleFootwork;
            }

            if (playShotAction != null)
            {
                playShotAction.action.performed -= HandlePlayShot;
            }
        }

        public void ResetForNextDelivery()
        {
            CurrentShotType = ShotType.Defence;
            CurrentFootwork = Footwork.FrontFoot;
        }

        private void HandleToggleFootwork(InputAction.CallbackContext context)
        {
            CurrentFootwork = CurrentFootwork switch
            {
                Footwork.FrontFoot => Footwork.BackFoot,
                Footwork.BackFoot => Footwork.AdvanceDownPitch,
                _ => Footwork.FrontFoot,
            };
        }

        private void HandlePlayShot(InputAction.CallbackContext context)
        {
            if (ball == null || !ball.IsActive) return;

            Vector2 aim = aimAction != null ? aimAction.action.ReadValue<Vector2>() : Vector2.up;
            float aimAngleDeg = aim.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg
                : 0f;

            float timingErrorSeconds = ComputeTimingError();

            var input = new ShotInput
            {
                Footwork = CurrentFootwork,
                ShotType = CurrentShotType,
                AimAngleDeg = aimAngleDeg,
                TimingErrorSeconds = timingErrorSeconds,
            };

            OnShotCommitted?.Invoke(input);
        }

        private float ComputeTimingError()
        {
            Vector3 position = ball.Simulator.Position;
            Vector3 velocity = ball.Simulator.Velocity;

            if (Mathf.Abs(velocity.z) < 0.01f)
            {
                return position.z >= contactPlaneZ ? 1f : -1f;
            }

            float timeToContact = (contactPlaneZ - position.z) / velocity.z;
            return -timeToContact;
        }
    }
}
