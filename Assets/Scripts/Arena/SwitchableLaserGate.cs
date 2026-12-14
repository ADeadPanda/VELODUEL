using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Neon laser gate controlled by an ArenaSwitch. Deals damage + knockback when active,
    /// or turns off cleanly when toggled by a player shot or touch.
    /// </summary>
    public class SwitchableLaserGate : MonoBehaviour
    {
        public bool isActive = true;
        public float defaultToggleDuration = 5.5f;

        private Collider _triggerCol;
        private Renderer[] _bars;
        private float _restoreTimer;
        private bool _defaultState;

        public void Setup(bool startsOn = true)
        {
            _defaultState = startsOn;
            isActive = startsOn;
            _triggerCol = GetComponent<Collider>();
            _bars = GetComponentsInChildren<Renderer>(true);
            ApplyState();
        }

        public void ToggleTemporary(float duration)
        {
            isActive = !isActive;
            _restoreTimer = duration > 0f ? duration : defaultToggleDuration;
            ApplyState();
        }

        public void ResetGate()
        {
            _restoreTimer = 0f;
            isActive = _defaultState;
            ApplyState();
        }

        private void ApplyState()
        {
            if (_triggerCol != null) _triggerCol.enabled = isActive;
            if (_bars != null)
            {
                for (int i = 0; i < _bars.Length; i++)
                {
                    if (_bars[i] != null)
                        _bars[i].enabled = isActive;
                }
            }
        }

        private void Update()
        {
            if (_restoreTimer > 0f)
            {
                _restoreTimer -= Time.deltaTime;
                if (_restoreTimer <= 0f)
                {
                    isActive = _defaultState;
                    ApplyState();
                }
            }
        }

        public void HitPlayer(PlayerHealth ph, Vector3 entityPos)
        {
            if (!isActive || ph == null || ph.isDead) return;
            Vector3 push = (entityPos - transform.position);
            push.y = 0f;
            push = (push.sqrMagnitude > 0.01f ? push.normalized : transform.forward) * 14f + Vector3.up * 5f;
            ph.TakeDamage(32, "LASER GATE", false, push, "LASER GATE", "HAZARD");
        }
    }
}
