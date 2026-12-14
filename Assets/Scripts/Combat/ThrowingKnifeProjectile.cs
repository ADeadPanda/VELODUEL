using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Fast skillshot throwing blade fired via RMB while holding the Combat Knife.
    /// Sticks into arena geometry on impact for pickup retrieval and grants high damage on hit.
    /// </summary>
    public class ThrowingKnifeProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public string ownerName;
        public Transform ownerRoot;
        public bool dealDamage = true;

        public float speed = 44f;
        public float gravity = 11.5f;
        public int damage = 65;

        private bool _stuck;
        private float _lifeTimer = 8f;
        private readonly HashSet<Collider> _ignored = new HashSet<Collider>();

        public static ThrowingKnifeProjectile Spawn(
            Vector3 origin,
            Vector3 direction,
            string attackerName,
            Transform attackerRoot,
            bool dealDamage = true)
        {
            GameObject go = WeaponViewmodel.BuildMeleeMesh(MeleeType.Knife, 1.35f);
            go.name = "ThrowingKnife";
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction);

            ThrowingKnifeProjectile blade = go.AddComponent<ThrowingKnifeProjectile>();
            blade.velocity = direction.normalized * blade.speed;
            blade.ownerName = attackerName;
            blade.ownerRoot = attackerRoot;
            blade.dealDamage = dealDamage;

            if (attackerRoot != null)
            {
                foreach (var c in attackerRoot.GetComponentsInChildren<Collider>(true))
                    blade._ignored.Add(c);
            }

            return blade;
        }

        private void Update()
        {
            _lifeTimer -= Time.deltaTime;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_stuck)
            {
                if (ownerRoot != null && Vector3.Distance(transform.position, ownerRoot.position) <= 1.75f)
                {
                    WeaponController wc = ownerRoot.GetComponent<WeaponController>();
                    if (wc != null) wc.RefillThrowingKnife();
                    ProceduralRetroAudio.PlayPickup();
                    Destroy(gameObject);
                }
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            velocity.y -= gravity * dt;
            Vector3 move = velocity * dt;
            float dist = move.magnitude;
            if (dist < 0.0001f) return;

            Vector3 dir = move / dist;
            transform.rotation = Quaternion.LookRotation(dir);
            transform.Rotate(Vector3.right * (720f * Time.deltaTime), Space.Self);

            RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.14f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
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
                Hitbox hb = closest.collider.GetComponent<Hitbox>();
                PlayerHealth ph = hb != null ? hb.owner : closest.collider.GetComponentInParent<PlayerHealth>();
                if (ph != null && !ph.isDead && (ownerRoot == null || ph.transform != ownerRoot))
                {
                    if (dealDamage)
                    {
                        bool head = hb != null && hb.isHead;
                        int finalDmg = head ? 98 : damage;
                        Vector3 knock = dir * 9f + Vector3.up * 3f;
                        string tag = head ? "HEADSHOT" : "THROW";

                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(finalDmg, head, knock, WeaponSlot.Pistol, "THROW KNIFE", tag);
                        else
                            ph.TakeDamage(finalDmg, ownerName, false, knock, "THROW KNIFE", tag);

                        WeaponController wc = ownerRoot != null ? ownerRoot.GetComponent<WeaponController>() : null;
                        wc?.NotifyHit(finalDmg, head);
                    }
                    ProceduralRetroAudio.PlayMeleeHit();
                    Destroy(gameObject);
                    return;
                }

                // Stick into wall for retrieval
                _stuck = true;
                velocity = Vector3.zero;
                transform.position = closest.point + closest.normal * 0.12f;
                transform.rotation = Quaternion.LookRotation(-closest.normal);
                ProceduralRetroAudio.PlayGrenadeTick();
            }
            else
            {
                transform.position += move;
            }
        }
    }
}
