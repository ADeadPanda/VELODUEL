using UnityEngine;

namespace LowFiArena
{
    public enum ViewmodelHand
    {
        Right = 0,
        Center = 1,
        Left = 2
    }

    /// <summary>
    /// Procedural low-poly first-person weapon viewmodels with recoil kick and speed bobbing.
    /// </summary>
    public class WeaponViewmodel : MonoBehaviour
    {
        private readonly GameObject[] _models = new GameObject[8];
        private readonly GameObject[] _meleeModels = new GameObject[4];
        public ViewmodelHand handPlacement = ViewmodelHand.Right;
        public bool useBambooMelee;
        private Vector3 _baseLocalPos = new Vector3(0.32f, -0.27f, 0.56f);
        private Vector3 _adsLocalPos = new Vector3(0.0f, -0.175f, 0.46f);
        private float _recoilOffset;
        private float _swapDrop;
        private float _swingTimer;
        private float _guardAlpha;
        private float _bobPhase;
        private WeaponSlot _currentSlot;
        private MeleeType _currentMelee;
        private bool _showingMelee;
        private bool _hiddenForScope;

        public Transform MuzzleWorldPoint
        {
            get
            {
                if (!_showingMelee)
                {
                    GameObject active = _models[(int)_currentSlot];
                    if (active != null)
                    {
                        Transform muzzle = active.transform.Find("Muzzle");
                        if (muzzle != null) return muzzle;
                    }
                }
                return transform;
            }
        }

        public void BuildViewmodels()
        {
            for (int i = 0; i < _models.Length; i++)
            {
                if (_models[i] != null) Destroy(_models[i]);
            }
            for (int i = 0; i < _meleeModels.Length; i++)
            {
                if (_meleeModels[i] != null) Destroy(_meleeModels[i]);
            }

            _models[0] = BuildPistolModel(transform);
            _models[1] = BuildRailgunModel(transform);
            _models[2] = BuildRocketModel(transform);
            _models[3] = BuildShotgunModel(transform);
            _models[4] = BuildSmgModel(transform);
            _models[5] = BuildLightningModel(transform);
            _models[6] = BuildGrenadeLauncherModel(transform);
            _models[7] = BuildDiscLauncherModel(transform);

            _meleeModels[0] = useBambooMelee ? BuildBambooKnifeModel(transform) : BuildKnifeModel(transform);
            _meleeModels[1] = useBambooMelee ? BuildBambooKatanaModel(transform) : BuildKatanaModel(transform);
            _meleeModels[2] = BuildHammerModel(transform);
            _meleeModels[3] = BuildShieldModel(transform);

            SelectWeapon(WeaponSlot.Pistol, true);
        }

        public void SetBambooMelee(bool enabled)
        {
            if (useBambooMelee == enabled) return;
            useBambooMelee = enabled;
            if (_meleeModels[0] != null) Destroy(_meleeModels[0]);
            if (_meleeModels[1] != null) Destroy(_meleeModels[1]);
            _meleeModels[0] = useBambooMelee ? BuildBambooKnifeModel(transform) : BuildKnifeModel(transform);
            _meleeModels[1] = useBambooMelee ? BuildBambooKatanaModel(transform) : BuildKatanaModel(transform);
            RefreshVisibility();
        }

        public void SelectWeapon(WeaponSlot slot, bool instant = false)
        {
            _showingMelee = false;
            _currentSlot = slot;
            _hiddenForScope = false;
            RefreshVisibility();
            if (!instant)
                _swapDrop = -0.18f;
        }

        public void SelectMelee(MeleeType melee, bool instant = false)
        {
            _showingMelee = true;
            _currentMelee = melee;
            _hiddenForScope = false;
            RefreshVisibility();
            if (!instant)
                _swapDrop = -0.18f;
        }

        private void RefreshVisibility()
        {
            for (int i = 0; i < _models.Length; i++)
            {
                if (_models[i] != null)
                    _models[i].SetActive(!_showingMelee && !_hiddenForScope && i == (int)_currentSlot);
            }
            for (int i = 0; i < _meleeModels.Length; i++)
            {
                if (_meleeModels[i] != null)
                    _meleeModels[i].SetActive(_showingMelee && i == (int)_currentMelee);
            }
        }

