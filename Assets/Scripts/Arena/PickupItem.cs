using UnityEngine;

namespace LowFiArena
{
    public enum PickupType
    {
        Health,
        Armor,
        Weapon,
        Grenade,
        Ammo,
        Melee,
        ConcussionGrenade,
        Tripmine,
        QuadDamage,
        MegaArmor,
        VortexGrenade
    }

    /// <summary>
    /// Classic timed arena pickup with distinct multi-part 3D models and a glowing base pad.
    /// Supports Health, Armor, Ammo Crates, Frag Grenades, Melee Weapons, and swappable 2-gun Pickups.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PickupItem : MonoBehaviour
    {
        public PickupType pickupType = PickupType.Health;
        public WeaponSlot weaponSlot = WeaponSlot.Railgun;
        public MeleeType meleeType = MeleeType.Katana;
        public int amount = 25;
        public float respawnTime = 12f;

        private float _respawnTimer;
        private Transform _visual;
        private Renderer _padRenderer;
        private bool _available = true;
        private Transform _followPlatform;
        private Vector3 _followLocalOffset;

        public bool IsAvailable => _available;

        public void AttachToPlatform(Transform platform, Vector3 localOffset)
        {
            _followPlatform = platform;
            _followLocalOffset = localOffset;
            SyncPlatformPosition();
        }

        private void SyncPlatformPosition()
        {
            if (_followPlatform != null)
                transform.position = _followPlatform.TransformPoint(_followLocalOffset);
        }

        public void InitializeMelee(MeleeType melee)
        {
            meleeType = melee;
            Initialize(PickupType.Melee, WeaponSlot.Pistol, 1);
        }

        public void Initialize(PickupType type, WeaponSlot weapon = WeaponSlot.Railgun, int customAmount = 25)
        {
            pickupType = type;
            weaponSlot = weapon;
            amount = customAmount;
            if (type == PickupType.QuadDamage || type == PickupType.MegaArmor)
                respawnTime = 30f;
            GetComponent<Collider>().isTrigger = true;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
            }

            Color accentCol = GetAccentColor();

            // Base pedestal pad
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "PickupPad";
            pad.transform.SetParent(transform, false);
            pad.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            pad.transform.localScale = new Vector3(1.25f, 0.12f, 1.25f);
            RemoveCollider(pad);
            _padRenderer = pad.GetComponent<Renderer>();
            if (_padRenderer != null)
            {
                _padRenderer.material = ProceduralTextures.CreateRetroMaterial(
                    accentCol * 0.7f,
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    accentCol * 0.45f,
                    0f);
            }

            // Floating multi-part 3D pickup visual
            GameObject visRoot = new GameObject("Visual");
            visRoot.transform.SetParent(transform, false);
            _visual = visRoot.transform;

            switch (type)
            {
                case PickupType.Weapon:
                    BuildWeaponVisual(visRoot, weapon);
                    break;
                case PickupType.Melee:
                    BuildMeleeVisual(visRoot, meleeType);
                    break;
                case PickupType.Health:
                    BuildHealthCrossVisual(visRoot);
                    break;
                case PickupType.Armor:
                    BuildArmorShieldVisual(visRoot);
                    break;
                case PickupType.Grenade:
                    BuildGrenadeClusterVisual(visRoot);
                    break;
                case PickupType.Ammo:
                    BuildAmmoCrateVisual(visRoot);
                    break;
                case PickupType.ConcussionGrenade:
                    BuildImpulseGrenadeVisual(visRoot);
                    break;
                case PickupType.Tripmine:
                    BuildTripmineVisual(visRoot);
                    break;
                case PickupType.QuadDamage:
                    BuildQuadDamageVisual(visRoot);
                    break;
                case PickupType.MegaArmor:
                    BuildMegaArmorVisual(visRoot);
                    break;
                case PickupType.VortexGrenade:
                    BuildVortexVisual(visRoot);
                    break;
            }
        }

        public void ResetPickup()
        {
            SyncPlatformPosition();
            _available = true;
            _respawnTimer = 0f;
            if (_visual != null)
                _visual.gameObject.SetActive(true);
            if (_padRenderer != null)
            {
                Color c = GetAccentColor();
                _padRenderer.material.color = c * 0.7f;
                if (_padRenderer.material.HasProperty("_EmissionColor"))
                    _padRenderer.material.SetColor("_EmissionColor", c * 0.45f);
            }
        }

