using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Smoothly oscillating or rotating arena platform.
    /// Runs before QuakeMovement (-50) so DeltaPosition & CurrentVelocity are exact each frame.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 moveOffset = Vector3.zero;
        public float cycleSpeed = 0.25f;
        public float phaseOffset = 0f;
        public float rotateSpeedY = 0f;

        public Vector3 DeltaPosition { get; private set; }
        public Vector3 CurrentVelocity { get; private set; }

        private Vector3 _originPos;
        private float _elapsed;

        private void Awake()
        {
            _originPos = transform.localPosition;
        }

        public void ResetCycle()
        {
            _elapsed = 0f;
            transform.localPosition = _originPos;
            DeltaPosition = Vector3.zero;
            CurrentVelocity = Vector3.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.00001f)
            {
                DeltaPosition = Vector3.zero;
                CurrentVelocity = Vector3.zero;
                return;
            }

            Vector3 prevWorld = transform.position;
            _elapsed += dt;

            if (moveOffset.sqrMagnitude > 0.001f)
            {
                float wave = 0.5f - 0.5f * Mathf.Cos((_elapsed * cycleSpeed + phaseOffset) * Mathf.PI * 2f);
                transform.localPosition = _originPos + moveOffset * wave;
            }

            if (Mathf.Abs(rotateSpeedY) > 0.01f)
                transform.Rotate(Vector3.up, rotateSpeedY * dt, Space.Self);

            DeltaPosition = transform.position - prevWorld;
            CurrentVelocity = DeltaPosition / dt;
        }
    }
}
