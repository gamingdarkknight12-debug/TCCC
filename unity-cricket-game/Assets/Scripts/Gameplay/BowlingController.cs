using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Cricket.Core.Data;
using Cricket.Core.Bowling;

namespace Cricket.Gameplay
{
    public class BowlingController : MonoBehaviour
    {
        [Serializable]
        public struct DeliveryBinding
        {
            public InputActionReference action;
            public DeliveryDefinition delivery;
        }

        [Header("Input")]
        [SerializeField] private InputActionReference aimAction;
        [SerializeField] private InputActionReference toggleRoundTheWicketAction;
        [SerializeField] private InputActionReference confirmDeliveryAction;
        [SerializeField] private DeliveryBinding[] deliveryBindings = Array.Empty<DeliveryBinding>();

        [Header("Power meter")]
        [SerializeField] private float meterSpeedScale = 1f;

        public DeliveryDefinition CurrentDelivery { get; private set; }
        public bool RoundTheWicket { get; private set; }
        public float MeterValue { get; private set; }
        public BallLine CurrentAimLine { get; private set; } = BallLine.Stump;
        public BallLength CurrentAimLength { get; private set; } = BallLength.Good;

        public event Action<DeliveryPlan> OnDeliveryCommitted;

        private bool _meterRunning;

        private void OnEnable()
        {
            if (deliveryBindings.Length > 0)
            {
                CurrentDelivery = deliveryBindings[0].delivery;
            }

            if (aimAction != null)
            {
                aimAction.action.Enable();
            }

            if (toggleRoundTheWicketAction != null)
            {
                toggleRoundTheWicketAction.action.performed += HandleToggleRoundTheWicket;
                toggleRoundTheWicketAction.action.Enable();
            }

            if (confirmDeliveryAction != null)
            {
                confirmDeliveryAction.action.performed += HandleConfirmDelivery;
                confirmDeliveryAction.action.Enable();
            }

            foreach (var binding in deliveryBindings)
            {
                if (binding.action == null) continue;
                var capturedDelivery = binding.delivery;
                binding.action.action.performed += _ => CurrentDelivery = capturedDelivery;
                binding.action.action.Enable();
            }

            _meterRunning = true;
        }

        private void OnDisable()
        {
            if (toggleRoundTheWicketAction != null)
            {
                toggleRoundTheWicketAction.action.performed -= HandleToggleRoundTheWicket;
            }

            if (confirmDeliveryAction != null)
            {
                confirmDeliveryAction.action.performed -= HandleConfirmDelivery;
            }
        }

        private void Update()
        {
            if (!_meterRunning) return;

            MeterValue = Mathf.PingPong(Time.time * meterSpeedScale, 1f);

            if (aimAction != null)
            {
                Vector2 aim = aimAction.action.ReadValue<Vector2>();
                float markerX = Mathf.Clamp(aim.x, -1f, 1f) * 1.4f;
                float lengthT = Mathf.Clamp01((aim.y + 1f) * 0.5f);
                float distanceFromBatterStumps = Mathf.Lerp(0.3f, 12f, lengthT);

                CurrentAimLine = PitchGeometry.ClassifyLine(markerX);
                CurrentAimLength = PitchGeometry.ClassifyLength(distanceFromBatterStumps);
            }
        }

        public void ResetForNextDelivery()
        {
            _meterRunning = true;
        }

        private void HandleToggleRoundTheWicket(InputAction.CallbackContext context)
        {
            RoundTheWicket = !RoundTheWicket;
        }

        private void HandleConfirmDelivery(InputAction.CallbackContext context)
        {
            if (CurrentDelivery == null || !_meterRunning) return;

            _meterRunning = false;

            var plan = new DeliveryPlan
            {
                Delivery = CurrentDelivery,
                AimLine = CurrentAimLine,
                AimLength = CurrentAimLength,
                RoundTheWicket = RoundTheWicket,
                MeterTiming = MeterValue,
            };

            OnDeliveryCommitted?.Invoke(plan);
        }
    }
}