        private void Update()
        {
            SyncPlatformPosition();

            if (!_available)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    ResetPickup();
                return;
            }

            if (_visual != null)
            {
                _visual.Rotate(Vector3.up, 85f * Time.deltaTime, Space.World);
                _visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.14f, 0f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryCollect(other.GetComponentInParent<PlayerHealth>());
        }

        private void OnTriggerStay(Collider other)
        {
            TryCollect(other.GetComponentInParent<PlayerHealth>());
        }

        public void TryCollect(PlayerHealth ph)
        {
            if (!_available || ph == null || ph.isDead)
                return;

            ArenaGameMode gm = ArenaMatchManager.Instance != null ? ArenaMatchManager.Instance.activeGameMode : ArenaGameMode.ClassicDuel;
            bool weaponLockedMode = gm == ArenaGameMode.Instagib || gm == ArenaGameMode.GunGame ||
                                    gm == ArenaGameMode.OneInChamber || gm == ArenaGameMode.BladeDuel;
            if (weaponLockedMode && pickupType == PickupType.Weapon)
                return;
            if (gm == ArenaGameMode.OneInChamber && pickupType == PickupType.Ammo)
                return;
            if (gm == ArenaGameMode.BladeDuel && (pickupType == PickupType.Ammo || pickupType == PickupType.Grenade ||
                pickupType == PickupType.ConcussionGrenade || pickupType == PickupType.Tripmine || pickupType == PickupType.VortexGrenade))
                return;

            bool consumed = false;

            if (pickupType == PickupType.Health)
            {
                if (ph.health < ph.maxHealth + 25)
                {
                    ph.ApplyPickup(amount, 0);
                    consumed = true;
                }
            }
            else if (pickupType == PickupType.Armor)
            {
                if (ph.armor < ph.maxArmor)
                {
                    ph.ApplyPickup(0, amount);
                    consumed = true;
                }
            }
            else if (pickupType == PickupType.Weapon)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.TryPickupOrPromptWeapon(this);
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantWeaponPickup(weaponSlot);
                }
            }
            else if (pickupType == PickupType.Grenade)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantGrenades(amount);
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantGrenades(amount);
                }
            }
            else if (pickupType == PickupType.Ammo)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantAmmoPack();
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantAmmoPack();
                }
            }
            else if (pickupType == PickupType.Melee)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantMeleePickup(meleeType);
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantMeleePickup(meleeType);
                }
            }
            else if (pickupType == PickupType.ConcussionGrenade)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantImpulseGrenades(amount);
            }
            else if (pickupType == PickupType.Tripmine)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantTripmines(amount);
            }
            else if (pickupType == PickupType.QuadDamage)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantQuadDamage(12f);
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantQuadDamage(12f);
                }
            }
            else if (pickupType == PickupType.MegaArmor)
            {
                int cap = Mathf.Max(ph.maxArmor + 100, 200);
                if (ph.armor < cap)
                {
                    ph.ApplyMegaArmor(100);
                    consumed = true;
                    WeaponController wc = ph.GetComponent<WeaponController>();
                    if (wc != null)
                    {
                        wc.pickupToastText = "MEGA ARMOR +100!";
                        wc.pickupToastTimer = 2.0f;
                    }
                }
            }
            else if (pickupType == PickupType.VortexGrenade)
            {
                WeaponController wc = ph.GetComponent<WeaponController>();
                if (wc != null)
                    consumed = wc.GrantVortexGrenades(amount);
                else
                {
                    ArenaBotAI bot = ph.GetComponent<ArenaBotAI>();
                    if (bot != null)
                        consumed = bot.GrantVortexGrenades(amount);
                }
            }

            if (consumed)
                MarkConsumed(ph.isLocalPlayer);
        }

        public void ConsumeFromSwap(bool playAudio)
        {
            if (!_available) return;
            MarkConsumed(playAudio);
        }

        private void MarkConsumed(bool playAudio)
        {
            _available = false;
            _respawnTimer = respawnTime;
            if (_visual != null) _visual.gameObject.SetActive(false);

            if (_padRenderer != null)
            {
                _padRenderer.material.color = new Color(0.18f, 0.19f, 0.22f);
                if (_padRenderer.material.HasProperty("_EmissionColor"))
                    _padRenderer.material.SetColor("_EmissionColor", Color.black);
            }

            if (playAudio)
                ProceduralRetroAudio.PlayPickup();
        }

        private Color GetAccentColor()
        {
            switch (pickupType)
            {
                case PickupType.Health: return new Color(0.2f, 0.95f, 0.45f);
                case PickupType.Armor: return new Color(0.15f, 0.85f, 1f);
                case PickupType.Grenade: return new Color(0.35f, 1f, 0.35f);
                case PickupType.ConcussionGrenade: return new Color(0.25f, 0.85f, 1f);
                case PickupType.Tripmine: return new Color(1f, 0.25f, 0.3f);
                case PickupType.Ammo: return new Color(1f, 0.78f, 0.18f);
                case PickupType.QuadDamage: return new Color(0.76f, 0.25f, 1f);
                case PickupType.MegaArmor: return new Color(0.15f, 1f, 0.92f);
                case PickupType.VortexGrenade: return new Color(0.68f, 0.30f, 1f);
                case PickupType.Melee: return MeleeDatabase.Get(meleeType).accentColor;
                default: return WeaponDatabase.Get(weaponSlot).accentColor;
            }
        }

        private static void BuildMeleeVisual(GameObject root, MeleeType melee)
        {
            GameObject mesh = WeaponViewmodel.BuildMeleeMesh(melee, 1.85f);
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localPosition = new Vector3(0f, -0.05f, -0.15f);
            mesh.transform.localRotation = Quaternion.Euler(22f, 0f, -24f);
        }

        private static void BuildWeaponVisual(GameObject root, WeaponSlot slot)
        {
            GameObject mesh = WeaponViewmodel.BuildWeaponMesh(slot, 1.85f);
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localPosition = new Vector3(0f, 0.05f, -0.35f);
            mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        }

        private static void BuildHealthCrossVisual(GameObject root)
        {
            AddVisualBox(root, "Case", Vector3.zero, new Vector3(0.68f, 0.68f, 0.24f), new Color(0.92f, 0.95f, 0.96f), false);
            AddVisualBox(root, "CrossV", new Vector3(0f, 0f, 0f), new Vector3(0.20f, 0.48f, 0.30f), new Color(0.18f, 0.96f, 0.42f), true);
            AddVisualBox(root, "CrossH", new Vector3(0f, 0f, 0f), new Vector3(0.48f, 0.20f, 0.30f), new Color(0.18f, 0.96f, 0.42f), true);
        }

        private static void BuildArmorShieldVisual(GameObject root)
        {
            AddVisualBox(root, "Plate", Vector3.zero, new Vector3(0.62f, 0.68f, 0.20f), new Color(0.18f, 0.36f, 0.56f), false);
            AddVisualBox(root, "Trim", new Vector3(0f, 0.16f, 0f), new Vector3(0.72f, 0.22f, 0.24f), new Color(0.15f, 0.85f, 1f), true);
            AddVisualBox(root, "Core", new Vector3(0f, -0.04f, 0f), new Vector3(0.24f, 0.24f, 0.26f), new Color(0.35f, 0.96f, 1f), true);
        }

        private static void BuildGrenadeClusterVisual(GameObject root)
        {
            AddVisualBox(root, "G1", new Vector3(-0.17f, -0.04f, 0f), new Vector3(0.24f, 0.32f, 0.24f), new Color(0.22f, 0.78f, 0.30f), true);
            AddVisualBox(root, "G1Top", new Vector3(-0.17f, 0.16f, 0f), new Vector3(0.12f, 0.10f, 0.12f), new Color(1f, 0.30f, 0.18f), true);
            AddVisualBox(root, "G2", new Vector3(0.17f, 0.04f, 0.08f), new Vector3(0.24f, 0.32f, 0.24f), new Color(0.22f, 0.78f, 0.30f), true);
            AddVisualBox(root, "G2Top", new Vector3(0.17f, 0.24f, 0.08f), new Vector3(0.12f, 0.10f, 0.12f), new Color(1f, 0.30f, 0.18f), true);
        }

        private static void BuildAmmoCrateVisual(GameObject root)
        {
            AddVisualBox(root, "Crate", new Vector3(0f, -0.05f, 0f), new Vector3(0.72f, 0.44f, 0.48f), new Color(0.24f, 0.26f, 0.30f), false);
            AddVisualBox(root, "Band", new Vector3(0f, -0.05f, 0f), new Vector3(0.75f, 0.12f, 0.51f), new Color(1f, 0.78f, 0.18f), true);
            AddVisualBox(root, "Bullet1", new Vector3(-0.18f, 0.22f, 0f), new Vector3(0.10f, 0.18f, 0.26f), new Color(1f, 0.85f, 0.25f), true);
            AddVisualBox(root, "Bullet2", new Vector3(0f, 0.22f, 0f), new Vector3(0.10f, 0.18f, 0.26f), new Color(1f, 0.85f, 0.25f), true);
            AddVisualBox(root, "Bullet3", new Vector3(0.18f, 0.22f, 0f), new Vector3(0.10f, 0.18f, 0.26f), new Color(1f, 0.85f, 0.25f), true);
        }

        private static void BuildImpulseGrenadeVisual(GameObject root)
        {
            AddVisualBox(root, "Orb1", new Vector3(-0.15f, -0.02f, 0f), new Vector3(0.26f, 0.28f, 0.26f), new Color(0.18f, 0.72f, 1f), true);
            AddVisualBox(root, "Ring1", new Vector3(-0.15f, -0.02f, 0f), new Vector3(0.32f, 0.08f, 0.32f), Color.white, true);
            AddVisualBox(root, "Orb2", new Vector3(0.17f, 0.08f, 0.05f), new Vector3(0.26f, 0.28f, 0.26f), new Color(0.18f, 0.72f, 1f), true);
        }

        private static void BuildTripmineVisual(GameObject root)
        {
            AddVisualBox(root, "Box", Vector3.zero, new Vector3(0.46f, 0.46f, 0.20f), new Color(0.20f, 0.22f, 0.26f), false);
            AddVisualBox(root, "Core", new Vector3(0f, 0f, 0.11f), new Vector3(0.22f, 0.22f, 0.08f), new Color(1f, 0.20f, 0.22f), true);
            AddVisualBox(root, "Ray", new Vector3(0f, 0f, 0.35f), new Vector3(0.06f, 0.06f, 0.48f), new Color(1f, 0.25f, 0.25f), true);
        }

        private static void BuildQuadDamageVisual(GameObject root)
        {
            Color purple = new Color(0.76f, 0.25f, 1f);
            AddVisualBox(root, "Q_Core", Vector3.zero, new Vector3(0.32f, 0.56f, 0.32f), purple, true);
            AddVisualBox(root, "Q_WingL", new Vector3(-0.26f, 0.10f, 0f), new Vector3(0.16f, 0.42f, 0.18f), Color.white, true);
            AddVisualBox(root, "Q_WingR", new Vector3(0.26f, 0.10f, 0f), new Vector3(0.16f, 0.42f, 0.18f), Color.white, true);
            AddVisualBox(root, "Q_Ring", new Vector3(0f, -0.18f, 0f), new Vector3(0.64f, 0.10f, 0.64f), purple, true);
        }

        private static void BuildMegaArmorVisual(GameObject root)
        {
            Color teal = new Color(0.15f, 1f, 0.92f);
            AddVisualBox(root, "M_Plate", Vector3.zero, new Vector3(0.74f, 0.78f, 0.24f), new Color(0.10f, 0.34f, 0.42f), false);
            AddVisualBox(root, "M_Trim", new Vector3(0f, 0.22f, 0f), new Vector3(0.84f, 0.22f, 0.28f), teal, true);
            AddVisualBox(root, "M_Chest", new Vector3(0f, -0.05f, 0f), new Vector3(0.34f, 0.34f, 0.30f), Color.white, true);
        }

        private static void BuildVortexVisual(GameObject root)
        {
            Color violet = new Color(0.68f, 0.30f, 1f);
            AddVisualBox(root, "V_Orb", Vector3.zero, new Vector3(0.38f, 0.38f, 0.38f), violet, true);
            AddVisualBox(root, "V_Ring1", Vector3.zero, new Vector3(0.62f, 0.08f, 0.62f), Color.white, true);
            AddVisualBox(root, "V_Ring2", Vector3.zero, new Vector3(0.08f, 0.62f, 0.62f), violet, true);
        }

        private static void AddVisualBox(GameObject parent, string name, Vector3 pos, Vector3 scale, Color color, bool emissive)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            RemoveCollider(part);

            Renderer r = part.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    color,
                    ProceduralTextures.SolidWhite,
                    Vector2.one,
                    emissive ? color * 0.45f : Color.black,
                    0f);
            }
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                c.enabled = false;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
    }
}
