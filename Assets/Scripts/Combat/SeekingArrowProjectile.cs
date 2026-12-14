using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Low-fi glowing projectile arrow that slowly steers toward the nearest alive opponent.
    /// Sticks briefly into arena walls on miss and can be parried back with melee.
    /// </summary>
    public class SeekingArrowProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;

        public float speed = 25f;
        public float turnSpeedDegrees = 68f; // Slow, visible curving seek rate
        public float damage = 55f;
        public float knockbackForce = 10f;
        public float maxLifetime = 5.5f;

        private float _life;
        private bool _stuck;
        private float _stuckTimer;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static SeekingArrowProjectile Spawn(
            Vector3 origin,
            Vector3 direction,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject root = new GameObject("SeekingArrow");
            root.transform.position = origin;
            Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            root.transform.rotation = Quaternion.LookRotation(dir);

            Color bambooCol = new Color(0.25f, 1f, 0.48f);
            AddArrowPart(root, "Shaft", Vector3.zero, new Vector3(0.055f, 0.055f, 0.72f), new Color(0.92f, 0.96f, 0.92f), false);
            AddArrowPart(root, "Tip", new Vector3(0f, 0f, 0.40f), new Vector3(0.13f, 0.13f, 0.18f), bambooCol, true);
            AddArrowPart(root, "FinH", new Vector3(0f, 0f, -0.32f), new Vector3(0.20f, 0.025f, 0.18f), bambooCol, true);
            AddArrowPart(root, "FinV", new Vector3(0f, 0f, -0.32f), new Vector3(0.025f, 0.20f, 0.18f), bambooCol, true);

            TrailRenderer tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.24f;
            tr.startWidth = 0.09f;
            tr.endWidth = 0.01f;
            tr.material = ProceduralTextures.CreateUnlitMaterial(new Color(0.25f, 1f, 0.48f, 0.85f));

            SeekingArrowProjectile arrow = root.AddComponent<SeekingArrowProjectile>();
            arrow.velocity = dir * arrow.speed;
            arrow.ownerName = attackerName;
            arrow.ownerRoot = attackerRoot;
            arrow.dealDamage = dealDamage;

            if (attackerRoot != null)
            {
                foreach (var c in attackerRoot.GetComponentsInChildren<Collider>(true))
                    arrow._ignored.Add(c);
            }

            return arrow;
        }

        public void OnParried(Vector3 newDir, Transform newOwnerRoot, string newOwnerName)
        {
            _stuck = false;
            _life = 0f;
            ownerRoot = newOwnerRoot;
            ownerName = newOwnerName;
            dealDamage = true;
            _ignored.Clear();
            if (newOwnerRoot != null)
            {
                foreach (var c in newOwnerRoot.GetComponentsInChildren<Collider>(true))
                    _ignored.Add(c);
            }
            speed = Mathf.Max(speed, 32f);
            velocity = newDir.normalized * speed;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_stuck)
            {
                _stuckTimer -= dt;
                if (_stuckTimer <= 0f) Destroy(gameObject);
                return;
            }

            _life += dt;
            if (_life >= maxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            // Gently steer velocity toward nearest alive enemy ("the op")
            PlayerHealth target = FindNearestTarget();
            if (target != null && velocity.sqrMagnitude > 0.01f)
            {
                Vector3 toTarget = (target.transform.position + Vector3.up * 0.15f) - transform.position;
                if (toTarget.sqrMagnitude > 0.04f)
                {
                    Vector3 curDir = velocity.normalized;
                    Vector3 newDir = Vector3.RotateTowards(curDir, toTarget.normalized, turnSpeedDegrees * Mathf.Deg2Rad * dt, 0f);
                    velocity = newDir * velocity.magnitude;
                }
            }

            Vector3 move = velocity * dt;
            float dist = move.magnitude;
            if (dist < 0.0001f) return;

            Vector3 dir = move / dist;
            transform.rotation = Quaternion.LookRotation(dir);

            RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.12f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit closest = default;
            bool found = false;
            float minDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                if (_ignored.Contains(hits[i].collider)) continue;
                if (hits[i].distance < minDist)
                {
                    minDist = hits[i].distance;
                    closest = hits[i];
                    found = true;
                }
            }

            if (found)
            {
                Hitbox hb = closest.collider.GetComponent<Hitbox>();
                PlayerHealth ph = hb != null ? hb.owner : closest.collider.GetComponentInParent<PlayerHealth>();

                if (ph != null && !ph.isDead && (ownerRoot == null || ph.transform != ownerRoot))
                {
                    if (dealDamage)
                    {
                        bool head = hb != null && hb.isHead;
                        bool airborne = !Physics.Raycast(ph.transform.position, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                        int finalDmg = Mathf.RoundToInt(damage * (head ? 1.5f : 1f));
                        string tag = head ? "HEADSHOT" : (airborne ? "AIRSHOT" : "ARROW");
                        Vector3 knock = (dir + Vector3.up * 0.25f).normalized * knockbackForce;

                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(finalDmg, head, knock, WeaponSlot.GrenadeLauncher, "ARROW LAUNCHER", tag);
                        else
                            ph.TakeDamage(finalDmg, ownerName, false, knock, "ARROW LAUNCHER", tag);

                        WeaponController wc = ownerRoot != null ? ownerRoot.GetComponent<WeaponController>() : null;
                        wc?.NotifyHit(finalDmg, head);
                    }

                    SlashArcFX.Spawn(closest.point, -dir, Vector3.right, Vector3.up, new Color(0.25f, 1f, 0.48f), 0.7f);
                    Destroy(gameObject);
                    return;
                }

                // Stick into wall/floor
                _stuck = true;
                _stuckTimer = 1.6f;
                velocity = Vector3.zero;
                transform.position = closest.point - dir * 0.12f;
                ProceduralRetroAudio.PlayGrenadeTick();
            }
            else
            {
                transform.position += move;
            }
        }

        private PlayerHealth FindNearestTarget()
        {
            PlayerHealth[] all = FindObjectsOfType<PlayerHealth>();
            PlayerHealth best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                PlayerHealth ph = all[i];
                if (ph == null || ph.isDead) continue;
                if (ownerRoot != null && ph.transform == ownerRoot) continue;

                float dSq = (ph.transform.position - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = ph;
                }
            }
            return best;
        }

        private static void AddArrowPart(GameObject parent, string n, Vector3 pos, Vector3 scale, Color col, bool emissive)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = n;
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            Collider c = p.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = p.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    col, ProceduralTextures.SolidWhite, Vector2.one, emissive ? col * 0.75f : Color.black, 0f);
            }
        }
    }
}
