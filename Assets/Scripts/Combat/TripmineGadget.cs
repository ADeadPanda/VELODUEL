using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Wall-mounted laser tripmine planted with [T]. Arms after 0.45s, projects a laser beam,
    /// and detonates when an enemy crosses the laser or when shot by any weapon.
    /// </summary>
    public class TripmineGadget : MonoBehaviour
    {
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;
        public Vector3 laserDir;
        public float maxLaserLength = 12f;
        public float splashRadius = 4.6f;
        public float maxDamage = 85f;
        public float knockbackForce = 20f;

        private float _armTimer = 0.45f;
        private float _laserLen;
        private bool _detonated;
        private LineRenderer _beam;
        private BoxCollider _shootBox;

        public static TripmineGadget Spawn(
            Vector3 wallPoint,
            Vector3 wallNormal,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject root = new GameObject("Tripmine");
            root.transform.position = wallPoint + wallNormal * 0.08f;
            root.transform.rotation = Quaternion.LookRotation(wallNormal);

            // Visual body
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.32f, 0.32f, 0.16f);
            Collider bodyCol = body.GetComponent<Collider>();
            if (bodyCol != null) Destroy(bodyCol);

            Renderer r = body.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(0.20f, 0.22f, 0.26f),
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    new Color(1f, 0.2f, 0.22f) * 0.55f,
                    0f);
            }

            BoxCollider shootCol = root.AddComponent<BoxCollider>();
            shootCol.size = new Vector3(0.45f, 0.45f, 0.28f);

            TripmineGadget mine = root.AddComponent<TripmineGadget>();
            mine.ownerName = attackerName;
            mine.ownerRoot = attackerRoot;
            mine.dealDamage = dealDamage;
            mine.laserDir = wallNormal.normalized;
            mine._shootBox = shootCol;
            mine.SetupBeam();
            return mine;
        }

        private void SetupBeam()
        {
            _laserLen = maxLaserLength;
            RaycastHit[] hits = Physics.RaycastAll(transform.position, laserDir, maxLaserLength, ~0, QueryTriggerInteraction.Ignore);
            float best = maxLaserLength;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == _shootBox) continue;
                if (hits[i].distance < best)
                    best = hits[i].distance;
            }
            _laserLen = Mathf.Max(0.4f, best);

            _beam = gameObject.AddComponent<LineRenderer>();
            _beam.useWorldSpace = true;
            _beam.positionCount = 2;
            _beam.startWidth = 0.045f;
            _beam.endWidth = 0.045f;
            _beam.material = ProceduralTextures.CreateUnlitMaterial(new Color(1f, 0.72f, 0.15f));
            _beam.SetPosition(0, transform.position);
            _beam.SetPosition(1, transform.position + laserDir * _laserLen);
        }

        public void TriggerFromShot(string shooterName)
        {
            if (_detonated) return;
            if (!string.IsNullOrEmpty(shooterName))
                ownerName = shooterName;
            Detonate();
        }

        private void Update()
        {
            if (_detonated) return;

            if (_armTimer > 0f)
            {
                _armTimer -= Time.deltaTime;
                if (_armTimer <= 0f && _beam != null)
                    _beam.material.color = new Color(1f, 0.18f, 0.22f);
                return;
            }

            // Recompute beam length in case moving platform passed
            Vector3 start = transform.position;
            RaycastHit[] hits = Physics.RaycastAll(start, laserDir, _laserLen, ~0, QueryTriggerInteraction.Ignore);
            float closestEnv = _laserLen;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == _shootBox) continue;
                if (ownerRoot != null && col.transform.IsChildOf(ownerRoot)) continue;

                PlayerHealth ph = col.GetComponentInParent<PlayerHealth>();
                if (ph != null && !ph.isDead && (ownerRoot == null || ph.transform != ownerRoot))
                {
                    Detonate();
                    return;
                }

                if (hits[i].distance < closestEnv)
                    closestEnv = hits[i].distance;
            }

            if (_beam != null)
            {
                _beam.SetPosition(0, start);
                _beam.SetPosition(1, start + laserDir * closestEnv);
            }
        }

        public void Detonate()
        {
            if (_detonated) return;
            _detonated = true;

            Vector3 center = transform.position + laserDir * 0.25f;
            ProceduralRetroAudio.PlayExplosion();
            SpawnBlastFX(center);

            if (dealDamage)
            {
                PlayerHealth[] players = FindObjectsOfType<PlayerHealth>();
                for (int i = 0; i < players.Length; i++)
                {
                    PlayerHealth ph = players[i];
                    if (ph == null || ph.isDead) continue;

                    Vector3 delta = ph.transform.position - center;
                    float dist = delta.magnitude;
                    if (dist > splashRadius) continue;

                    float falloff = Mathf.Clamp01(1f - (dist / splashRadius));
                    int dmg = Mathf.RoundToInt(maxDamage * Mathf.Max(0.30f, falloff));
                    Vector3 push = ((dist > 0.05f ? delta.normalized : Vector3.up) + Vector3.up * 0.45f).normalized * (knockbackForce * Mathf.Max(0.4f, falloff));

                    bool isSelf = ownerRoot != null && ph.transform == ownerRoot;
                    if (!isSelf && Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                        Net1v1Manager.Instance.SendDamageToOpponent(dmg, true, push, WeaponSlot.RocketLauncher, "TRIPMINE");
                    else
                        ph.TakeDamage(isSelf ? Mathf.RoundToInt(dmg * 0.4f) : dmg, ownerName, isSelf, push, "TRIPMINE", "TRIPMINE");
                }
            }

            Destroy(gameObject);
        }

        private static void SpawnBlastFX(Vector3 center)
        {
            GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.name = "TripmineBlastFX";
            fx.transform.position = center;
            Collider c = fx.GetComponent<Collider>();
            if (c != null) Destroy(c);
            fx.AddComponent<ExplosionFlashFX>();
        }
    }
}
