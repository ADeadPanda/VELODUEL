using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Generates an articulated higher-fidelity tactical cyber-runner character model
    /// with sculpted helmet, layered armor plates, backpack thrusters, multi-joint limbs,
    /// animated sprint/knee-bend kinematics, and synchronized hitboxes.
    /// </summary>
    public class OpponentVisual : MonoBehaviour
    {
        public Transform headTransform;
        public Transform weaponMount;
        public Transform backMeleeMount;

        private GameObject _heldWeaponMesh;
        private GameObject _backMeleeMesh;
        private WeaponSlot _lastWeapon = (WeaponSlot)255;
        private MeleeType _lastMelee = (MeleeType)255;
        private bool _lastBackBamboo;

        private Transform _torsoRig;
        private Transform _shoulderL;
        private Transform _shoulderR;
        private Transform _forearmL;
        private Transform _forearmR;
        private Transform _hipL;
        private Transform _hipR;
        private Transform _shinL;
        private Transform _shinR;

        private readonly List<Renderer> _primaryArmorRends = new List<Renderer>(16);
        private readonly List<Renderer> _secondaryTrimRends = new List<Renderer>(12);
        private readonly List<Renderer> _emissiveTrimRends = new List<Renderer>(10);
        private readonly List<Renderer> _visorRends = new List<Renderer>(4);
        private readonly List<Renderer> _headShellRends = new List<Renderer>(4);

        private GameObject _pandaCosmetics;
        private GameObject _ownerHalo;
        private GameObject _queenHalo;
        private GameObject _neonOrbitRig;
        private GameObject _shadowFlameRig;
        private GameObject _phantomSpireRig;
        private GameObject _quadAura;
        private bool _baseOwnerFlair;
        private bool _baseQueenFlair;
        private bool _ownerFlairActive;
        private bool _queenFlairActive;
        private PlayerEffectFlags _grantedEffects;
        private float _sparkleTimer;
        private bool _pandaActive;
        private bool _quadActive;

        private Color _defaultTeamColor;
        private Color _customVisorColor = new Color(1f, 0.9f, 0.2f);
        private Color _customTrailColor;
        private bool _hasCustomVisor;
        private bool _hasCustomTrail;
        private TrailRenderer _speedTrail;
        private Vector3 _prevWorldPos;
        private float _animPhase;

        public string ActiveTauntText { get; private set; } = "";
        public float TauntTimer { get; private set; }
        public WeaponSlot CurrentWeaponSlot => _lastWeapon == (WeaponSlot)255 ? WeaponSlot.Pistol : _lastWeapon;
        public Color TeamColor => _defaultTeamColor;
        public Color VisorColor => _pandaActive ? new Color(0.22f, 1f, 0.48f) : (_hasCustomVisor ? _customVisorColor : new Color(1f, 0.9f, 0.2f));

        public void BuildVisual(PlayerHealth ownerHealth, Color teamColor)
        {
            _defaultTeamColor = teamColor;
            _primaryArmorRends.Clear();
            _secondaryTrimRends.Clear();
            _emissiveTrimRends.Clear();
            _visorRends.Clear();
            _headShellRends.Clear();

            Color darkSuit = new Color(0.11f, 0.13f, 0.17f);
            Color midArmor = new Color(0.22f, 0.25f, 0.31f);
            Color coreOrange = new Color(1f, 0.42f, 0.18f);
            Color visorGold = new Color(1f, 0.90f, 0.20f);

            // ------------------------------------------------------------
            // 1. FAIR HITBOX CORE (Exact consistent collision bounds)
            // ------------------------------------------------------------
            GameObject bodyColliderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bodyColliderGo.name = "Body";
            bodyColliderGo.transform.SetParent(transform, false);
            bodyColliderGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            bodyColliderGo.transform.localScale = new Vector3(0.76f, 1.15f, 0.48f);
            Renderer hiddenBodyMesh = bodyColliderGo.GetComponent<Renderer>();
            if (hiddenBodyMesh != null) hiddenBodyMesh.enabled = false;
            Hitbox bodyHb = bodyColliderGo.AddComponent<Hitbox>();
            bodyHb.owner = ownerHealth;
            bodyHb.isHead = false;

            GameObject headColliderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            headColliderGo.name = "Head";
            headColliderGo.transform.SetParent(transform, false);
            headColliderGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            headColliderGo.transform.localScale = new Vector3(0.46f, 0.46f, 0.46f);
            headTransform = headColliderGo.transform;
            Renderer hiddenHeadMesh = headColliderGo.GetComponent<Renderer>();
            if (hiddenHeadMesh != null) hiddenHeadMesh.enabled = false;
            Hitbox headHb = headColliderGo.AddComponent<Hitbox>();
            headHb.owner = ownerHealth;
            headHb.isHead = true;

            // ------------------------------------------------------------
            // 2. ARTICULATED TORSO & ARMOR RIG
            // ------------------------------------------------------------
            GameObject torsoGo = new GameObject("TorsoRig");
            torsoGo.transform.SetParent(transform, false);
            torsoGo.transform.localPosition = Vector3.zero;
            _torsoRig = torsoGo.transform;

            // Undersuit spine & abdomen
            AddPart("AbdomenSuit", _torsoRig, new Vector3(0f, -0.06f, 0f), new Vector3(0.44f, 0.50f, 0.30f), darkSuit, false, null);
            AddPart("WaistBelt", _torsoRig, new Vector3(0f, -0.34f, 0f), new Vector3(0.52f, 0.14f, 0.36f), midArmor, false, _secondaryTrimRends);
            AddPart("BeltBuckleGlow", _torsoRig, new Vector3(0f, -0.34f, 0.19f), new Vector3(0.14f, 0.08f, 0.04f), coreOrange, true, _emissiveTrimRends);
            AddPart("PelvisGuard", _torsoRig, new Vector3(0f, -0.44f, 0.02f), new Vector3(0.46f, 0.14f, 0.34f), darkSuit, false, null);
            AddPart("Pouch_L", _torsoRig, new Vector3(-0.30f, -0.35f, 0.02f), new Vector3(0.10f, 0.16f, 0.20f), midArmor, false, null);
            AddPart("Pouch_R", _torsoRig, new Vector3(0.30f, -0.35f, 0.02f), new Vector3(0.10f, 0.16f, 0.20f), midArmor, false, null);

            // Layered Chest Cuirass + Angled Pectoral Plates
            AddPart("ChestBase", _torsoRig, new Vector3(0f, 0.16f, 0f), new Vector3(0.58f, 0.44f, 0.34f), teamColor, false, _primaryArmorRends, ProceduralTextures.GridWall);
            AddPart("ChestPlate_L", _torsoRig, new Vector3(-0.14f, 0.18f, 0.16f), new Vector3(0.26f, 0.32f, 0.08f), teamColor, false, _primaryArmorRends, Quaternion.Euler(6f, -10f, 0f));
            AddPart("ChestPlate_R", _torsoRig, new Vector3(0.14f, 0.18f, 0.16f), new Vector3(0.26f, 0.32f, 0.08f), teamColor, false, _primaryArmorRends, Quaternion.Euler(6f, 10f, 0f));
            AddPart("CollarGuard", _torsoRig, new Vector3(0f, 0.39f, -0.04f), new Vector3(0.38f, 0.10f, 0.32f), midArmor, false, _secondaryTrimRends);

            // Reactor Chest Core (Bezel + Glowing Lens)
            AddPart("CoreBezel", _torsoRig, new Vector3(0f, 0.18f, 0.18f), new Vector3(0.18f, 0.18f, 0.06f), darkSuit, false, null, Quaternion.Euler(0f, 0f, 45f));
            AddPart("ChestCore", _torsoRig, new Vector3(0f, 0.18f, 0.20f), new Vector3(0.12f, 0.12f, 0.06f), coreOrange, true, _emissiveTrimRends, Quaternion.Euler(0f, 0f, 45f));

            // Back Jetpack Thruster Unit
            AddPart("JetpackCore", _torsoRig, new Vector3(0f, 0.14f, -0.22f), new Vector3(0.38f, 0.42f, 0.16f), midArmor, false, _secondaryTrimRends);
            AddPart("JetpackNozzle_L", _torsoRig, new Vector3(-0.12f, -0.07f, -0.24f), new Vector3(0.11f, 0.12f, 0.11f), darkSuit, false, null);
            AddPart("JetpackNozzle_R", _torsoRig, new Vector3(0.12f, -0.07f, -0.24f), new Vector3(0.11f, 0.12f, 0.11f), darkSuit, false, null);
            AddPart("JetpackGlow_L", _torsoRig, new Vector3(-0.12f, -0.13f, -0.24f), new Vector3(0.07f, 0.04f, 0.07f), coreOrange, true, _emissiveTrimRends);
            AddPart("JetpackGlow_R", _torsoRig, new Vector3(0.12f, -0.13f, -0.24f), new Vector3(0.07f, 0.04f, 0.07f), coreOrange, true, _emissiveTrimRends);

            // ------------------------------------------------------------
            // 3. SCULPTED TACTICAL HELMET VISUALS (under headTransform)
            // ------------------------------------------------------------
            Color helmetWhite = new Color(0.90f, 0.92f, 0.96f);
            AddPart("Neck", _torsoRig, new Vector3(0f, 0.44f, 0f), new Vector3(0.18f, 0.12f, 0.18f), darkSuit, false, null, PrimitiveType.Cylinder);

            AddPart("HelmetCrown", headTransform, new Vector3(0f, 0.05f, 0f), new Vector3(0.86f, 0.84f, 0.92f), helmetWhite, false, _headShellRends);
            AddPart("HelmetCrest", headTransform, new Vector3(0f, 0.44f, -0.04f), new Vector3(0.24f, 0.14f, 0.86f), teamColor, false, _primaryArmorRends);
            AddPart("HelmetBrow", headTransform, new Vector3(0f, 0.26f, 0.42f), new Vector3(0.82f, 0.14f, 0.18f), midArmor, false, _secondaryTrimRends, Quaternion.Euler(-12f, 0f, 0f));
            AddPart("FaceMask", headTransform, new Vector3(0f, -0.24f, 0.34f), new Vector3(0.66f, 0.36f, 0.34f), darkSuit, false, null);
            AddPart("EarPod_L", headTransform, new Vector3(-0.47f, 0f, -0.02f), new Vector3(0.14f, 0.44f, 0.44f), midArmor, false, _secondaryTrimRends);
            AddPart("EarPod_R", headTransform, new Vector3(0.47f, 0f, -0.02f), new Vector3(0.14f, 0.44f, 0.44f), midArmor, false, _secondaryTrimRends);
            AddPart("CommsAntenna", headTransform, new Vector3(-0.50f, 0.36f, -0.10f), new Vector3(0.05f, 0.48f, 0.05f), visorGold, true, _visorRends);

            // Wrap-around Tactical Visor (front shield + angled side wings)
            AddPart("VisorFront", headTransform, new Vector3(0f, 0.06f, 0.44f), new Vector3(0.76f, 0.25f, 0.16f), visorGold, true, _visorRends);
            AddPart("VisorSide_L", headTransform, new Vector3(-0.37f, 0.06f, 0.25f), new Vector3(0.16f, 0.22f, 0.42f), visorGold, true, _visorRends);
            AddPart("VisorSide_R", headTransform, new Vector3(0.37f, 0.06f, 0.25f), new Vector3(0.16f, 0.22f, 0.42f), visorGold, true, _visorRends);

            // ------------------------------------------------------------
            // 4. ARTICULATED TWO-SEGMENT ARMS & HANDS
            // ------------------------------------------------------------
            _shoulderL = new GameObject("ArmPivot_L").transform;
            _shoulderL.SetParent(_torsoRig, false);
            _shoulderL.localPosition = new Vector3(-0.39f, 0.30f, 0f);
            AddPart("Pauldron_L", _shoulderL, new Vector3(-0.04f, 0.02f, 0f), new Vector3(0.24f, 0.22f, 0.28f), teamColor, false, _primaryArmorRends, Quaternion.Euler(0f, 0f, 12f));
            AddPart("UpperArm_L", _shoulderL, new Vector3(-0.04f, -0.16f, 0f), new Vector3(0.16f, 0.28f, 0.18f), darkSuit, false, null);

            _forearmL = new GameObject("ForearmPivot_L").transform;
            _forearmL.SetParent(_shoulderL, false);
            _forearmL.localPosition = new Vector3(-0.04f, -0.30f, 0f);
            _forearmL.localRotation = Quaternion.Euler(-38f, 10f, 0f);
            AddPart("Elbow_L", _forearmL, new Vector3(0f, 0f, -0.02f), new Vector3(0.17f, 0.14f, 0.17f), midArmor, false, _secondaryTrimRends);
            AddPart("Gauntlet_L", _forearmL, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.26f, 0.20f), teamColor, false, _primaryArmorRends);
            AddPart("Glove_L", _forearmL, new Vector3(0f, -0.29f, 0f), new Vector3(0.14f, 0.12f, 0.16f), darkSuit, false, null);

            _shoulderR = new GameObject("ArmPivot_R").transform;
            _shoulderR.SetParent(_torsoRig, false);
            _shoulderR.localPosition = new Vector3(0.39f, 0.30f, 0f);
            AddPart("Pauldron_R", _shoulderR, new Vector3(0.04f, 0.02f, 0f), new Vector3(0.24f, 0.22f, 0.28f), teamColor, false, _primaryArmorRends, Quaternion.Euler(0f, 0f, -12f));
            AddPart("UpperArm_R", _shoulderR, new Vector3(0.04f, -0.16f, 0f), new Vector3(0.16f, 0.28f, 0.18f), darkSuit, false, null);

            _forearmR = new GameObject("ForearmPivot_R").transform;
            _forearmR.SetParent(_shoulderR, false);
            _forearmR.localPosition = new Vector3(0.04f, -0.30f, 0f);
            _forearmR.localRotation = Quaternion.Euler(-68f, -4f, 0f);
            AddPart("Elbow_R", _forearmR, new Vector3(0f, 0f, -0.02f), new Vector3(0.17f, 0.14f, 0.17f), midArmor, false, _secondaryTrimRends);
            AddPart("Gauntlet_R", _forearmR, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.26f, 0.20f), teamColor, false, _primaryArmorRends);
            AddPart("Glove_R", _forearmR, new Vector3(0f, -0.29f, 0f), new Vector3(0.14f, 0.12f, 0.16f), darkSuit, false, null);

            // Held weapon mount follows the articulated right hand!
            GameObject mount = new GameObject("HeldWeaponMount");
            mount.transform.SetParent(_forearmR, false);
            mount.transform.localPosition = new Vector3(0f, -0.30f, 0.08f);
            mount.transform.localRotation = Quaternion.Euler(68f, 4f, 0f);
            weaponMount = mount.transform;

            // ------------------------------------------------------------
            // 5. ARTICULATED TWO-SEGMENT LEGS & COMBAT BOOTS
            // ------------------------------------------------------------
            _hipL = new GameObject("HipPivot_L").transform;
            _hipL.SetParent(transform, false);
            _hipL.localPosition = new Vector3(-0.17f, -0.44f, 0f);
            AddPart("Thigh_L", _hipL, new Vector3(0f, -0.16f, 0f), new Vector3(0.22f, 0.34f, 0.24f), darkSuit, false, null);
            AddPart("ThighArmor_L", _hipL, new Vector3(-0.03f, -0.15f, 0.05f), new Vector3(0.20f, 0.24f, 0.20f), midArmor, false, _secondaryTrimRends);

            _shinL = new GameObject("KneePivot_L").transform;
            _shinL.SetParent(_hipL, false);
            _shinL.localPosition = new Vector3(0f, -0.33f, 0f);
            AddPart("KneePad_L", _shinL, new Vector3(0f, 0.01f, 0.11f), new Vector3(0.18f, 0.14f, 0.10f), teamColor, false, _primaryArmorRends);
            AddPart("Shin_L", _shinL, new Vector3(0f, -0.16f, 0f), new Vector3(0.19f, 0.30f, 0.21f), midArmor, false, _secondaryTrimRends);
            AddPart("Boot_L", _shinL, new Vector3(0f, -0.33f, 0.06f), new Vector3(0.22f, 0.13f, 0.34f), darkSuit, false, null);
            AddPart("BootAccent_L", _shinL, new Vector3(0f, -0.38f, 0.06f), new Vector3(0.23f, 0.04f, 0.35f), coreOrange, true, _emissiveTrimRends);

            _hipR = new GameObject("HipPivot_R").transform;
            _hipR.SetParent(transform, false);
            _hipR.localPosition = new Vector3(0.17f, -0.44f, 0f);
            AddPart("Thigh_R", _hipR, new Vector3(0f, -0.16f, 0f), new Vector3(0.22f, 0.34f, 0.24f), darkSuit, false, null);
            AddPart("ThighArmor_R", _hipR, new Vector3(0.03f, -0.15f, 0.05f), new Vector3(0.20f, 0.24f, 0.20f), midArmor, false, _secondaryTrimRends);

            _shinR = new GameObject("KneePivot_R").transform;
            _shinR.SetParent(_hipR, false);
            _shinR.localPosition = new Vector3(0f, -0.33f, 0f);
            AddPart("KneePad_R", _shinR, new Vector3(0f, 0.01f, 0.11f), new Vector3(0.18f, 0.14f, 0.10f), teamColor, false, _primaryArmorRends);
            AddPart("Shin_R", _shinR, new Vector3(0f, -0.16f, 0f), new Vector3(0.19f, 0.30f, 0.21f), midArmor, false, _secondaryTrimRends);
            AddPart("Boot_R", _shinR, new Vector3(0f, -0.33f, 0.06f), new Vector3(0.22f, 0.13f, 0.34f), darkSuit, false, null);
            AddPart("BootAccent_R", _shinR, new Vector3(0f, -0.38f, 0.06f), new Vector3(0.23f, 0.04f, 0.35f), coreOrange, true, _emissiveTrimRends);

            // Back melee mount sits crisply angled across Jetpack spine
            GameObject backMount = new GameObject("BackMeleeMount");
            backMount.transform.SetParent(_torsoRig, false);
            backMount.transform.localPosition = new Vector3(-0.08f, 0.14f, -0.36f);
            backMount.transform.localRotation = Quaternion.Euler(15f, 180f, 38f);
            backMeleeMount = backMount.transform;

            // Speed trail above 13.5 u/s
            _speedTrail = gameObject.AddComponent<TrailRenderer>();
            _speedTrail.time = 0.25f;
            _speedTrail.startWidth = 0.24f;
            _speedTrail.endWidth = 0.02f;
            _speedTrail.material = ProceduralTextures.CreateUnlitMaterial(new Color(teamColor.r, teamColor.g, teamColor.b, 0.72f));
            _speedTrail.emitting = false;

            _prevWorldPos = transform.position;
            SetWeaponColor(WeaponSlot.Pistol);
            SetBackMelee(MeleeType.Knife);
        }

        private void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            Vector3 delta = transform.position - _prevWorldPos;
            _prevWorldPos = transform.position;
            float speed = new Vector3(delta.x, 0f, delta.z).magnitude / dt;

            bool rainbow = (_grantedEffects & PlayerEffectFlags.RainbowTrail) != 0;
            bool neon = (_grantedEffects & PlayerEffectFlags.NeonOrbit) != 0;
            bool shadow = (_grantedEffects & PlayerEffectFlags.ShadowFlame) != 0;
            bool phantom = (_grantedEffects & PlayerEffectFlags.PhantomGlow) != 0;

            if (_speedTrail != null)
            {
                _speedTrail.emitting = speed > 13.5f || _ownerFlairActive || _queenFlairActive || _quadActive ||
                                       rainbow || neon || shadow || phantom;
                if (rainbow && _speedTrail.material != null)
                {
                    Color rb = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.65f, 1f), 0.92f, 1f);
                    rb.a = 0.90f;
                    _speedTrail.material.color = rb;
                }
            }

            if (_ownerHalo != null && _ownerFlairActive)
                _ownerHalo.transform.Rotate(new Vector3(0f, 110f, 0f) * dt, Space.Self);

            if (_queenHalo != null && _queenFlairActive)
            {
                _queenHalo.transform.Rotate(new Vector3(0f, -95f, 0f) * dt, Space.Self);
                _queenHalo.transform.localPosition = new Vector3(0f, 0.74f + Mathf.Sin(Time.time * 2.8f) * 0.045f, 0f);
            }

            if (_neonOrbitRig != null && neon)
                _neonOrbitRig.transform.Rotate(new Vector3(0f, 165f, 0f) * dt, Space.Self);

            if (_shadowFlameRig != null && shadow)
                _shadowFlameRig.transform.Rotate(new Vector3(0f, -135f, 0f) * dt, Space.Self);

            if (_phantomSpireRig != null && phantom)
            {
                _phantomSpireRig.transform.Rotate(new Vector3(0f, 90f, 0f) * dt, Space.Self);
                _phantomSpireRig.transform.localPosition = new Vector3(0f, 0.62f + Mathf.Sin(Time.time * 3.4f) * 0.06f, 0f);
            }

            if ((_grantedEffects & PlayerEffectFlags.SparkleBurst) != 0)
            {
                _sparkleTimer -= dt;
                if (_sparkleTimer <= 0f)
                {
                    _sparkleTimer = 1.25f;
                    Color burstCol = _queenFlairActive
                        ? new Color(1f, 0.45f, 0.78f)
                        : (_ownerFlairActive ? new Color(1f, 0.85f, 0.24f) : Color.HSVToRGB(Random.value, 0.85f, 1f));
                    DeathBurstFX.Spawn(transform.position + Vector3.up * 0.95f, burstCol);
                }
            }

            if (_quadAura != null && _quadActive)
                _quadAura.transform.Rotate(new Vector3(0f, -155f, 0f) * dt, Space.Self);

            if (TauntTimer > 0f)
            {
                TauntTimer -= dt;
                if (TauntTimer <= 0f) ActiveTauntText = "";
            }

            if (speed > 1.2f)
            {
                _animPhase += dt * Mathf.Clamp(speed * 1.15f, 5f, 19f);
                float hipL = Mathf.Sin(_animPhase) * 34f;
                float hipR = -hipL;
                float kneeL = Mathf.Max(0f, -Mathf.Sin(_animPhase)) * 42f + 6f;
                float kneeR = Mathf.Max(0f, Mathf.Sin(_animPhase)) * 42f + 6f;

                if (_hipL != null) _hipL.localRotation = Quaternion.Euler(hipL, 0f, 0f);
                if (_hipR != null) _hipR.localRotation = Quaternion.Euler(hipR, 0f, 0f);
                if (_shinL != null) _shinL.localRotation = Quaternion.Euler(kneeL, 0f, 0f);
                if (_shinR != null) _shinR.localRotation = Quaternion.Euler(kneeR, 0f, 0f);

                if (_shoulderL != null) _shoulderL.localRotation = Quaternion.Euler(-hipL * 0.65f, 0f, 0f);
                if (_shoulderR != null) _shoulderR.localRotation = Quaternion.Euler(hipL * 0.25f, 0f, 0f);

                if (_torsoRig != null)
                {
                    float lean = Mathf.Clamp(speed * 0.65f, 2f, 11f);
                    float bob = Mathf.Abs(Mathf.Sin(_animPhase)) * 0.045f;
                    _torsoRig.localPosition = new Vector3(0f, bob, 0f);
                    _torsoRig.localRotation = Quaternion.Euler(lean, Mathf.Sin(_animPhase) * 4f, 0f);
                }
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 2.4f);
                if (_hipL != null) _hipL.localRotation = Quaternion.Slerp(_hipL.localRotation, Quaternion.identity, 14f * dt);
                if (_hipR != null) _hipR.localRotation = Quaternion.Slerp(_hipR.localRotation, Quaternion.identity, 14f * dt);
                if (_shinL != null) _shinL.localRotation = Quaternion.Slerp(_shinL.localRotation, Quaternion.identity, 14f * dt);
                if (_shinR != null) _shinR.localRotation = Quaternion.Slerp(_shinR.localRotation, Quaternion.identity, 14f * dt);
                if (_shoulderL != null) _shoulderL.localRotation = Quaternion.Euler(breath * 2.0f, 0f, 0f);
                if (_shoulderR != null) _shoulderR.localRotation = Quaternion.Euler(-breath * 1.5f, 0f, 0f);
                if (_torsoRig != null)
                {
                    _torsoRig.localPosition = new Vector3(0f, breath * 0.014f, 0f);
                    _torsoRig.localRotation = Quaternion.Slerp(_torsoRig.localRotation, Quaternion.identity, 12f * dt);
                }
            }
        }

        public void SetWeaponColor(WeaponSlot slot)
        {
            if (weaponMount == null || _lastWeapon == slot) return;
            _lastWeapon = slot;
            if (_heldWeaponMesh != null) Destroy(_heldWeaponMesh);
            _heldWeaponMesh = WeaponViewmodel.BuildWeaponMesh(slot, 1.35f);
            _heldWeaponMesh.transform.SetParent(weaponMount, false);
        }

        public void SetHeldMelee(MeleeType melee, bool bambooStyle = false)
        {
            if (weaponMount == null) return;
            _lastWeapon = (WeaponSlot)255;
            if (_heldWeaponMesh != null) Destroy(_heldWeaponMesh);
            _heldWeaponMesh = WeaponViewmodel.BuildMeleeMesh(melee, 1.35f, bambooStyle);
            _heldWeaponMesh.transform.SetParent(weaponMount, false);
            _heldWeaponMesh.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
        }

        public void SetBackMelee(MeleeType melee, bool bambooStyle = false)
        {
            if (backMeleeMount == null || (_lastMelee == melee && _lastBackBamboo == bambooStyle)) return;
            _lastMelee = melee;
            _lastBackBamboo = bambooStyle;
            if (_backMeleeMesh != null) Destroy(_backMeleeMesh);
            _backMeleeMesh = WeaponViewmodel.BuildMeleeMesh(melee, 1.25f, bambooStyle);
            _backMeleeMesh.transform.SetParent(backMeleeMount, false);
        }

        public void SetPandaSkin(bool active)
        {
            _pandaActive = active;
            if (headTransform == null) return;

            if (active && _pandaCosmetics == null)
            {
                _pandaCosmetics = new GameObject("PandaCosmetics");
                _pandaCosmetics.transform.SetParent(headTransform, false);
                Color black = new Color(0.06f, 0.06f, 0.08f);
                AddPandaPart("Ear_L", new Vector3(-0.38f, 0.48f, 0f), new Vector3(0.28f, 0.28f, 0.22f), black);
                AddPandaPart("Ear_R", new Vector3(0.38f, 0.48f, 0f), new Vector3(0.28f, 0.28f, 0.22f), black);
                AddPandaPart("EyePatch_L", new Vector3(-0.22f, 0.06f, 0.48f), new Vector3(0.30f, 0.28f, 0.08f), black);
                AddPandaPart("EyePatch_R", new Vector3(0.22f, 0.06f, 0.48f), new Vector3(0.30f, 0.28f, 0.08f), black);
            }

            if (_pandaCosmetics != null)
                _pandaCosmetics.SetActive(active);

            Color primaryCol = active ? new Color(0.95f, 0.97f, 0.95f) : _defaultTeamColor;
            Color secondaryCol = active ? new Color(0.08f, 0.08f, 0.10f) : new Color(0.22f, 0.25f, 0.31f);
            Color coreCol = active ? new Color(0.22f, 1f, 0.48f) : new Color(1f, 0.42f, 0.18f);
            Color visorCol = active ? new Color(0.22f, 1f, 0.48f) : (_hasCustomVisor ? _customVisorColor : new Color(1f, 0.90f, 0.20f));
            Color helmetCol = active ? Color.white : new Color(0.90f, 0.92f, 0.96f);

            ApplyMaterialBatch(_primaryArmorRends, primaryCol, ProceduralTextures.GridWall, primaryCol * 0.16f);
            ApplyMaterialBatch(_secondaryTrimRends, secondaryCol, ProceduralTextures.SolidWhite, Color.black);
            ApplyMaterialBatch(_emissiveTrimRends, coreCol, ProceduralTextures.SolidWhite, coreCol * 0.85f);
            ApplyMaterialBatch(_visorRends, visorCol, ProceduralTextures.SolidWhite, visorCol * 0.90f);
            ApplyMaterialBatch(_headShellRends, helmetCol, ProceduralTextures.SolidWhite, new Color(0.12f, 0.14f, 0.18f));

            RefreshTrailColor();
        }

        public void SetQuadAura(bool active)
        {
            _quadActive = active;
            if (active && _quadAura == null)
            {
                _quadAura = new GameObject("QuadDamageAura");
                _quadAura.transform.SetParent(transform, false);
                Color purple = new Color(0.76f, 0.25f, 1f);
                AddAuraPart("QA_1", new Vector3(0.68f, 0.05f, 0f), new Vector3(0.10f, 0.65f, 0.10f), purple);
                AddAuraPart("QA_2", new Vector3(-0.68f, 0.05f, 0f), new Vector3(0.10f, 0.65f, 0.10f), purple);
                AddAuraPart("QA_3", new Vector3(0f, 0.05f, 0.68f), new Vector3(0.10f, 0.65f, 0.10f), purple);
                AddAuraPart("QA_4", new Vector3(0f, 0.05f, -0.68f), new Vector3(0.10f, 0.65f, 0.10f), purple);
            }
            if (_quadAura != null)
                _quadAura.SetActive(active);
        }

        public void SetCosmetics(int visorIdx, int trailIdx)
        {
            _hasCustomVisor = visorIdx > 0 && visorIdx < ProgressionRegistry.VisorOptions.Length;
            _customVisorColor = _hasCustomVisor ? ProgressionRegistry.VisorOptions[visorIdx].color : new Color(1f, 0.90f, 0.20f);

            _hasCustomTrail = trailIdx > 0 && trailIdx < ProgressionRegistry.TrailOptions.Length;
            _customTrailColor = _hasCustomTrail ? ProgressionRegistry.TrailOptions[trailIdx].color : new Color(_defaultTeamColor.r, _defaultTeamColor.g, _defaultTeamColor.b, 0.72f);

            if (!_pandaActive)
            {
                ApplyMaterialBatch(_visorRends, _customVisorColor, ProceduralTextures.SolidWhite, _customVisorColor * 0.90f);
                RefreshTrailColor();
            }
        }

        public void ShowTaunt(string text)
        {
            ActiveTauntText = text ?? "";
            TauntTimer = 2.6f;
        }

        public void SetOwnerFlair(bool active)
        {
            _baseOwnerFlair = active;
            RefreshEffectiveAuras();
        }

        public void SetQueenFlair(bool active)
        {
            _baseQueenFlair = active;
            RefreshEffectiveAuras();
        }

        public void SetGrantedEffects(PlayerEffectFlags flags)
        {
            if (_grantedEffects == flags && _ownerFlairActive == (_baseOwnerFlair || (flags & PlayerEffectFlags.GoldenHalo) != 0) &&
                _queenFlairActive == (_baseQueenFlair || (flags & PlayerEffectFlags.SakuraCrown) != 0))
                return;
            _grantedEffects = flags;
            RefreshEffectiveAuras();
        }

        private void RefreshEffectiveAuras()
        {
            _ownerFlairActive = _baseOwnerFlair || (_grantedEffects & PlayerEffectFlags.GoldenHalo) != 0;
            _queenFlairActive = _baseQueenFlair || (_grantedEffects & PlayerEffectFlags.SakuraCrown) != 0;
            bool neon = (_grantedEffects & PlayerEffectFlags.NeonOrbit) != 0;
            bool shadow = (_grantedEffects & PlayerEffectFlags.ShadowFlame) != 0;
            bool phantom = (_grantedEffects & PlayerEffectFlags.PhantomGlow) != 0;

            if (headTransform != null)
            {
                if (_ownerFlairActive && _ownerHalo == null)
                {
                    _ownerHalo = new GameObject("OwnerCreatorHalo");
                    _ownerHalo.transform.SetParent(headTransform, false);
                    _ownerHalo.transform.localPosition = new Vector3(0f, 0.74f, 0f);
                    Color gold = new Color(1f, 0.84f, 0.20f);
                    Color emerald = new Color(0.22f, 1f, 0.48f);
                    AddHaloPart(_ownerHalo.transform, "Halo_BarN", new Vector3(0f, 0f, 0.26f), new Vector3(0.46f, 0.06f, 0.06f), gold);
                    AddHaloPart(_ownerHalo.transform, "Halo_BarS", new Vector3(0f, 0f, -0.26f), new Vector3(0.46f, 0.06f, 0.06f), gold);
                    AddHaloPart(_ownerHalo.transform, "Halo_BarE", new Vector3(0.26f, 0f, 0f), new Vector3(0.06f, 0.06f, 0.46f), emerald);
                    AddHaloPart(_ownerHalo.transform, "Halo_BarW", new Vector3(-0.26f, 0f, 0f), new Vector3(0.06f, 0.06f, 0.46f), emerald);
                    AddHaloPart(_ownerHalo.transform, "Halo_Gem", new Vector3(0f, 0.06f, 0f), new Vector3(0.14f, 0.14f, 0.14f), emerald);
                }
                if (_ownerHalo != null) _ownerHalo.SetActive(_ownerFlairActive);

                if (_queenFlairActive && _queenHalo == null)
                {
                    _queenHalo = new GameObject("QueenVipCrown");
                    _queenHalo.transform.SetParent(headTransform, false);
                    _queenHalo.transform.localPosition = new Vector3(0f, 0.74f, 0f);
                    Color roseGold = new Color(1f, 0.78f, 0.62f);
                    Color sakura = new Color(1f, 0.40f, 0.76f);
                    AddHaloPart(_queenHalo.transform, "Queen_RimN", new Vector3(0f, 0f, 0.25f), new Vector3(0.44f, 0.055f, 0.055f), roseGold);
                    AddHaloPart(_queenHalo.transform, "Queen_RimS", new Vector3(0f, 0f, -0.25f), new Vector3(0.44f, 0.055f, 0.055f), roseGold);
                    AddHaloPart(_queenHalo.transform, "Queen_RimE", new Vector3(0.25f, 0f, 0f), new Vector3(0.055f, 0.055f, 0.44f), roseGold);
                    AddHaloPart(_queenHalo.transform, "Queen_RimW", new Vector3(-0.25f, 0f, 0f), new Vector3(0.055f, 0.055f, 0.44f), roseGold);
                    AddHaloPart(_queenHalo.transform, "Queen_PeakN", new Vector3(0f, 0.09f, 0.25f), new Vector3(0.07f, 0.13f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_PeakS", new Vector3(0f, 0.09f, -0.25f), new Vector3(0.07f, 0.13f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_PeakE", new Vector3(0.25f, 0.09f, 0f), new Vector3(0.07f, 0.13f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_PeakW", new Vector3(-0.25f, 0.09f, 0f), new Vector3(0.07f, 0.13f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_OrbL", new Vector3(-0.38f, 0.05f, 0f), new Vector3(0.07f, 0.07f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_OrbR", new Vector3(0.38f, 0.05f, 0f), new Vector3(0.07f, 0.07f, 0.07f), sakura);
                    AddHaloPart(_queenHalo.transform, "Queen_RoyalGem", new Vector3(0f, 0.11f, 0f), new Vector3(0.13f, 0.13f, 0.13f), sakura);
                }
                if (_queenHalo != null) _queenHalo.SetActive(_queenFlairActive);

                if (phantom && _phantomSpireRig == null)
                {
                    _phantomSpireRig = new GameObject("PhantomGlowSpire");
                    _phantomSpireRig.transform.SetParent(headTransform, false);
                    _phantomSpireRig.transform.localPosition = new Vector3(0f, 0.62f, 0f);
                    Color holoCyan = new Color(0.38f, 0.94f, 1f);
                    Color holoWhite = new Color(0.88f, 0.98f, 1f);
                    AddHaloPart(_phantomSpireRig.transform, "Phantom_Core", new Vector3(0f, 0.42f, 0f), new Vector3(0.08f, 0.72f, 0.08f), holoCyan);
                    AddHaloPart(_phantomSpireRig.transform, "Phantom_CrossA", new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.05f, 0.05f), holoWhite);
                    AddHaloPart(_phantomSpireRig.transform, "Phantom_CrossB", new Vector3(0f, 0.24f, 0f), new Vector3(0.05f, 0.05f, 0.38f), holoWhite);
                }
                if (_phantomSpireRig != null) _phantomSpireRig.SetActive(phantom);
            }

            if (neon && _neonOrbitRig == null)
            {
                _neonOrbitRig = new GameObject("NeonOrbitAura");
                _neonOrbitRig.transform.SetParent(transform, false);
                Color cyan = new Color(0.20f, 0.95f, 1f);
                Color violet = new Color(0.65f, 0.35f, 1f);
                AddHaloPart(_neonOrbitRig.transform, "NO_1", new Vector3(0.62f, 0.12f, 0f), new Vector3(0.08f, 0.52f, 0.08f), cyan);
                AddHaloPart(_neonOrbitRig.transform, "NO_2", new Vector3(-0.62f, 0.12f, 0f), new Vector3(0.08f, 0.52f, 0.08f), cyan);
                AddHaloPart(_neonOrbitRig.transform, "NO_3", new Vector3(0f, 0.12f, 0.62f), new Vector3(0.08f, 0.42f, 0.08f), violet);
                AddHaloPart(_neonOrbitRig.transform, "NO_4", new Vector3(0f, 0.12f, -0.62f), new Vector3(0.08f, 0.42f, 0.08f), violet);
            }
            if (_neonOrbitRig != null) _neonOrbitRig.SetActive(neon);

            if (shadow && _shadowFlameRig == null)
            {
                _shadowFlameRig = new GameObject("ShadowFlameAura");
                _shadowFlameRig.transform.SetParent(transform, false);
                Color crimson = new Color(0.96f, 0.18f, 0.26f);
                Color obsidian = new Color(0.14f, 0.06f, 0.10f);
                AddHaloPart(_shadowFlameRig.transform, "SF_1", new Vector3(0.56f, -0.05f, 0.22f), new Vector3(0.09f, 0.60f, 0.09f), crimson);
                AddHaloPart(_shadowFlameRig.transform, "SF_2", new Vector3(-0.56f, -0.05f, -0.22f), new Vector3(0.09f, 0.60f, 0.09f), crimson);
                AddHaloPart(_shadowFlameRig.transform, "SF_3", new Vector3(-0.22f, 0.15f, 0.56f), new Vector3(0.08f, 0.46f, 0.08f), obsidian);
                AddHaloPart(_shadowFlameRig.transform, "SF_4", new Vector3(0.22f, 0.15f, -0.56f), new Vector3(0.08f, 0.46f, 0.08f), obsidian);
            }
            if (_shadowFlameRig != null) _shadowFlameRig.SetActive(shadow);

            RefreshTrailColor();
        }

        private void RefreshTrailColor()
        {
            if (_speedTrail == null || _speedTrail.material == null) return;
            if ((_grantedEffects & PlayerEffectFlags.RainbowTrail) != 0) return;

            if (_pandaActive)
                _speedTrail.material.color = new Color(0.22f, 1f, 0.48f, 0.85f);
            else if (_ownerFlairActive)
                _speedTrail.material.color = new Color(1f, 0.85f, 0.22f, 0.85f);
            else if (_queenFlairActive)
                _speedTrail.material.color = new Color(1f, 0.45f, 0.78f, 0.88f);
            else if ((_grantedEffects & PlayerEffectFlags.ShadowFlame) != 0)
                _speedTrail.material.color = new Color(0.96f, 0.20f, 0.28f, 0.88f);
            else if ((_grantedEffects & PlayerEffectFlags.NeonOrbit) != 0 || (_grantedEffects & PlayerEffectFlags.PhantomGlow) != 0)
                _speedTrail.material.color = new Color(0.26f, 0.94f, 1f, 0.88f);
            else if (_hasCustomTrail)
                _speedTrail.material.color = _customTrailColor;
            else
                _speedTrail.material.color = new Color(_defaultTeamColor.r, _defaultTeamColor.g, _defaultTeamColor.b, 0.72f);
        }

        private static void ApplyMaterialBatch(List<Renderer> rends, Color albedo, Texture2D tex, Color emission)
        {
            Material mat = ProceduralTextures.CreateRetroMaterial(albedo, tex != null ? tex : ProceduralTextures.SolidWhite, Vector2.one, emission, 0.15f);
            for (int i = 0; i < rends.Count; i++)
            {
                if (rends[i] != null)
                    rends[i].material = mat;
            }
        }

        private GameObject AddPart(
            string partName, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
            bool emissive, List<Renderer> bucket, PrimitiveType prim = PrimitiveType.Cube)
        {
            return AddPart(partName, parent, localPos, localScale, color, emissive, bucket, null, Quaternion.identity, prim);
        }

        private GameObject AddPart(
            string partName, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
            bool emissive, List<Renderer> bucket, Texture2D customTex)
        {
            return AddPart(partName, parent, localPos, localScale, color, emissive, bucket, customTex, Quaternion.identity, PrimitiveType.Cube);
        }

        private GameObject AddPart(
            string partName, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
            bool emissive, List<Renderer> bucket, Quaternion localRot)
        {
            return AddPart(partName, parent, localPos, localScale, color, emissive, bucket, null, localRot, PrimitiveType.Cube);
        }

        private GameObject AddPart(
            string partName, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
            bool emissive, List<Renderer> bucket, Texture2D customTex, Quaternion localRot, PrimitiveType prim)
        {
            GameObject part = GameObject.CreatePrimitive(prim);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;
            Collider c = part.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = part.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    color,
                    customTex != null ? customTex : ProceduralTextures.SolidWhite,
                    customTex != null ? new Vector2(1.5f, 1.5f) : Vector2.one,
                    emissive ? color * 0.85f : (color * 0.08f),
                    emissive ? 0f : 0.18f);
                if (bucket != null)
                    bucket.Add(r);
            }
            return part;
        }

        private void AddAuraPart(string n, Vector3 pos, Vector3 scale, Color col)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = n;
            p.transform.SetParent(_quadAura.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            Collider c = p.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = p.GetComponent<Renderer>();
            if (r != null) r.material = ProceduralTextures.CreateRetroMaterial(col, ProceduralTextures.SolidWhite, Vector2.one, col * 0.9f, 0f);
        }

        private void AddHaloPart(Transform parent, string n, Vector3 pos, Vector3 scale, Color col)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = n;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            Collider c = p.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = p.GetComponent<Renderer>();
            if (r != null) r.material = ProceduralTextures.CreateRetroMaterial(col, ProceduralTextures.SolidWhite, Vector2.one, col * 0.85f, 0f);
        }

        private void AddPandaPart(string n, Vector3 pos, Vector3 scale, Color col)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = n;
            p.transform.SetParent(_pandaCosmetics.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            Destroy(p.GetComponent<Collider>());
            Renderer r = p.GetComponent<Renderer>();
            if (r != null) r.material = ProceduralTextures.CreateRetroMaterial(col, ProceduralTextures.SolidWhite, Vector2.one, Color.black, 0f);
        }
    }
}
