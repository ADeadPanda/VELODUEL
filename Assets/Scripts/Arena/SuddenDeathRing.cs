using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Closing PSX cyber-storm perimeter that spawns after roundTime >= triggerDelay in duel rounds.
    /// Damages players outside the safe radius every 0.65s to resolve stalemates.
    /// </summary>
    public class SuddenDeathRing : MonoBehaviour
    {
        public float startRadius = 40f;
        public float minRadius = 5.5f;
        public float shrinkDuration = 24f;
        public float currentRadius { get; private set; }
        public bool isActive { get; private set; }

        private Transform[] _pillars;
        private float _tickTimer;
        private bool _built;

        private void EnsureVisuals()
        {
            if (_built) return;
            _built = true;
            const int count = 16;
            _pillars = new Transform[count];
            Material ringMat = ProceduralTextures.CreateRetroMaterial(
                new Color(1f, 0.16f, 0.24f),
                ProceduralTextures.SolidWhite,
                Vector2.one,
                new Color(1f, 0.12f, 0.20f) * 0.9f,
                0f);

            for (int i = 0; i < count; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"StormPillar_{i}";
                p.transform.SetParent(transform, false);
                p.transform.localScale = new Vector3(0.45f, 22f, 0.45f);
                Destroy(p.GetComponent<Collider>());
                Renderer r = p.GetComponent<Renderer>();
                if (r != null) r.material = ringMat;
                _pillars[i] = p.transform;
            }
        }

        public void Activate()
        {
            EnsureVisuals();
            isActive = true;
            currentRadius = startRadius;
            _tickTimer = 0.5f;
            gameObject.SetActive(true);
            UpdatePillarRing();
            ProceduralRetroAudio.PlaySuddenDeath();
        }

        public void Deactivate()
        {
            isActive = false;
            currentRadius = startRadius;
            if (gameObject != null) gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isActive) return;

            float dt = Time.deltaTime;
            float rate = (startRadius - minRadius) / Mathf.Max(1f, shrinkDuration);
            currentRadius = Mathf.Max(minRadius, currentRadius - rate * dt);
            transform.Rotate(Vector3.up, 18f * dt, Space.Self);
            UpdatePillarRing();

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer = 0.65f;
                PlayerHealth[] all = FindObjectsOfType<PlayerHealth>();
                for (int i = 0; i < all.Length; i++)
                {
                    PlayerHealth ph = all[i];
                    if (ph == null || ph.isDead) continue;
                    Vector3 flat = new Vector3(ph.transform.position.x, 0f, ph.transform.position.z);
                    if (flat.magnitude > currentRadius)
                        ph.TakeDamage(12, "CYBER STORM", false, Vector3.zero, "CYBER STORM", "STORM");
                }
            }
        }

        private void UpdatePillarRing()
        {
            if (_pillars == null) return;
            for (int i = 0; i < _pillars.Length; i++)
            {
                float a = (i / (float)_pillars.Length) * Mathf.PI * 2f;
                _pillars[i].localPosition = new Vector3(Mathf.Cos(a) * currentRadius, 10f, Mathf.Sin(a) * currentRadius);
            }
        }
    }
}
