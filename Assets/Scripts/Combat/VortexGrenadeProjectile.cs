using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Tactical Vortex / Singularity grenade ([B]).
    /// Bounces briefly, opens an inward gravity well for 0.85s pulling players and projectiles,
    /// then triggers a skyward repulsion blast.
    /// </summary>
    public class VortexGrenadeProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;

        private float _fuseRemaining = 0.90f;
        private bool _singularityActive;
        private float _singularityTimer = 0.85f;
        private Renderer _rend;
        private Transform _outerRing;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static VortexGrenadeProjectile Spawn(
            Vector3 origin,
            Vector3 initialVelocity,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject root = new GameObject("VortexGrenade");
            root.transform.position = origin;

            Color violet = new Color(0.68f, 0.25f, 1f);
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.name = "VortexCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.28f;
            Destroy(core.GetComponent<Collider>());
            Renderer coreRend = core.GetComponent<Renderer>();
            if (coreRend != null)
                coreRend.material = ProceduralTextures.CreateRetroMaterial(violet, ProceduralTextures.SolidWhite, Vector2.one, violet * 0.85f, 0f);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "VortexRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(0.42f, 0.08f, 0.42f);
            Destroy(ring.GetComponent<Collider>());
            Renderer ringRend = ring.GetComponent<Renderer>();
            if (ringRend != null)
                ringRend.material = ProceduralTextures.CreateRetroMaterial(Color.white, ProceduralTextures.SolidWhite, Vector2.one, violet, 0f);

            VortexGrenadeProjectile v = root.AddComponent<VortexGrenadeProjectile>();
            v.velocity = initialVelocity;
            v.ownerName = attackerName;
            v.ownerRoot = attackerRoot;
            v.dealDamage = dealDamage;
            v._rend = coreRend;
            v._outerRing = ring.transform;

            if (attackerRoot != null)
            {
                foreach (var c in attackerRoot.GetComponentsInChildren<Collider>(true))
                    v._ignored.Add(c);
            }

            return v;
        }

        public void OnParried(Vector3 newDir, Transform newOwnerRoot, string newOwnerName)
        {
            if (_singularityActive) return;
            ownerRoot = newOwnerRoot;
            ownerName = newOwnerName;
            dealDamage = true;
            _fuseRemaining = 0.75f;
            _ignored.Clear();
            if (newOwnerRoot != null)
            {
                foreach (var c in newOwnerRoot.GetComponentsInChildren<Collider>(true))
                    _ignored.Add(c);
            }
            velocity = newDir.normalized * 28f + Vector3.up * 5f;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_singularityActive)
            {
                UpdateSingularity(dt);
                return;
            }

            _fuseRemaining -= dt;
            if (_fuseRemaining <= 0f)
            {
                BeginSingularity();
                return;
            }

            transform.Rotate(new Vector3(240f, 360f, 180f) * dt, Space.Self);
            velocity.y -= 18f * dt;
            Vector3 move = velocity * dt;
            float dist = move.magnitude;
            if (dist > 0.0001f)
            {
                Vector3 dir = move / dist;
                RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.16f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
                RaycastHit closest = default;
                bool found = false;
                float best = float.MaxValue;

                for (int i = 0; i < hits.Length; i++)
                {
                    if (_ignored.Contains(hits[i].collider)) continue;
                    if (hits[i].distance < best)
                    {
                        best = hits[i].distance;
                        closest = hits[i];
                        found = true;
                    }
                }

                if (found)
                {
                    PlayerHealth ph = closest.collider.GetComponentInParent<PlayerHealth>();
                    if (ph != null && !ph.isDead && (ownerRoot == null || ph.transform != ownerRoot))
                    {
                        BeginSingularity();
                        return;
                    }

                    transform.position += dir * Mathf.Max(0f, closest.distance - 0.02f);
                    velocity = Vector3.Reflect(velocity, closest.normal) * 0.52f;
                }
                else
                {
                    transform.position += move;
                }
            }
        }

        private void BeginSingularity()
        {
            _singularityActive = true;
            _singularityTimer = 0.85f;
            velocity = Vector3.zero;
            ProceduralRetroAudio.PlayVortex();
        }

        private void UpdateSingularity(float dt)
        {
            _singularityTimer -= dt;
            float pulse = 1.6f + Mathf.Sin(Time.time * 24f) * 0.35f;
            if (_outerRing != null)
            {
                _outerRing.Rotate(Vector3.up, 720f * dt, Space.Self);
                _outerRing.localScale = new Vector3(pulse * 2.2f, 0.12f, pulse * 2.2f);
            }
            if (_rend != null)
                _rend.transform.localScale = Vector3.one * (0.45f + (1f - Mathf.Clamp01(_singularityTimer / 0.85f)) * 0.65f);

            const float pullRadius = 8.5f;
            Vector3 center = transform.position;

            // Pull players gently inward
            foreach (var ph in FindObjectsOfType<PlayerHealth>())
            {
                if (ph == null || ph.isDead) continue;
                Vector3 toCenter = center - ph.transform.position;
                float d = toCenter.magnitude;
                if (d > pullRadius || d < 0.3f) continue;
                float strength = (1f - d / pullRadius) * 32f * dt;
                Vector3 pull = toCenter.normalized * strength;

                if (ph.isLocalPlayer)
                    ph.GetComponent<QuakeMovement>()?.AddImpulse(pull, true);
                else if (dealDamage)
                    ph.GetComponent<ArenaBotAI>()?.ApplyKnockback(pull);
            }

            // Bend passing rockets & discs toward the singularity center
            foreach (var r in FindObjectsOfType<RocketProjectile>())
            {
                Vector3 toCenter = center - r.transform.position;
                if (toCenter.magnitude <= pullRadius && toCenter.sqrMagnitude > 0.1f)
                    r.velocity += toCenter.normalized * (45f * dt);
            }
            foreach (var d in FindObjectsOfType<RicochetDiscProjectile>())
            {
                Vector3 toCenter = center - d.transform.position;
                if (toCenter.magnitude <= pullRadius && toCenter.sqrMagnitude > 0.1f)
                    d.velocity += toCenter.normalized * (40f * dt);
            }

            if (_singularityTimer <= 0f)
                FinalErupt();
        }

        private void FinalErupt()
        {
            Vector3 center = transform.position;
            ProceduralRetroAudio.PlayExplosion();
            DeathBurstFX.Spawn(center, new Color(0.68f, 0.25f, 1f));

            const float blastRadius = 7.2f;
            foreach (var ph in FindObjectsOfType<PlayerHealth>())
            {
                if (ph == null || ph.isDead) continue;
                Vector3 delta = ph.transform.position - center;
                float dist = delta.magnitude;
                if (dist > blastRadius) continue;

                float falloff = Mathf.Clamp01(1f - dist / blastRadius);
                Vector3 flat = new Vector3(delta.x, 0f, delta.z);
                Vector3 dir = (flat.sqrMagnitude > 0.05f ? flat.normalized * 0.65f : Vector3.zero) + Vector3.up * 0.95f;
                Vector3 launch = dir.normalized * (24f * Mathf.Max(0.45f, falloff));
                bool isSelf = ownerRoot != null && ph.transform == ownerRoot;

                if (isSelf)
                {
                    if (ph.isLocalPlayer)
                        ph.GetComponent<QuakeMovement>()?.AddImpulse(launch, true);
                }
                else if (dealDamage)
                {
                    int dmg = Mathf.RoundToInt(40f * falloff);
                    if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                        Net1v1Manager.Instance.SendDamageToOpponent(dmg, falloff > 0.65f, launch, WeaponSlot.Pistol, "VORTEX", "VORTEX");
                    else
                        ph.TakeDamage(dmg, ownerName, false, launch, "VORTEX", "VORTEX");

                    if (ownerRoot != null)
                        ownerRoot.GetComponent<WeaponController>()?.NotifyHit(dmg, falloff > 0.65f);
                }
            }

            Destroy(gameObject);
        }
    }
}
