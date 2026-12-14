using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Lethal void plane for floating-platform arenas (e.g. Sky Towers).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VoidHazard : MonoBehaviour
    {
        public string hazardName = "THE VOID";
        public string causeText = "VOID FALL";

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            Eliminate(other.GetComponentInParent<PlayerHealth>());
        }

        public void Eliminate(PlayerHealth ph)
        {
            if (ph == null || ph.isDead)
                return;

            // Clear armor first so void/lava fall always eliminates immediately
            ph.armor = 0;
            ph.TakeDamage(999, hazardName, false, Vector3.zero, causeText);
        }
    }
}
