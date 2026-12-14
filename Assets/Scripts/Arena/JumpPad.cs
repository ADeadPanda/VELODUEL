using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Classic arena launch pad that propels players and bots into the air.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class JumpPad : MonoBehaviour
    {
        public Vector3 launchVelocity = new Vector3(0f, 19f, 0f);
        public bool overrideVertical = true;
        public float cooldown = 0.25f;

        private readonly Dictionary<int, float> _lastTriggerTime = new Dictionary<int, float>();

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            TryLaunch(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryLaunch(other);
        }

        private void TryLaunch(Collider other)
        {
            QuakeMovement move = other.GetComponentInParent<QuakeMovement>();
            if (move != null)
            {
                TriggerForPlayer(move);
                return;
            }

            int id = other.transform.root.GetInstanceID();
            if (_lastTriggerTime.TryGetValue(id, out float t) && Time.time - t < cooldown)
                return;

            ArenaBotAI bot = other.GetComponentInParent<ArenaBotAI>();
            if (bot != null)
            {
                _lastTriggerTime[id] = Time.time;
                bot.ApplyJumpPad(launchVelocity, overrideVertical);
            }
        }

        public void TriggerForPlayer(QuakeMovement move)
        {
            if (move == null) return;
            int id = move.transform.root.GetInstanceID();
            if (_lastTriggerTime.TryGetValue(id, out float t) && Time.time - t < cooldown)
                return;

            _lastTriggerTime[id] = Time.time;
            if (overrideVertical)
                move.velocity.y = 0f;
            move.AddImpulse(launchVelocity, true);
            ProceduralRetroAudio.PlayJumpPad();
        }
    }
}