        public void TriggerRecoil(float strength)
        {
            _recoilOffset = Mathf.Min(0.24f, _recoilOffset + strength);
        }

        public void TriggerMeleeSwing()
        {
            _swingTimer = 0.24f;
        }

        public void SetGuardPose(bool guarding)
        {
            _guardAlpha = guarding ? 1f : 0f;
        }

        public void UpdateMotion(float horizontalSpeed, bool isGrounded, float adsProgress, bool hideForScope, float dt)
        {
            if (_hiddenForScope != hideForScope)
            {
                _hiddenForScope = hideForScope;
                RefreshVisibility();
            }

            _recoilOffset = Mathf.Lerp(_recoilOffset, 0f, 16f * dt);
            _swapDrop = Mathf.Lerp(_swapDrop, 0f, 18f * dt);
            if (_swingTimer > 0f)
                _swingTimer = Mathf.Max(0f, _swingTimer - dt);

            float bobDamp = 1f - adsProgress * 0.78f;
            float bobAmp = (isGrounded ? Mathf.Clamp01(horizontalSpeed / 12f) * 0.016f : 0.003f) * bobDamp;
            _bobPhase += dt * (isGrounded ? Mathf.Clamp(horizontalSpeed, 2f, 16f) * 1.15f : 3f);

            float bobX = Mathf.Cos(_bobPhase * 0.5f) * bobAmp;
            float bobY = Mathf.Abs(Mathf.Sin(_bobPhase)) * bobAmp * 1.2f;

            float swingProg = _swingTimer > 0f ? Mathf.Sin((1f - _swingTimer / 0.24f) * Mathf.PI) : 0f;
            float handSign = handPlacement == ViewmodelHand.Left ? -1f : (handPlacement == ViewmodelHand.Center ? 0f : 1f);
            Vector3 handBase = new Vector3(_baseLocalPos.x * handSign, _baseLocalPos.y, _baseLocalPos.z);

            Vector3 swingPos = new Vector3(-swingProg * 0.28f * (handSign == 0f ? 1f : handSign), -swingProg * 0.06f, swingProg * 0.22f);
            Vector3 swingRot = new Vector3(swingProg * 42f, -swingProg * 68f, swingProg * 28f);

            Vector3 guardPos = new Vector3(-handBase.x * 0.75f, 0.08f, -0.06f) * _guardAlpha;
            Vector3 guardRot = new Vector3(12f, 22f, -38f) * _guardAlpha;

            Vector3 anchor = Vector3.Lerp(handBase, _adsLocalPos, _showingMelee ? 0f : adsProgress);
            transform.localPosition = anchor + new Vector3(bobX, bobY + _swapDrop, -_recoilOffset) + swingPos + guardPos;
            transform.localRotation = Quaternion.Euler(-_recoilOffset * 45f + swingRot.x + guardRot.x, swingRot.y + guardRot.y, swingRot.z + guardRot.z);
        }

