using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Lightweight retro tracer/rail beam that fades out quickly.
    /// </summary>
    public class RailBeamEffect : MonoBehaviour
    {
        private LineRenderer _line;
        private float _timer;
        private float _duration;
        private Color _startColor;

        public static void Spawn(Vector3 start, Vector3 end, Color color, float width = 0.08f, float duration = 0.28f)
        {
            GameObject go = new GameObject("BeamFX");
            RailBeamEffect fx = go.AddComponent<RailBeamEffect>();
            fx.Init(start, end, color, width, duration);
        }

        private void Init(Vector3 start, Vector3 end, Color color, float width, float duration)
        {
            _duration = duration;
            _startColor = color;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.positionCount = 2;
            _line.SetPosition(0, start);
            _line.SetPosition(1, end);
            _line.startWidth = width;
            _line.endWidth = width * 0.65f;
            _line.useWorldSpace = true;

            _line.material = ProceduralTextures.CreateUnlitMaterial(color);
            _line.startColor = color;
            _line.endColor = color;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            float n = Mathf.Clamp01(_timer / _duration);
            Color c = _startColor;
            c.a = 1f - n;
            _line.startColor = c;
            _line.endColor = c;
            _line.startWidth *= (1f - Time.deltaTime * 3.5f);

            if (_timer >= _duration)
                Destroy(gameObject);
        }
    }
}
