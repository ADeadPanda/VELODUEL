using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Shootable or touch-activated crystal switch that toggles a linked SwitchableLaserGate.
    /// </summary>
    public class ArenaSwitch : MonoBehaviour
    {
        public SwitchableLaserGate targetGate;
        public float toggleDuration = 5.5f;

        private Renderer _rend;
        private float _cooldown;

        public void Initialize(SwitchableLaserGate gate)
        {
            targetGate = gate;
            _rend = GetComponent<Renderer>();
        }

        public void TriggerSwitch()
        {
            if (_cooldown > 0f || targetGate == null) return;
            _cooldown = 0.6f;
            targetGate.ToggleTemporary(toggleDuration);
            ProceduralRetroAudio.PlayPickup();
            UpdateVisual();
        }

        private void Update()
        {
            if (_cooldown > 0f)
                _cooldown -= Time.deltaTime;
            transform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.Self);
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (_rend == null || targetGate == null) return;
            Color c = targetGate.isActive ? new Color(1f, 0.25f, 0.28f) : new Color(0.25f, 1f, 0.55f);
            _rend.material.color = c;
            if (_rend.material.HasProperty("_EmissionColor"))
                _rend.material.SetColor("_EmissionColor", c * 0.7f);
        }
    }
}