        public static GameObject BuildMeleeMesh(MeleeType type, float scale = 1f, bool bambooStyle = false)
        {
            GameObject go;
            switch (type)
            {
                case MeleeType.Katana: go = bambooStyle ? BuildBambooKatanaModel(null) : BuildKatanaModel(null); break;
                case MeleeType.Hammer: go = BuildHammerModel(null); break;
                case MeleeType.Shield: go = BuildShieldModel(null); break;
                default: go = bambooStyle ? BuildBambooKnifeModel(null) : BuildKnifeModel(null); break;
            }
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        public static GameObject BuildWeaponMesh(WeaponSlot slot, float scale = 1f)
        {
            GameObject go;
            switch (slot)
            {
                case WeaponSlot.Pistol: go = BuildPistolModel(null); break;
                case WeaponSlot.Railgun: go = BuildRailgunModel(null); break;
                case WeaponSlot.RocketLauncher: go = BuildRocketModel(null); break;
                case WeaponSlot.Shotgun: go = BuildShotgunModel(null); break;
                case WeaponSlot.LightningGun: go = BuildLightningModel(null); break;
                case WeaponSlot.GrenadeLauncher: go = BuildGrenadeLauncherModel(null); break;
                case WeaponSlot.DiscLauncher: go = BuildDiscLauncherModel(null); break;
                default: go = BuildSmgModel(null); break;
            }
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        private static GameObject BuildPistolModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Pistol", parent);
            AddPart(root, "Slide", new Vector3(0f, 0.035f, 0.14f), new Vector3(0.058f, 0.056f, 0.31f), new Color(0.70f, 0.75f, 0.84f));
            AddPart(root, "Frame", new Vector3(0f, -0.008f, 0.11f), new Vector3(0.052f, 0.042f, 0.25f), new Color(0.20f, 0.22f, 0.26f));
            AddPart(root, "UnderRail", new Vector3(0f, -0.032f, 0.21f), new Vector3(0.038f, 0.018f, 0.09f), new Color(0.14f, 0.16f, 0.19f));
            AddPart(root, "TriggerGuard", new Vector3(0f, -0.045f, 0.09f), new Vector3(0.022f, 0.036f, 0.06f), new Color(0.16f, 0.18f, 0.22f));
            AddPart(root, "Grip", new Vector3(0f, -0.085f, 0.02f), new Vector3(0.048f, 0.125f, 0.072f), new Color(0.15f, 0.16f, 0.19f));
            AddPart(root, "RearSight", new Vector3(0f, 0.068f, 0.01f), new Vector3(0.042f, 0.018f, 0.022f), new Color(0.20f, 0.22f, 0.26f));
            AddPart(root, "FrontSight", new Vector3(0f, 0.070f, 0.27f), new Vector3(0.016f, 0.018f, 0.02f), new Color(0.25f, 0.95f, 1f), true);
            AddMuzzle(root, new Vector3(0f, 0.03f, 0.31f));
            return root;
        }

        private static GameObject BuildRailgunModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Railgun", parent);
            AddPart(root, "Stock", new Vector3(0f, -0.02f, -0.22f), new Vector3(0.075f, 0.105f, 0.20f), new Color(0.16f, 0.18f, 0.22f));
            AddPart(root, "Body", new Vector3(0f, 0f, 0.06f), new Vector3(0.098f, 0.115f, 0.50f), new Color(0.22f, 0.25f, 0.31f));
            AddPart(root, "Grip", new Vector3(0f, -0.095f, -0.04f), new Vector3(0.046f, 0.10f, 0.065f), new Color(0.14f, 0.15f, 0.18f));
            AddPart(root, "TopRail", new Vector3(0f, 0.072f, 0.10f), new Vector3(0.044f, 0.024f, 0.36f), new Color(0.38f, 0.42f, 0.48f));
            AddPart(root, "Scope", new Vector3(0f, 0.108f, 0.05f), new Vector3(0.044f, 0.048f, 0.19f), new Color(0.14f, 0.16f, 0.20f));
            AddPart(root, "ScopeLens", new Vector3(0f, 0.108f, 0.15f), new Vector3(0.032f, 0.032f, 0.016f), new Color(0.15f, 0.95f, 1f), true);
            AddPart(root, "Coil1", new Vector3(0f, 0.02f, 0.33f), new Vector3(0.125f, 0.072f, 0.065f), new Color(0.12f, 0.92f, 1f), true);
            AddPart(root, "Coil2", new Vector3(0f, 0.02f, 0.44f), new Vector3(0.120f, 0.068f, 0.065f), new Color(0.12f, 0.92f, 1f), true);
            AddPart(root, "Coil3", new Vector3(0f, 0.02f, 0.55f), new Vector3(0.115f, 0.062f, 0.065f), new Color(0.12f, 0.92f, 1f), true);
            AddPart(root, "BarrelUpper", new Vector3(0f, 0.038f, 0.46f), new Vector3(0.036f, 0.028f, 0.48f), new Color(0.56f, 0.62f, 0.70f));
            AddPart(root, "BarrelLower", new Vector3(0f, -0.002f, 0.46f), new Vector3(0.036f, 0.028f, 0.48f), new Color(0.46f, 0.50f, 0.58f));
            AddMuzzle(root, new Vector3(0f, 0.02f, 0.72f));
            return root;
        }

