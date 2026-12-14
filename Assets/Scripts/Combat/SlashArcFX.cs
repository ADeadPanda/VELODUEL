using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Crisp retro 3D slash arc visual spawned on STRAFTAT-style melee swings.
    /// </summary>
    public class SlashArcFX : MonoBehaviour
    {
        private LineRenderer _line;
        private float _timer;
        private float _duration = 0.16f;
        private Color _baseColor;

        public static void Spawn(Vector3 origin, Vector3 forward, Vector3 right, Vector3 up, Color color, float radius = 1.35f)
        {
            GameObject go = new GameObject("SlashArcFX");
            SlashArcFX fx = go.AddComponent<SlashArcFX>();
            fx.Init(origin, forward, right, up, color, radius);
        }

        private void Init(Vector3 origin, Vector3 forward, Vector3 right, Vector3 up, Color color, float radius)
        {
            _baseColor = color;
            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.startWidth = 0.08f;
            _line.endWidth = 0.03f;

            const int segments = 10;
            _line.positionCount = segments;

            _line.material = ProceduralTextures.CreateUnlitMaterial(color);
            _line.startColor = color;
            _line.endColor = Color.white;

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                float angle = Mathf.Lerp(-55f, 55f, t) * Mathf.Deg2Rad;
                Vector3 dir = (forward * Mathf.Cos(angle) + right * Mathf.Sin(angle) + up * Mathf.Lerp(0.18f, -0.18f, t)).normalized;
                _line.SetPosition(i, origin + dir * radius);
            }
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(_timer / _duration);
            Color c = _baseColor;
            c.a = alpha;
            _line.startColor = c;
            _line.endColor = new Color(1f, 1f, 1f, alpha);

            if (_timer >= _duration)
                Destroy(gameObject);
        }
    }
}
