using UnityEngine;

namespace LowFiArena
{
    public enum WeaponSlot
    {
        Pistol = 0,
        Railgun = 1,
        RocketLauncher = 2,
        Shotgun = 3,
        SMG = 4,
        LightningGun = 5,
        GrenadeLauncher = 6,
        DiscLauncher = 7
    }

    public struct WeaponStats
    {
        public WeaponSlot slot;
        public string displayName;
        public float cooldown;
        public int damage;
        public float headshotMultiplier;
        public int pellets;
        public float spreadDegrees;
        public bool isProjectile;
        public int startingAmmo;
        public int maxAmmo;
        public int ammoPickup;
        public Color accentColor;
    }

    public static class WeaponDatabase
    {
        public static readonly WeaponStats[] All = new WeaponStats[]
        {
            new WeaponStats
            {
                slot = WeaponSlot.Pistol,
                displayName = "PISTOL",
                cooldown = 0.23f,
                damage = 28,
                headshotMultiplier = 1.6f, // 45 dmg headshot
                pellets = 1,
                spreadDegrees = 0.45f,
                isProjectile = false,
                startingAmmo = 36,
                maxAmmo = 60,
                ammoPickup = 24,
                accentColor = new Color(0.85f, 0.90f, 0.98f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.Railgun,
                displayName = "RAILGUN",
                cooldown = 1.15f,
                damage = 75,
                headshotMultiplier = 1.5f, // 112 dmg one-tap headshot
                pellets = 1,
                spreadDegrees = 0f,
                isProjectile = false,
                startingAmmo = 6,
                maxAmmo = 10,
                ammoPickup = 3,
                accentColor = new Color(0.15f, 0.95f, 1f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.RocketLauncher,
                displayName = "ROCKET",
                cooldown = 0.78f,
                damage = 90,
                headshotMultiplier = 1.0f,
                pellets = 1,
                spreadDegrees = 0f,
                isProjectile = true,
                startingAmmo = 8,
                maxAmmo = 14,
                ammoPickup = 4,
                accentColor = new Color(1f, 0.45f, 0.1f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.Shotgun,
                displayName = "SCATTER",
                cooldown = 0.68f,
                damage = 10,
                headshotMultiplier = 1.3f,
                pellets = 10,
                spreadDegrees = 4.6f,
                isProjectile = false,
                startingAmmo = 10,
                maxAmmo = 16,
                ammoPickup = 5,
                accentColor = new Color(1f, 0.2f, 0.35f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.SMG,
                displayName = "PULSE SMG",
                cooldown = 0.075f,
                damage = 14,
                headshotMultiplier = 1.5f,
                pellets = 1,
                spreadDegrees = 1.15f,
                isProjectile = false,
                startingAmmo = 60,
                maxAmmo = 120,
                ammoPickup = 40,
                accentColor = new Color(1f, 0.88f, 0.2f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.LightningGun,
                displayName = "ARC BEAM",
                cooldown = 0.095f,
                damage = 13,
                headshotMultiplier = 1.25f,
                pellets = 1,
                spreadDegrees = 0.15f,
                isProjectile = false,
                startingAmmo = 70,
                maxAmmo = 120,
                ammoPickup = 35,
                accentColor = new Color(0.42f, 0.72f, 1f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.GrenadeLauncher,
                displayName = "ARROW LAUNCHER",
                cooldown = 0.22f,
                damage = 55,
                headshotMultiplier = 1.5f,
                pellets = 1,
                spreadDegrees = 0f,
                isProjectile = true,
                startingAmmo = 30,
                maxAmmo = 60,
                ammoPickup = 15,
                accentColor = new Color(0.25f, 1f, 0.45f)
            },
            new WeaponStats
            {
                slot = WeaponSlot.DiscLauncher,
                displayName = "DISC RIPPER",
                cooldown = 0.62f,
                damage = 58,
                headshotMultiplier = 1.35f,
                pellets = 1,
                spreadDegrees = 0f,
                isProjectile = true,
                startingAmmo = 10,
                maxAmmo = 18,
                ammoPickup = 5,
                accentColor = new Color(1f, 0.25f, 0.85f)
            }
        };

        public static WeaponStats Get(WeaponSlot slot)
        {
            int i = Mathf.Clamp((int)slot, 0, All.Length - 1);
            return All[i];
        }
    }

    public enum MeleeType
    {
        Knife = 0,
        Katana = 1,
        Hammer = 2,
        Shield = 3
    }

    public struct MeleeStats
    {
        public MeleeType type;
        public string displayName;
        public float cooldown;
        public int damage;
        public float reach;
        public float lungeForce;
        public float knockbackForce;
        public Color accentColor;
    }

    public static class MeleeDatabase
    {
        public static readonly MeleeStats[] All = new MeleeStats[]
        {
            new MeleeStats
            {
                type = MeleeType.Knife,
                displayName = "COMBAT KNIFE",
                cooldown = 0.38f,
                damage = 45,
                reach = 2.35f,
                lungeForce = 6.5f,
                knockbackForce = 10f,
                accentColor = new Color(0.75f, 0.85f, 0.96f)
            },
            new MeleeStats
            {
                type = MeleeType.Katana,
                displayName = "CYBER KATANA",
                cooldown = 0.48f,
                damage = 80,
                reach = 3.05f,
                lungeForce = 12.5f,
                knockbackForce = 13.5f,
                accentColor = new Color(0.20f, 0.95f, 1f)
            },
            new MeleeStats
            {
                type = MeleeType.Hammer,
                displayName = "BONK HAMMER",
                cooldown = 0.78f,
                damage = 110,
                reach = 2.65f,
                lungeForce = 8.0f,
                knockbackForce = 24.0f,
                accentColor = new Color(1f, 0.58f, 0.12f)
            },
            new MeleeStats
            {
                type = MeleeType.Shield,
                displayName = "RIOT DEFLECTOR",
                cooldown = 0.52f,
                damage = 55,
                reach = 2.45f,
                lungeForce = 7.2f,
                knockbackForce = 18.0f,
                accentColor = new Color(0.25f, 0.92f, 0.58f)
            }
        };

        public static MeleeStats Get(MeleeType type)
        {
            int i = Mathf.Clamp((int)type, 0, All.Length - 1);
            return All[i];
        }
    }

    /// <summary>
    /// Marks head/body colliders on characters for clean hitscan & headshot detection.
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        public PlayerHealth owner;
        public bool isHead;
    }
}