        private static GameObject BuildRocketModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Rocket", parent);
            AddPart(root, "Tube", new Vector3(0.02f, 0.02f, 0.06f), new Vector3(0.165f, 0.165f, 0.68f), new Color(0.28f, 0.32f, 0.29f));
            AddPart(root, "RearExhaust", new Vector3(0.02f, 0.02f, -0.30f), new Vector3(0.20f, 0.20f, 0.08f), new Color(0.16f, 0.17f, 0.18f));
            AddPart(root, "Band", new Vector3(0.02f, 0.02f, 0.24f), new Vector3(0.19f, 0.19f, 0.09f), new Color(1f, 0.45f, 0.1f), true);
            AddPart(root, "Collar", new Vector3(0.02f, 0.02f, 0.41f), new Vector3(0.21f, 0.21f, 0.065f), new Color(0.18f, 0.19f, 0.21f));
            AddPart(root, "FrontGrip", new Vector3(0.02f, -0.10f, 0.18f), new Vector3(0.05f, 0.10f, 0.06f), new Color(0.15f, 0.16f, 0.18f));
            AddPart(root, "SideSight", new Vector3(-0.088f, 0.085f, 0.14f), new Vector3(0.045f, 0.055f, 0.16f), new Color(0.95f, 0.55f, 0.15f), true);
            AddMuzzle(root, new Vector3(0.02f, 0.02f, 0.46f));
            return root;
        }

