using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Paired momentum-preserving arena portal. Teleports players, bots, rockets, and grenades
    /// while redirecting horizontal velocity along the exit portal's forward direction.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ArenaTeleporter : MonoBehaviour
    {
        public ArenaTeleporter destination;
        public Color portalColor = new Color(0.15f, 0.92f, 1f);
        public float minExitSpeed = 14f;

        private readonly Dictionary<int, float> _cooldowns = new Dictionary<int, float>();
        private Transform _core;

        public void InitializeVisuals(Color col)
        {
            portalColor = col;
            GetComponent<Collider>().isTrigger = true;

            Material frameMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.18f, 0.20f, 0.24f),
                ProceduralTextures.GridWall,
                Vector2.one,
                Color.black,
                0f);
            Material coreMat = ProceduralTextures.CreateRetroMaterial(
                portalColor,
                ProceduralTextures.SolidWhite,
                Vector2.one,
                portalColor * 0.9f,
                0f);

            AddPart("FrameL", new Vector3(-1.15f, 1.4f, 0f), new Vector3(0.24f, 2.8f, 0.34f), frameMat);
            AddPart("FrameR", new Vector3(1.15f, 1.4f, 0f), new Vector3(0.24f, 2.8f, 0.34f), frameMat);
            AddPart("FrameT", new Vector3(0f, 2.75f, 0f), new Vector3(2.54f, 0.26f, 0.34f), frameMat);
            GameObject c = AddPart("PortalCore", new Vector3(0f, 1.35f, 0f), new Vector3(2.05f, 2.55f, 0.14f), coreMat);
            _core = c.transform;
        }

        private GameObject AddPart(string n, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n;
            g.transform.SetParent(transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            Collider c = g.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = g.GetComponent<Renderer>();
            if (r != null) r.material = mat;
            return g;
        }

        private void Update()
        {
            if (_core != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 5.5f) * 0.04f;
                _core.localScale = new Vector3(2.05f * s, 2.55f * s, 0.14f);
            }

            if (destination == null) return;
            Vector3 center = transform.position + Vector3.up * 1.35f;

            // Warp passing rockets, seeking arrows, and ricochet discs cleanly
            foreach (var r in FindObjectsOfType<RocketProjectile>())
            {
                if ((r.transform.position - center).sqrMagnitude <= 3.2f)
                    TryWarpProjectile(r.transform, ref r.velocity, Mathf.Max(r.speed, 28f));
            }
            foreach (var d in FindObjectsOfType<RicochetDiscProjectile>())
            {
                if ((d.transform.position - center).sqrMagnitude <= 3.2f)
                    TryWarpProjectile(d.transform, ref d.velocity, Mathf.Max(d.speed, 30f));
            }
            foreach (var a in FindObjectsOfType<SeekingArrowProjectile>())
            {
                if ((a.transform.position - center).sqrMagnitude <= 3.2f)
                    TryWarpProjectile(a.transform, ref a.velocity, Mathf.Max(a.speed, 24f));
            }
        }

        private void TryWarpProjectile(Transform proj, ref Vector3 vel, float minSpd)
        {
            if (proj == null || destination == null) return;
            int id = proj.GetInstanceID();
            if (!IsReady(id)) return;

            float until = Time.time + 0.45f;
            _cooldowns[id] = until;
            destination.SetCooldown(id, until);

            Vector3 exitFwd = destination.transform.forward;
            exitFwd.y = 0f;
            if (exitFwd.sqrMagnitude < 0.01f) exitFwd = Vector3.forward;
            exitFwd.Normalize();

            float spd = Mathf.Max(vel.magnitude, minSpd);
            Vector3 newDir = (exitFwd + Vector3.up * Mathf.Clamp(vel.normalized.y, -0.35f, 0.35f)).normalized;
            proj.position = destination.transform.position + Vector3.up * 1.35f + exitFwd * 1.55f;
            vel = newDir * spd;
            proj.rotation = Quaternion.LookRotation(newDir);
            ProceduralRetroAudio.PlayTeleporter();
        }

        public void SetCooldown(int id, float until) => _cooldowns[id] = until;

        private bool IsReady(int id)
        {
            return !_cooldowns.TryGetValue(id, out float until) || Time.time >= until;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (destination == null) return;
            QuakeMovement qm = other.GetComponentInParent<QuakeMovement>();
            if (qm != null) { TryTeleportPlayer(qm); return; }

            ArenaBotAI bot = other.GetComponentInParent<ArenaBotAI>();
            if (bot != null) { TryTeleportBot(bot); return; }
        }

        public void TryTeleportPlayer(QuakeMovement qm)
        {
            if (destination == null || qm == null) return;
            int id = qm.GetInstanceID();
            if (!IsReady(id)) return;

            float until = Time.time + 0.65f;
            _cooldowns[id] = until;
            destination.SetCooldown(id, until);

            Vector3 horiz = new Vector3(qm.velocity.x, 0f, qm.velocity.z);
            float spd = Mathf.Max(horiz.magnitude, minExitSpeed);
            Vector3 exitFwd = destination.transform.forward;
            exitFwd.y = 0f;
            if (exitFwd.sqrMagnitude < 0.01f) exitFwd = Vector3.forward;
            exitFwd.Normalize();

            float keptY = Mathf.Max(qm.velocity.y, 2.2f);
            Vector3 exitPos = destination.transform.position + exitFwd * 1.65f;
            float exitYaw = destination.transform.eulerAngles.y;

            qm.TeleportPreserveVelocity(exitPos, exitYaw, exitFwd * spd + Vector3.up * keptY);
            ProceduralRetroAudio.PlayTeleporter();
        }

        public void TryTeleportBot(ArenaBotAI bot)
        {
            if (destination == null || bot == null) return;
            int id = bot.GetInstanceID();
            if (!IsReady(id)) return;

            float until = Time.time + 0.85f;
            _cooldowns[id] = until;
            destination.SetCooldown(id, until);

            Vector3 exitFwd = destination.transform.forward;
            exitFwd.y = 0f;
            if (exitFwd.sqrMagnitude < 0.01f) exitFwd = Vector3.forward;
            exitFwd.Normalize();

            bot.Teleport(destination.transform.position + exitFwd * 1.65f, destination.transform.eulerAngles.y);
            bot.ApplyJumpPad(exitFwd * minExitSpeed + Vector3.up * 3.5f, true);
        }
    }
}
