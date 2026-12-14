using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Spinning cyber-disc projectile fired by the DISC RIPPER.
    /// Ricochets off arena surfaces up to 3 times, gaining speed on each bounce, and can be parried.
    /// </summary>
    public class RicochetDiscProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;

        public float speed = 38f;
        public float damage = 58f;
        public float knockbackForce = 14f;
        public int maxBounces = 3;
        public float maxLifetime = 5.0f;

        private int _bouncesLeft;
        private int _bouncesUsed;
        private float _life;
        private Transform _rotor;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static RicochetDiscProjectile Spawn(
            Vector3 origin,
            Vector3 direction,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject root = new GameObject("RicochetDisc");
            root.transform.position = origin;
            Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            root.transform.rotation = Quaternion.LookRotation(dir);

            GameObject rotor = new GameObject("DiscRotor");
            rotor.transform.SetParent(root.transform, false);

            Color magenta = new Color(1f, 0.25f, 0.85f);
            AddDiscPart(rotor, "BladeMain", Vector3.zero, new Vector3(0.46f, 0.055f, 0.46f), magenta, true);
            AddDiscPart(rotor, "BladeCross", Vector3.zero, new Vector3(0.36f, 0.07f, 0.36f), new Color(0.92f, 0.96f, 1f), false, 45f);
            AddDiscPart(rotor, "CoreHub", Vector3.zero, new Vector3(0.14f, 0.11f, 0.14f), Color.white, true);

            TrailRenderer tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.material = ProceduralTextures.CreateUnlitMaterial(new Color(1f, 0.30f, 0.88f, 0.85f));

            RicochetDiscProjectile disc = root.AddComponent<RicochetDiscProjectile>();
            disc.velocity = dir * disc.speed;
            disc.ownerName = attackerName;
            disc.ownerRoot = attackerRoot;
            disc.dealDamage = dealDamage;
            disc._bouncesLeft = disc.maxBounces;
            disc._rotor = rotor.transform;

            if (attackerRoot != null)
            {
                foreach (var c in attackerRoot.GetComponentsInChildren<Collider>(true))
                    disc._ignored.Add(c);
            }

            return disc;
        }

        public void OnParried(Vector3 newDir, Transform newOwnerRoot, string newOwnerName)
        {
            _life = 0f;
            _bouncesLeft = maxBounces + 1;
            ownerRoot = newOwnerRoot;
            ownerName = newOwnerName;
            dealDamage = true;
            _ignored.Clear();
            if (newOwnerRoot != null)
            {
                foreach (var c in newOwnerRoot.GetComponentsInChildren<Collider>(true))
                    _ignored.Add(c);
            }
            speed = Mathf.Max(speed * 1.25f, 48f);
            velocity = newDir.normalized * speed;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _life += dt;
            if (_life >= maxLifetime)
            {
                DeathBurstFX.Spawn(transform.position, new Color(1f, 0.25f, 0.85f));
                Destroy(gameObject);
                return;
            }

            if (_rotor != null)
                _rotor.Rotate(Vector3.up, 1180f * dt, Space.Self);

            Vector3 move = velocity * dt;
            float dist = move.magnitude;
            if (dist < 0.0001f) return;

            Vector3 dir = move / dist;
            RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.18f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit closest = default;
            bool found = false;
            float best = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                // Ignore self only before first wall bounce so banked shots stay exciting
                if (_bouncesUsed == 0 && _ignored.Contains(hits[i].collider))
                    continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    closest = hits[i];
                    found = true;
                }
            }

            if (found)
            {
                Hitbox hb = closest.collider.GetComponent<Hitbox>();
                PlayerHealth ph = hb != null ? hb.owner : closest.collider.GetComponentInParent<PlayerHealth>();
                if (ph != null && !ph.isDead && (_bouncesUsed > 0 || ownerRoot == null || ph.transform != ownerRoot))
                {
                    if (dealDamage)
                    {
                        bool isSelf = ownerRoot != null && ph.transform == ownerRoot;
                        bool head = hb != null && hb.isHead;
                        int dmg = Mathf.RoundToInt(damage * (head ? 1.35f : 1f) * (_bouncesUsed > 0 ? 1.15f : 1f));
                        Vector3 knock = dir * knockbackForce + Vector3.up * 3.5f;
                        string tag = _bouncesUsed > 0 ? "RICOCHET" : (head ? "HEADSHOT" : "");

                        if (!isSelf && Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(dmg, head || _bouncesUsed > 0, knock, WeaponSlot.DiscLauncher, "DISC RIPPER", tag);
                        else
                            ph.TakeDamage(dmg, ownerName, isSelf, knock, "DISC RIPPER", tag);

                        if (!isSelf && ownerRoot != null)
                        {
                            WeaponController wc = ownerRoot.GetComponent<WeaponController>();
                            wc?.NotifyHit(dmg, head || _bouncesUsed > 0);
                            if (head) ArenaMatchManager.Instance?.RecordHeadshot();
                            wc?.HealFromVampire(dmg);
                        }
                    }

                    DeathBurstFX.Spawn(closest.point, new Color(1f, 0.25f, 0.85f));
                    Destroy(gameObject);
                    return;
                }

                // Arena geometry bounce
                if (_bouncesLeft > 0)
                {
                    _bouncesLeft--;
                    _bouncesUsed++;
                    transform.position += dir * Mathf.Max(0f, closest.distance - 0.03f);
                    velocity = Vector3.Reflect(velocity, closest.normal) * 1.08f;
                    transform.rotation = Quaternion.LookRotation(velocity.normalized);
                    ProceduralRetroAudio.PlayDiscBounce();
                    return;
                }

                DeathBurstFX.Spawn(closest.point, new Color(1f, 0.25f, 0.85f));
                Destroy(gameObject);
            }
            else
            {
                transform.position += move;
            }
        }

        private static void AddDiscPart(GameObject parent, string name, Vector3 pos, Vector3 scale, Color col, bool emissive, float yAngle = 0f)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name;
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            if (Mathf.Abs(yAngle) > 0.1f)
                p.transform.localRotation = Quaternion.Euler(0f, yAngle, 0f);
            Collider c = p.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = p.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    col, ProceduralTextures.SolidWhite, Vector2.one, emissive ? col * 0.8f : Color.black, 0f);
            }
        }
    }
}