        private static GameObject BuildShotgunModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Shotgun", parent);
            AddPart(root, "Stock", new Vector3(0f, -0.045f, -0.22f), new Vector3(0.072f, 0.10f, 0.22f), new Color(0.20f, 0.17f, 0.16f));
            AddPart(root, "Receiver", new Vector3(0f, -0.005f, 0.02f), new Vector3(0.098f, 0.105f, 0.34f), new Color(0.24f, 0.24f, 0.28f));
            AddPart(root, "ShellRack", new Vector3(-0.055f, 0.0f, 0.02f), new Vector3(0.022f, 0.055f, 0.14f), new Color(0.95f, 0.22f, 0.30f), true);
            AddPart(root, "BarrelL", new Vector3(-0.024f, 0.032f, 0.30f), new Vector3(0.04f, 0.04f, 0.44f), new Color(0.60f, 0.62f, 0.68f));
            AddPart(root, "BarrelR", new Vector3(0.024f, 0.032f, 0.30f), new Vector3(0.04f, 0.04f, 0.44f), new Color(0.60f, 0.62f, 0.68f));
            AddPart(root, "Pump", new Vector3(0f, -0.022f, 0.28f), new Vector3(0.088f, 0.056f, 0.22f), new Color(0.95f, 0.22f, 0.30f), true);
            AddPart(root, "FrontSight", new Vector3(0f, 0.062f, 0.49f), new Vector3(0.018f, 0.024f, 0.025f), new Color(1f, 0.35f, 0.35f), true);
            AddMuzzle(root, new Vector3(0f, 0.03f, 0.54f));
            return root;
        }

        private static GameObject BuildSmgModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_SMG", parent);
            AddPart(root, "WireStock", new Vector3(0f, 0.01f, -0.18f), new Vector3(0.065f, 0.08f, 0.16f), new Color(0.32f, 0.35f, 0.40f));
            AddPart(root, "Body", new Vector3(0f, 0f, 0.05f), new Vector3(0.082f, 0.115f, 0.35f), new Color(0.20f, 0.22f, 0.27f));
            AddPart(root, "Grip", new Vector3(0f, -0.09f, -0.04f), new Vector3(0.046f, 0.105f, 0.062f), new Color(0.14f, 0.16f, 0.19f));
            AddPart(root, "Mag", new Vector3(0f, -0.115f, 0.11f), new Vector3(0.046f, 0.175f, 0.066f), new Color(1f, 0.85f, 0.18f), true);
            AddPart(root, "HoloSight", new Vector3(0f, 0.085f, 0.05f), new Vector3(0.048f, 0.044f, 0.09f), new Color(0.14f, 0.16f, 0.20f));
            AddPart(root, "HoloDot", new Vector3(0f, 0.088f, 0.06f), new Vector3(0.016f, 0.016f, 0.02f), new Color(1f, 0.85f, 0.2f), true);
            AddPart(root, "Shroud", new Vector3(0f, 0.018f, 0.25f), new Vector3(0.065f, 0.068f, 0.15f), new Color(0.26f, 0.28f, 0.34f));
            AddPart(root, "Barrel", new Vector3(0f, 0.02f, 0.32f), new Vector3(0.040f, 0.040f, 0.22f), new Color(0.52f, 0.56f, 0.62f));
            AddPart(root, "MuzzleBrake", new Vector3(0f, 0.02f, 0.42f), new Vector3(0.054f, 0.054f, 0.06f), new Color(0.32f, 0.35f, 0.40f));
            AddMuzzle(root, new Vector3(0f, 0.02f, 0.46f));
            return root;
        }

        private static GameObject BuildKnifeModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Knife", parent);
            GameObject pivot = CreateModelRoot("Pivot", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(26f, -4f, 4f);

            AddPart(pivot, "Pommel", new Vector3(0f, -0.125f, 0f), new Vector3(0.042f, 0.024f, 0.052f), new Color(0.32f, 0.36f, 0.44f));
            AddPart(pivot, "Handle", new Vector3(0f, -0.06f, 0f), new Vector3(0.036f, 0.115f, 0.045f), new Color(0.16f, 0.17f, 0.21f));
            AddPart(pivot, "Guard", new Vector3(0f, 0.005f, 0.004f), new Vector3(0.068f, 0.022f, 0.082f), new Color(0.35f, 0.38f, 0.45f));
            AddPart(pivot, "Blade", new Vector3(0f, 0.115f, 0.005f), new Vector3(0.016f, 0.21f, 0.052f), new Color(0.78f, 0.84f, 0.94f));
            AddPart(pivot, "Edge", new Vector3(0f, 0.12f, 0.030f), new Vector3(0.010f, 0.20f, 0.014f), new Color(0.95f, 0.98f, 1f), true);
            return root;
        }

        private static GameObject BuildKatanaModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Katana", parent);
            GameObject pivot = CreateModelRoot("Pivot", root.transform);
            // Tilted forward into view so the full blade and tsuba read cleanly without clipping top of frame
            pivot.transform.localPosition = new Vector3(0f, -0.02f, 0.02f);
            pivot.transform.localRotation = Quaternion.Euler(32f, -6f, 8f);

            AddPart(pivot, "Kashira", new Vector3(0f, -0.185f, 0f), new Vector3(0.042f, 0.024f, 0.050f), new Color(0.95f, 0.78f, 0.2f));
            AddPart(pivot, "Handle", new Vector3(0f, -0.09f, 0f), new Vector3(0.036f, 0.175f, 0.044f), new Color(0.14f, 0.14f, 0.18f));
            AddPart(pivot, "Tsuba", new Vector3(0f, 0.005f, 0f), new Vector3(0.095f, 0.020f, 0.095f), new Color(0.95f, 0.78f, 0.2f));
            AddPart(pivot, "Habaki", new Vector3(0f, 0.028f, 0.002f), new Vector3(0.026f, 0.032f, 0.052f), new Color(0.85f, 0.68f, 0.18f));
            AddPart(pivot, "Blade", new Vector3(0f, 0.29f, 0.004f), new Vector3(0.015f, 0.52f, 0.044f), new Color(0.84f, 0.92f, 0.98f));
            AddPart(pivot, "NeonEdge", new Vector3(0f, 0.295f, 0.026f), new Vector3(0.009f, 0.51f, 0.014f), new Color(0.20f, 0.95f, 1f), true);
            AddPart(pivot, "Kissaki", new Vector3(0f, 0.57f, -0.002f), new Vector3(0.013f, 0.055f, 0.030f), new Color(0.20f, 0.95f, 1f), true);
            return root;
        }

        private static GameObject BuildBambooKnifeModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_BambooKnife", parent);
            GameObject pivot = CreateModelRoot("Pivot", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(26f, -4f, 4f);

            Color stalkA = new Color(0.32f, 0.76f, 0.28f);
            Color stalkB = new Color(0.26f, 0.66f, 0.22f);
            Color nodeCol = new Color(0.76f, 0.86f, 0.42f);
            Color leafCol = new Color(0.35f, 0.96f, 0.40f);

            AddPart(pivot, "GripWrap", new Vector3(0f, -0.08f, 0f), new Vector3(0.044f, 0.105f, 0.044f), new Color(0.22f, 0.18f, 0.12f));
            AddPart(pivot, "NodeBase", new Vector3(0f, -0.02f, 0f), new Vector3(0.052f, 0.016f, 0.052f), nodeCol);
            AddPart(pivot, "Culm1", new Vector3(0f, 0.045f, 0f), new Vector3(0.040f, 0.115f, 0.040f), stalkA);
            AddPart(pivot, "NodeMid", new Vector3(0f, 0.105f, 0f), new Vector3(0.050f, 0.016f, 0.050f), nodeCol);
            AddPart(pivot, "Culm2", new Vector3(0f, 0.16f, 0f), new Vector3(0.036f, 0.095f, 0.036f), stalkB);
            AddPart(pivot, "BevelTip", new Vector3(0f, 0.215f, 0.005f), new Vector3(0.028f, 0.038f, 0.020f), nodeCol, true);
            AddPart(pivot, "Leaf", new Vector3(0.036f, 0.12f, 0.01f), new Vector3(0.055f, 0.016f, 0.022f), leafCol, true);
            return root;
        }

        private static GameObject BuildBambooKatanaModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_BambooKatana", parent);
            GameObject pivot = CreateModelRoot("Pivot", root.transform);
            pivot.transform.localPosition = new Vector3(0f, -0.02f, 0.02f);
            pivot.transform.localRotation = Quaternion.Euler(32f, -6f, 8f);

            Color stalkA = new Color(0.34f, 0.80f, 0.30f);
            Color stalkB = new Color(0.26f, 0.68f, 0.24f);
            Color nodeCol = new Color(0.76f, 0.86f, 0.44f);
            Color leafCol = new Color(0.32f, 0.96f, 0.40f);

            AddPart(pivot, "BaseCut", new Vector3(0f, -0.18f, 0f), new Vector3(0.048f, 0.020f, 0.048f), nodeCol);
            AddPart(pivot, "GripWrap", new Vector3(0f, -0.095f, 0f), new Vector3(0.044f, 0.155f, 0.044f), new Color(0.24f, 0.20f, 0.13f));
            AddPart(pivot, "Node_1", new Vector3(0f, -0.01f, 0f), new Vector3(0.058f, 0.020f, 0.058f), nodeCol);
            AddPart(pivot, "Culm_1", new Vector3(0f, 0.075f, 0f), new Vector3(0.044f, 0.155f, 0.044f), stalkA);
            AddPart(pivot, "Node_2", new Vector3(0f, 0.155f, 0f), new Vector3(0.056f, 0.020f, 0.056f), nodeCol);
            AddPart(pivot, "Culm_2", new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.155f, 0.042f), stalkB);
            AddPart(pivot, "Node_3", new Vector3(0f, 0.32f, 0f), new Vector3(0.054f, 0.020f, 0.054f), nodeCol);
            AddPart(pivot, "Culm_3", new Vector3(0f, 0.405f, 0f), new Vector3(0.038f, 0.155f, 0.038f), stalkA);
            AddPart(pivot, "Node_4", new Vector3(0f, 0.485f, 0f), new Vector3(0.050f, 0.018f, 0.050f), nodeCol);
            AddPart(pivot, "Culm_Tip", new Vector3(0f, 0.545f, 0.002f), new Vector3(0.032f, 0.105f, 0.028f), stalkB);
            AddPart(pivot, "CutTop", new Vector3(0f, 0.605f, 0.006f), new Vector3(0.024f, 0.036f, 0.016f), nodeCol, true);

            // Sprouting bamboo leaves near the top nodes
            GameObject leaf1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf1.name = "BambooLeaf_1";
            leaf1.transform.SetParent(pivot.transform, false);
            leaf1.transform.localPosition = new Vector3(-0.055f, 0.36f, 0f);
            leaf1.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
            leaf1.transform.localScale = new Vector3(0.085f, 0.022f, 0.016f);
            Collider lc1 = leaf1.GetComponent<Collider>();
            if (lc1 != null) { if (Application.isPlaying) Destroy(lc1); else DestroyImmediate(lc1); }
            Renderer lr1 = leaf1.GetComponent<Renderer>();
            if (lr1 != null) lr1.material = ProceduralTextures.CreateRetroMaterial(leafCol, ProceduralTextures.SolidWhite, Vector2.one, leafCol * 0.45f, 0f);

            GameObject leaf2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf2.name = "BambooLeaf_2";
            leaf2.transform.SetParent(pivot.transform, false);
            leaf2.transform.localPosition = new Vector3(0.052f, 0.505f, 0.004f);
            leaf2.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            leaf2.transform.localScale = new Vector3(0.075f, 0.020f, 0.016f);
            Collider lc2 = leaf2.GetComponent<Collider>();
            if (lc2 != null) { if (Application.isPlaying) Destroy(lc2); else DestroyImmediate(lc2); }
            Renderer lr2 = leaf2.GetComponent<Renderer>();
            if (lr2 != null) lr2.material = ProceduralTextures.CreateRetroMaterial(leafCol, ProceduralTextures.SolidWhite, Vector2.one, leafCol * 0.45f, 0f);

            return root;
        }

        private static GameObject BuildHammerModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Hammer", parent);
            AddPart(root, "Shaft", new Vector3(0f, 0.04f, 0.08f), new Vector3(0.042f, 0.44f, 0.042f), new Color(0.26f, 0.24f, 0.22f));
            AddPart(root, "Head", new Vector3(0f, 0.26f, 0.14f), new Vector3(0.14f, 0.14f, 0.26f), new Color(0.32f, 0.34f, 0.38f));
            AddPart(root, "FaceF", new Vector3(0f, 0.26f, 0.275f), new Vector3(0.15f, 0.15f, 0.035f), new Color(1f, 0.55f, 0.12f), true);
            AddPart(root, "FaceB", new Vector3(0f, 0.26f, 0.005f), new Vector3(0.15f, 0.15f, 0.035f), new Color(1f, 0.55f, 0.12f), true);
            return root;
        }

        private static GameObject BuildLightningModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Lightning", parent);
            AddPart(root, "Chassis", new Vector3(0f, -0.01f, 0.08f), new Vector3(0.105f, 0.115f, 0.44f), new Color(0.18f, 0.22f, 0.30f));
            AddPart(root, "Grip", new Vector3(0f, -0.095f, -0.04f), new Vector3(0.048f, 0.105f, 0.065f), new Color(0.13f, 0.15f, 0.20f));
            AddPart(root, "CoreCell", new Vector3(0f, 0.01f, 0.18f), new Vector3(0.125f, 0.085f, 0.14f), new Color(0.35f, 0.72f, 1f), true);
            AddPart(root, "ProngL", new Vector3(-0.042f, 0.025f, 0.38f), new Vector3(0.024f, 0.024f, 0.28f), new Color(0.65f, 0.85f, 1f), true);
            AddPart(root, "ProngR", new Vector3(0.042f, 0.025f, 0.38f), new Vector3(0.024f, 0.024f, 0.28f), new Color(0.65f, 0.85f, 1f), true);
            AddPart(root, "ProngTop", new Vector3(0f, 0.065f, 0.36f), new Vector3(0.024f, 0.024f, 0.24f), new Color(0.65f, 0.85f, 1f), true);
            AddMuzzle(root, new Vector3(0f, 0.03f, 0.52f));
            return root;
        }

        private static GameObject BuildShieldModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_Shield", parent);
            AddPart(root, "PlateMain", new Vector3(0f, 0.05f, 0.16f), new Vector3(0.28f, 0.34f, 0.045f), new Color(0.16f, 0.20f, 0.24f));
            AddPart(root, "EdgeL", new Vector3(-0.14f, 0.05f, 0.14f), new Vector3(0.035f, 0.35f, 0.055f), new Color(0.25f, 0.92f, 0.58f), true);
            AddPart(root, "EdgeR", new Vector3(0.14f, 0.05f, 0.14f), new Vector3(0.035f, 0.35f, 0.055f), new Color(0.25f, 0.92f, 0.58f), true);
            AddPart(root, "Viewport", new Vector3(0f, 0.13f, 0.17f), new Vector3(0.18f, 0.075f, 0.055f), new Color(0.45f, 1f, 0.88f), true);
            return root;
        }

        private static GameObject BuildGrenadeLauncherModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_ArrowLauncher", parent);
            AddPart(root, "Stock", new Vector3(0f, -0.03f, -0.22f), new Vector3(0.075f, 0.105f, 0.22f), new Color(0.15f, 0.16f, 0.20f));
            AddPart(root, "Rail", new Vector3(0f, 0.025f, 0.18f), new Vector3(0.08f, 0.07f, 0.54f), new Color(0.22f, 0.25f, 0.28f));
            AddPart(root, "LimbL", new Vector3(-0.18f, 0.03f, 0.36f), new Vector3(0.26f, 0.035f, 0.07f), new Color(0.25f, 1f, 0.45f), true);
            AddPart(root, "LimbR", new Vector3(0.18f, 0.03f, 0.36f), new Vector3(0.26f, 0.035f, 0.07f), new Color(0.25f, 1f, 0.45f), true);
            AddPart(root, "QuiverMag", new Vector3(0f, -0.06f, 0.08f), new Vector3(0.12f, 0.14f, 0.18f), new Color(0.12f, 0.14f, 0.16f));
            AddPart(root, "NockedArrow", new Vector3(0f, 0.075f, 0.28f), new Vector3(0.04f, 0.04f, 0.38f), new Color(0.45f, 1f, 0.65f), true);
            AddPart(root, "Grip", new Vector3(0f, -0.09f, -0.06f), new Vector3(0.048f, 0.105f, 0.065f), new Color(0.14f, 0.15f, 0.18f));
            AddMuzzle(root, new Vector3(0f, 0.055f, 0.50f));
            return root;
        }

        private static GameObject BuildDiscLauncherModel(Transform parent)
        {
            GameObject root = CreateModelRoot("VM_DiscLauncher", parent);
            AddPart(root, "Housing", new Vector3(0f, 0.01f, 0.06f), new Vector3(0.14f, 0.11f, 0.44f), new Color(0.16f, 0.14f, 0.22f));
            AddPart(root, "RailL", new Vector3(-0.08f, 0.025f, 0.24f), new Vector3(0.03f, 0.06f, 0.36f), new Color(1f, 0.25f, 0.85f), true);
            AddPart(root, "RailR", new Vector3(0.08f, 0.025f, 0.24f), new Vector3(0.03f, 0.06f, 0.36f), new Color(1f, 0.25f, 0.85f), true);
            AddPart(root, "LoadedDisc", new Vector3(0f, 0.03f, 0.36f), new Vector3(0.16f, 0.025f, 0.16f), Color.white, true);
            AddPart(root, "Grip", new Vector3(0f, -0.095f, -0.06f), new Vector3(0.048f, 0.105f, 0.065f), new Color(0.14f, 0.13f, 0.18f));
            AddMuzzle(root, new Vector3(0f, 0.03f, 0.48f));
            return root;
        }

        private static GameObject CreateModelRoot(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go;
        }

        private static void AddPart(GameObject parent, string name, Vector3 pos, Vector3 scale, Color color, bool emissive = false)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;

            Collider c = part.GetComponent<Collider>();
            if (c != null)
            {
                c.enabled = false;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }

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

        private static void AddMuzzle(GameObject parent, Vector3 localPos)
        {
            GameObject m = new GameObject("Muzzle");
            m.transform.SetParent(parent.transform, false);
            m.transform.localPosition = localPos;
        }
    }
}
