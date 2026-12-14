using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Classic arena rocket with swept collision, splash damage, opponent knockback, and rocket-jumping.
    /// </summary>
    public class RocketProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;

        public float speed = 42f;
        public float maxLifetime = 4.5f;
        public float directDamage = 90f;
        public float splashDamage = 75f;
        public float splashRadius = 4.4f;
        public float selfSplashDamage = 18f;
        public float knockbackForce = 18.5f;
        public float selfRocketJumpForce = 20.5f;

        private float _life;
        private bool _detonated;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static RocketProjectile Spawn(
            Vector3 origin,
            Vector3 direction,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Rocket";
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction);
            go.transform.localScale = new Vector3(0.18f, 0.18f, 0.55f);

            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(1f, 0.42f, 0.08f),
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    new Color(0.9f, 0.32f, 0.04f),
                    0f);
            }

            RocketProjectile rocket = go.AddComponent<RocketProjectile>();
            rocket.velocity = direction.normalized * rocket.speed;
            rocket.ownerName = attackerName;
            rocket.ownerRoot = attackerRoot;
            rocket.dealDamage = dealDamage;

            if (attackerRoot != null)
            {
                foreach (var c in attackerRoot.GetComponentsInChildren<Collider>(true))
                    rocket._ignored.Add(c);
            }

            return rocket;
        }

        private void Update()
        {
            if (_detonated) return;

            float dt = Time.deltaTime;
            _life += dt;
            if (_life >= maxLifetime)
            {
                Detonate(transform.position, null);
                return;
            }

            float stepDist = velocity.magnitude * dt;
            Vector3 dir = velocity.normalized;

            RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.16f, dir, stepDist, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit closest = default;
            bool found = false;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                // Allow shooting slightly near self after 0.08s, ignore own colliders on spawn
                if (_ignored.Contains(hits[i].collider))
                    continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    closest = hits[i];
                    found = true;
                }
            }

            if (found)
            {
                Vector3 hitPos = closest.point == Vector3.zero
                    ? transform.position + dir * closest.distance
                    : closest.point;
                Detonate(hitPos + closest.normal * 0.08f, closest.collider);
            }
            else
            {
                transform.position += velocity * dt;
            }
        }

        private void Detonate(Vector3 center, Collider directCollider)
        {
            if (_detonated) return;
            _detonated = true;

            ProceduralRetroAudio.PlayExplosion();
            SpawnExplosionVisual(center);

            PlayerHealth directHealth = directCollider != null ? directCollider.GetComponentInParent<PlayerHealth>() : null;

            // Find all PlayerHealth objects in splash radius
            PlayerHealth[] allPlayers = FindObjectsOfType<PlayerHealth>();
            for (int i = 0; i < allPlayers.Length; i++)
            {
                PlayerHealth ph = allPlayers[i];
                if (ph == null || ph.isDead) continue;

                Vector3 targetCenter = ph.transform.position;
                Vector3 delta = targetCenter - center;
                float dist = delta.magnitude;
                bool isSelf = (ownerRoot != null && ph.transform == ownerRoot);

                if (dist > splashRadius && ph != directHealth)
                    continue;

                float falloff = ph == directHealth ? 1f : Mathf.Clamp01(1f - (dist / splashRadius));
                Vector3 pushDir = dist > 0.05f ? delta.normalized : Vector3.up;
                // Slightly bias rocket jumps upward for clean arena arcs
                pushDir = (pushDir + Vector3.up * 0.45f).normalized;

                if (isSelf)
                {
                    if (ph.isLocalPlayer)
                    {
                        Vector3 rjImpulse = pushDir * (selfRocketJumpForce * Mathf.Max(0.45f, falloff));
                        int selfDmg = dealDamage ? Mathf.RoundToInt(selfSplashDamage * falloff) : 0;
                        if (selfDmg >= ph.health && ph.health > 1)
                            selfDmg = ph.health - 1; // Rocket jump won't accidentally kill you from low HP unless 1 HP
                        ph.TakeDamage(selfDmg, ownerName, true, rjImpulse);
                    }
                }
                else if (dealDamage)
                {
                    bool direct = ph == directHealth;
                    bool airborne = direct && !Physics.Raycast(ph.transform.position, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                    int dmg = direct
                        ? Mathf.RoundToInt(directDamage)
                        : Mathf.RoundToInt(splashDamage * falloff);
                    Vector3 enemyImpulse = pushDir * (knockbackForce * Mathf.Max(0.35f, falloff));
                    string killTag = airborne ? "AIRSHOT" : "";

                    if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                        Net1v1Manager.Instance.SendDamageToOpponent(dmg, direct, enemyImpulse, WeaponSlot.RocketLauncher, "", killTag);
                    else
                        ph.TakeDamage(dmg, ownerName, false, enemyImpulse, "ROCKET", killTag);

                    if (ownerRoot != null)
                    {
                        WeaponController wc = ownerRoot.GetComponent<WeaponController>();
                        if (wc != null)
                        {
                            wc.NotifyHit(dmg, direct, ph.transform.position);
                            wc.HealFromVampire(dmg);
                            if (airborne && ph.isLocalPlayer == false)
                                ArenaMatchManager.Instance?.RecordAirshot();
                        }
                    }
                }
            }

            Destroy(gameObject);
        }

        private static void SpawnExplosionVisual(Vector3 pos)
        {
            GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.name = "ExplosionFX";
            fx.transform.position = pos;
            Collider c = fx.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = fx.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(1f, 0.55f, 0.1f),
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    new Color(1f, 0.45f, 0.05f),
                    0f);
            }

            fx.AddComponent<ExplosionFlashFX>();
        }
    }

    public class ExplosionFlashFX : MonoBehaviour
    {
        private float _t;
        private const float Duration = 0.22f;

        private void Update()
        {
            _t += Time.deltaTime;
            float n = Mathf.Clamp01(_t / Duration);
            float scale = Mathf.Lerp(0.8f, 5.2f, n);
            transform.localScale = Vector3.one * scale;

            Renderer r = GetComponent<Renderer>();
            if (r != null)
            {
                Color c = Color.Lerp(new Color(1f, 0.7f, 0.15f), new Color(0.2f, 0.05f, 0.02f), n);
                r.material.color = c;
                if (r.material.HasProperty("_EmissionColor"))
                    r.material.SetColor("_EmissionColor", c * (1f - n));
            }

            if (_t >= Duration)
                Destroy(gameObject);
        }
    }
}
