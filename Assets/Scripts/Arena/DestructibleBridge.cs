using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Cracked translucent PSX glass bridge that shakes and shatters 0.55s after being
    /// stepped on or hit by gunfire/explosives, then regenerates on round reset or after respawnTime.
    /// </summary>
    public class DestructibleBridge : MonoBehaviour
    {
        public float crackDuration = 0.55f;
        public float respawnTime = 8.0f;

        private Collider _solidCol;
        private Renderer _rend;
        private Color _baseColor;
        private Vector3 _originLocalPos;

        private bool _cracking;
        private bool _broken;
        private float _timer;

        private void Awake()
        {
            _solidCol = GetComponent<Collider>();
            _rend = GetComponent<Renderer>();
            if (_rend != null) _baseColor = _rend.material.color;
            _originLocalPos = transform.localPosition;
        }

        public void TriggerCrack()
        {
            if (_cracking || _broken) return;
            _cracking = true;
            _timer = crackDuration;
            ProceduralRetroAudio.PlayBridgeCrack();
        }

        public void ResetBridge()
        {
            _cracking = false;
            _broken = false;
            _timer = 0f;
            transform.localPosition = _originLocalPos;
            if (_solidCol != null) _solidCol.enabled = true;
            if (_rend != null)
            {
                _rend.enabled = true;
                _rend.material.color = _baseColor;
            }
        }

        private void Update()
        {
            if (_cracking)
            {
                _timer -= Time.deltaTime;
                transform.localPosition = _originLocalPos + new Vector3(
                    Mathf.Sin(Time.time * 55f) * 0.06f,
                    0f,
                    Mathf.Cos(Time.time * 48f) * 0.06f);
                if (_rend != null)
                    _rend.material.color = Mathf.Repeat(_timer * 12f, 1f) > 0.5f ? Color.white : new Color(1f, 0.5f, 0.2f);

                if (_timer <= 0f)
                {
                    _cracking = false;
                    _broken = true;
                    _timer = respawnTime;
                    transform.localPosition = _originLocalPos;
                    if (_solidCol != null) _solidCol.enabled = false;
                    if (_rend != null) _rend.enabled = false;
                    DeathBurstFX.Spawn(transform.position, new Color(0.55f, 0.92f, 1f));
                }
            }
            else if (_broken)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f)
                    ResetBridge();
            }
        }
    }
}
