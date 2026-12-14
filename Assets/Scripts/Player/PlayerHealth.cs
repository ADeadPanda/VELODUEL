using System;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Classic Arena FPS health + armor pool (armor absorbs 66% of incoming non-self damage).
    /// Attached to both the local player and opponent (bot or networked).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public string playerName = "Player";
        public bool isLocalPlayer;
        public int maxHealth = 100;
        public int maxArmor = 100;

        public int health = 100;
        public int armor = 50;
        public bool isDead;
        public bool godMode;

        public float damageFlashTimer;
        public string lastAttackerName = "";
        public string lastAttackerWeapon = "";
        public string lastAttackerTag = "";
        public bool isGuardBlocking;
        public event Action<PlayerHealth, string, int> OnDamaged;
        public event Action<PlayerHealth, string> OnKilled;

        public void ResetVitals()
        {
            health = maxHealth;
            armor = 50;
            isDead = false;
            damageFlashTimer = 0f;
            lastAttackerName = "";
            lastAttackerWeapon = "";
            lastAttackerTag = "";
            isGuardBlocking = false;
        }

        private void Update()
        {
            if (damageFlashTimer > 0f)
                damageFlashTimer = Mathf.Max(0f, damageFlashTimer - Time.deltaTime);
        }

        public void ApplyPickup(int healAmount, int armorAmount)
        {
            if (isDead) return;
            health = Mathf.Min(maxHealth + 25, health + healAmount);
            armor = Mathf.Min(maxArmor, armor + armorAmount);
        }

        public void ApplyMegaArmor(int armorAmount)
        {
            if (isDead) return;
            int cap = Mathf.Max(maxArmor + 100, 200);
            armor = Mathf.Min(cap, armor + armorAmount);
        }

        public void TakeDamage(int amount, string attackerName, bool isSelfDamage = false, Vector3 knockback = default, string weaponName = "", string killTag = "")
        {
            if (isDead || godMode || amount <= 0)
                return;

            lastAttackerName = attackerName;
            if (!string.IsNullOrEmpty(weaponName))
                lastAttackerWeapon = weaponName;
            lastAttackerTag = killTag ?? "";

            if (!isSelfDamage && isGuardBlocking)
            {
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * 0.35f));
                knockback *= 0.45f;
                ProceduralRetroAudio.PlayMeleeParry();
            }

            QuakeMovement move = GetComponent<QuakeMovement>();
            if (move != null && knockback.sqrMagnitude > 0.01f)
                move.AddImpulse(knockback);
            else
            {
                ArenaBotAI bot = GetComponent<ArenaBotAI>();
                if (bot != null && knockback.sqrMagnitude > 0.01f)
                    bot.ApplyKnockback(knockback);
            }

            int actualDamage = amount;
            if (!isSelfDamage && armor > 0)
            {
                int absorbed = Mathf.Min(armor, Mathf.RoundToInt(amount * 0.66f));
                armor -= absorbed;
                actualDamage -= absorbed;
            }

            health -= actualDamage;
            damageFlashTimer = 0.25f;

            OnDamaged?.Invoke(this, attackerName, amount);

            if (health <= 0)
            {
                health = 0;
                isDead = true;
                OnKilled?.Invoke(this, attackerName);
            }
        }
    }
}
