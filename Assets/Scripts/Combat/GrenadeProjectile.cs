using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Bouncing arena frag grenade with fuse timer, wall/floor ricochet, splash damage, and knockback.
    /// </summary>
    public class GrenadeProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;
        public bool isImpulse;
        public bool impactEnemyDetonate;
        public bool zeroSelfDamage;
        public string weaponLabel = "FRAG GRENADE";

        public float fuseTime = 1.45f;
        public float gravity = 20f;
        public float bounceRestitution = 0.56f;
        public float maxSplashDamage = 85f;
        public float splashRadius = 5.0f;
        public float knockbackForce = 19f;

        private float _fuseRemaining;
        private float _tickTimer = 0.25f;
        private bool _detonated;
        private Renderer _rend;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static GrenadeProjectile Spawn(
            Vector3 origin,
            Vector3 initialVelocity,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true,
            bool impulseOnly = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = impulseOnly ? "ImpulseGrenade" : "FragGrenade";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.26f;

            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Color baseCol = impulseOnly ? new Color(0.22f, 0.85f, 1f) : new Color(0.22f, 0.9f, 0.35f);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    baseCol,
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    baseCol * 0.7f,
                    0f);
            }

            GrenadeProjectile gren = go.AddComponent<GrenadeProjectile>();
            gren.velocity = initialVelocity;
            gren.ownerName = attackerName;
            gren.ownerRoot = attackerRoot;
            gren.dealDamage = dealDamage;
            gren.isImpulse = impulseOnly;
            if (impulseOnly)
            {
                gren.fuseTime = 1.05f;
                gren.maxSplashDamage = 0f;
                gren.splashRadius = 6.2f;
                gren.knockbackForce = 28.5f;
            }
            gren._fuseRemaining = gren.fuseTime;
            gren._rend = r;

            if (attackerRoot != null)
            {
                foreach (var col in attackerRoot.GetComponentsInChildren<Collider>(true))
                    gren._ignored.Add(col);
            }

            return gren;
        }

        public void SetFuse(float seconds)
        {
            fuseTime = seconds;
            _fuseRemaining = seconds;
        }

        private void Update()
        {
            if (_detonated) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _fuseRemaining -= dt;
            if (_fuseRemaining <= 0f)
            {
                Detonate(transform.position);
                return;
            }

            // Blink green -> bright red as fuse runs down
            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer = _fuseRemaining < 0.55f ? 0.14f : 0.28f;
                ProceduralRetroAudio.PlayGrenadeTick();
            }

            if (_rend != null)
            {
                bool flash = Mathf.Repeat(_fuseRemaining * 8f, 1f) > 0.5f;
                Color c = isImpulse
                    ? (flash ? Color.white : new Color(0.22f, 0.85f, 1f))
                    : (flash ? new Color(1f, 0.25f, 0.15f) : new Color(0.25f, 0.9f, 0.35f));
                _rend.material.color = c;
                if (_rend.material.HasProperty("_EmissionColor"))
                    _rend.material.SetColor("_EmissionColor", c * (flash ? 0.9f : 0.45f));
            }

            transform.Rotate(new Vector3(260f, 340f, 180f) * dt, Space.Self);

            velocity.y -= gravity * dt;
            Vector3 move = velocity * dt;
            float dist = move.magnitude;

            if (dist > 0.0001f)
            {
                Vector3 dir = move / dist;
                RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.14f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
                RaycastHit closest = default;
                bool found = false;
                float minD = float.MaxValue;

                for (int i = 0; i < hits.Length; i++)
                {
                    if (_ignored.Contains(hits[i].collider))
                        continue;
                    if (hits[i].distance < minD)
                    {
                        minD = hits[i].distance;
                        closest = hits[i];
                        found = true;
                    }
                }

                if (found)
                {
                    if (impactEnemyDetonate)
                    {
                        PlayerHealth hitPh = closest.collider.GetComponentInParent<PlayerHealth>();
                        if (hitPh != null && !hitPh.isDead && (ownerRoot == null || hitPh.transform != ownerRoot))
                        {
                            Detonate(closest.point);
                            return;
                        }
                    }

                    transform.position += dir * Mathf.Max(0f, closest.distance - 0.02f);
                    velocity = Vector3.Reflect(velocity, closest.normal) * bounceRestitution;
                    if (velocity.magnitude < 1.2f && closest.normal.y > 0.7f)
                        velocity = Vector3.zero;
                }
                else
                {
                    transform.position += move;
                }
            }
        }

        private void Detonate(Vector3 center)
        {
            if (_detonated) return;
            _detonated = true;

            ProceduralRetroAudio.PlayExplosion();
            SpawnExplosionVisual(center);

            PlayerHealth[] allPlayers = FindObjectsOfType<PlayerHealth>();
            for (int i = 0; i < allPlayers.Length; i++)
            {
                PlayerHealth ph = allPlayers[i];
                if (ph == null || ph.isDead) continue;

                Vector3 delta = ph.transform.position - center;
                float dist = delta.magnitude;
                if (dist > splashRadius) continue;

                float falloff = Mathf.Clamp01(1f - (dist / splashRadius));
                Vector3 pushDir = dist > 0.05f ? delta.normalized : Vector3.up;
                pushDir = (pushDir + Vector3.up * 0.45f).normalized;
                Vector3 impulse = pushDir * (knockbackForce * Mathf.Max(0.35f, falloff));

                bool isSelf = (ownerRoot != null && ph.transform == ownerRoot);
                if (isSelf)
                {
                    if (ph.isLocalPlayer)
                    {
                        if (isImpulse)
                        {
                            QuakeMovement move = ph.GetComponent<QuakeMovement>();
                            if (move != null) move.AddImpulse(impulse);
                        }
                        else
                        {
                            int selfDmg = (!zeroSelfDamage && dealDamage) ? Mathf.RoundToInt(22f * falloff) : 0;
                            if (selfDmg >= ph.health && ph.health > 1)
                                selfDmg = ph.health - 1;
                            ph.TakeDamage(selfDmg, ownerName, true, impulse, weaponLabel);
                        }
                    }
                }
                else if (dealDamage)
                {
                    if (isImpulse)
                    {
                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(1, false, impulse, WeaponSlot.Pistol, "IMPULSE", "CONC");
                        else
                        {
                            QuakeMovement qm = ph.GetComponent<QuakeMovement>();
                            if (qm != null) qm.AddImpulse(impulse);
                            else ph.GetComponent<ArenaBotAI>()?.ApplyKnockback(impulse);
                        }
                    }
                    else
                    {
                        int dmg = Mathf.RoundToInt(maxSplashDamage * falloff);
                        bool airborne = impactEnemyDetonate && !Physics.Raycast(ph.transform.position, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                        string tag = airborne ? "AIRSHOT" : "";
                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(dmg, falloff > 0.75f, impulse, WeaponSlot.GrenadeLauncher, weaponLabel, tag);
                        else
                            ph.TakeDamage(dmg, ownerName, false, impulse, weaponLabel, tag);

                        if (ownerRoot != null)
                        {
                            WeaponController wc = ownerRoot.GetComponent<WeaponController>();
                            if (wc != null)
                                wc.NotifyHit(dmg, falloff > 0.75f);
                        }
                    }
                }
            }

            Destroy(gameObject);
        }

        private static void SpawnExplosionVisual(Vector3 pos)
        {
            GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.name = "GrenadeExplosionFX";
            fx.transform.position = pos;
            Collider c = fx.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = fx.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(0.45f, 1f, 0.35f),
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    new Color(0.35f, 0.9f, 0.25f),
                    0f);
            }

            fx.AddComponent<ExplosionFlashFX>();
        }
    }
}
