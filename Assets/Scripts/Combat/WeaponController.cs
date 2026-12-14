using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Handles weapon switching (1-5, Scroll, Q quick-switch), pistol-start unlocks,
    /// frag grenades (G / Middle-Click), ADS/scope, and broadcasting combat events.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        public WeaponSlot currentSlot = WeaponSlot.Pistol;
        public WeaponSlot previousSlot = WeaponSlot.Pistol;
        public WeaponViewmodel viewmodel;
        public Camera playerCamera;
        public PlayerHealth ownerHealth;
        public QuakeMovement movement;

        public float hitmarkerTimer;
        public bool lastHitWasCrit;
        public bool inputLocked;

        [Header("2-Weapon Inventory, Melee, Ammo & Gadgets")]
        public readonly WeaponSlot?[] heldSlots = new WeaponSlot?[2];
        public int activeHandIndex;
        public MeleeType equippedMelee = MeleeType.Knife;
        public bool isHoldingMelee;
        public readonly int[] ammoByWeapon = new int[WeaponDatabase.All.Length];
        public PickupItem nearbySwapPickup;
        public int grenadeCount = 1;
        public int maxGrenades = 3;
        public int impulseGrenadeCount = 1;
        public int maxImpulseGrenades = 2;
        public int vortexGrenadeCount = 1;
        public int maxVortexGrenades = 2;
        public int tripmineCount = 1;
        public int maxTripmines = 2;
        public float quadDamageTimer;
        public float vampireHealRatio;
        public bool headshotOnlyMode;
        public bool oneInChamberMode;
        public bool IsQuadActive => quadDamageTimer > 0f;
        public float EffectiveDamageMultiplier => damageMultiplier * (quadDamageTimer > 0f ? 3f : 1f);
        public float pickupToastTimer;
        public string pickupToastText = "";
        public float lastMeleeSwingTime = -10f;
        public float lastMeleeClashTime = -10f;

        [Header("Perk / Cheat Multipliers")]
        public float damageMultiplier = 1f;
        public float fireRateScale = 1f;
        public float grappleCooldownDuration = 4.2f;
        public float knockbackMultiplier = 1f;
        public bool zeroSelfDamage;
        public bool infiniteAmmoMode;
        public bool zeroCooldownsMode;

        [Header("ADS & Scope")]
        public bool toggleAds;
        public bool isAiming;
        public float adsProgress;
        public float railScopeFov = 34f;
        public float ironAdsFov = 80f;

        private float _cooldownTimer;
        private float _swapTimer;
        private float _grenadeCooldown;
        private float _grappleCooldown;
        private float _grappleActiveTimer;
        private bool _isGrappling;
        private Vector3 _grappleAnchor;
        private LineRenderer _grappleLine;
        private bool _throwingKnifeReady = true;
        private float _throwingKnifeRecharge;
        private float _parryGuardTimer;
        private float _slamCooldown;
        private readonly HashSet<Collider> _ownColliders = new HashSet<Collider>();

        public WeaponStats CurrentStats => WeaponDatabase.Get(currentSlot);
        public MeleeStats CurrentMeleeStats => MeleeDatabase.Get(equippedMelee);
        public int CurrentAmmo => ammoByWeapon[Mathf.Clamp((int)currentSlot, 0, ammoByWeapon.Length - 1)];
        public int CurrentMaxAmmo => WeaponDatabase.Get(currentSlot).maxAmmo;
        public bool IsRailgunScoped => !isHoldingMelee && currentSlot == WeaponSlot.Railgun && adsProgress > 0.65f;
        public float CooldownNormalized => 1f - Mathf.Clamp01(_cooldownTimer / Mathf.Max(0.01f, CurrentStats.cooldown));
        public float GrappleCooldownRemaining => Mathf.Max(0f, _grappleCooldown);
        public bool IsGrappling => _isGrappling;
        public bool HasThrowingKnifeReady => _throwingKnifeReady;

        private void Awake()
        {
            RefreshColliders();
            ResetWeapons(false);
        }

        public void RefreshColliders()
        {
            _ownColliders.Clear();
            foreach (var c in GetComponentsInChildren<Collider>(true))
                _ownColliders.Add(c);
        }

        public void ResetWeapons(bool sandboxMode = false)
        {
            _cooldownTimer = 0f;
            _swapTimer = 0f;
            _grenadeCooldown = 0f;
            _grappleCooldown = 0f;
            _grappleActiveTimer = 0f;
            StopGrapple();
            _throwingKnifeReady = true;
            _throwingKnifeRecharge = 0f;
            _parryGuardTimer = 0f;
            _slamCooldown = 0f;
            hitmarkerTimer = 0f;
            pickupToastTimer = 0f;
            pickupToastText = "";
            nearbySwapPickup = null;
            isAiming = false;
            adsProgress = 0f;
            if (ownerHealth != null) ownerHealth.isGuardBlocking = false;

            for (int i = 0; i < ammoByWeapon.Length && i < WeaponDatabase.All.Length; i++)
                ammoByWeapon[i] = WeaponDatabase.All[i].startingAmmo;

            heldSlots[0] = WeaponSlot.Pistol;
            heldSlots[1] = sandboxMode ? (WeaponSlot?)WeaponSlot.Railgun : null;
            equippedMelee = MeleeType.Knife;
            isHoldingMelee = false;

            grenadeCount = sandboxMode ? maxGrenades : 1;
            impulseGrenadeCount = sandboxMode ? maxImpulseGrenades : 1;
            vortexGrenadeCount = sandboxMode ? maxVortexGrenades : 1;
            tripmineCount = sandboxMode ? maxTripmines : 1;
            quadDamageTimer = 0f;
            previousSlot = WeaponSlot.Pistol;
            EquipHand(0, true);
        }

        public void SetCustomLoadout(WeaponSlot slot0, WeaponSlot? slot1, MeleeType melee, int frags, int impulses, int mines, bool unlimitedAmmoBias = false)
        {
            ResetWeapons(false);
            heldSlots[0] = slot0;
            heldSlots[1] = slot1;
            equippedMelee = melee;
            grenadeCount = Mathf.Clamp(frags, 0, maxGrenades);
            impulseGrenadeCount = Mathf.Clamp(impulses, 0, maxImpulseGrenades);
            tripmineCount = Mathf.Clamp(mines, 0, maxTripmines);
            if (unlimitedAmmoBias)
            {
                for (int i = 0; i < ammoByWeapon.Length && i < WeaponDatabase.All.Length; i++)
                    ammoByWeapon[i] = WeaponDatabase.All[i].maxAmmo * 3;
            }
            EquipHand(0, true);
        }

        public void EquipSpecificWeapon(WeaponSlot slot)
        {
            WeaponStats stats = WeaponDatabase.Get(slot);
            if (IsHoldingWeapon(slot))
            {
                int hand = (heldSlots[0].HasValue && heldSlots[0].Value == slot) ? 0 : 1;
                ammoByWeapon[(int)slot] = stats.maxAmmo;
                EquipHand(hand, true);
                return;
            }
            int targetHand = !heldSlots[1].HasValue ? 1 : activeHandIndex;
            heldSlots[targetHand] = slot;
            ammoByWeapon[(int)slot] = stats.maxAmmo;
            EquipHand(targetHand, true);
        }

        public void RefillAllAmmoAndGadgets()
        {
            for (int i = 0; i < ammoByWeapon.Length && i < WeaponDatabase.All.Length; i++)
                ammoByWeapon[i] = WeaponDatabase.All[i].maxAmmo;
            grenadeCount = maxGrenades;
            impulseGrenadeCount = maxImpulseGrenades;
            vortexGrenadeCount = maxVortexGrenades;
            tripmineCount = maxTripmines;
            _throwingKnifeReady = true;
            _grappleCooldown = 0f;
        }

        public void AdvanceGunGameWeapon(WeaponSlot newSlot)
        {
            heldSlots[0] = newSlot;
            heldSlots[1] = null;
            ammoByWeapon[(int)newSlot] = WeaponDatabase.Get(newSlot).maxAmmo * 2;
            EquipHand(0, true);
            pickupToastText = $"GUN GAME: {WeaponDatabase.Get(newSlot).displayName}";
            pickupToastTimer = 2.0f;
        }

        public void SetSingleChamberAmmo(WeaponSlot slot, int rounds)
        {
            heldSlots[0] = slot;
            heldSlots[1] = null;
            ammoByWeapon[(int)slot] = rounds;
            EquipHand(0, true);
        }

        public void GrantOneInChamberRound()
        {
            if (!oneInChamberMode) return;
            WeaponSlot s = heldSlots[0] ?? currentSlot;
            ammoByWeapon[(int)s] = Mathf.Min(3, ammoByWeapon[(int)s] + 1);
            pickupToastText = "+1 CHAMBER ROUND!";
            pickupToastTimer = 1.4f;
        }

        public bool GrantQuadDamage(float seconds)
        {
            quadDamageTimer = Mathf.Max(quadDamageTimer, seconds);
            pickupToastText = $"QUAD DAMAGE (3X) — {Mathf.RoundToInt(quadDamageTimer)}s!";
            pickupToastTimer = 2.2f;
            ProceduralRetroAudio.PlayQuadPowerup();
            Net1v1Manager.Instance?.SendQuadState(true);
            return true;
        }

        public bool GrantVortexGrenades(int count)
        {
            if (vortexGrenadeCount >= maxVortexGrenades) return false;
            vortexGrenadeCount = Mathf.Min(maxVortexGrenades, vortexGrenadeCount + count);
            pickupToastText = $"+{count} VORTEX GRENADE [B]";
            pickupToastTimer = 1.8f;
            return true;
        }

        public void HealFromVampire(int damageDealt)
        {
            if (vampireHealRatio <= 0.001f || ownerHealth == null || ownerHealth.isDead) return;
            int heal = Mathf.Max(1, Mathf.RoundToInt(damageDealt * vampireHealRatio));
            ownerHealth.ApplyPickup(heal, 0);
        }

        public void RefillThrowingKnife()
        {
            _throwingKnifeReady = true;
            _throwingKnifeRecharge = 0f;
            pickupToastText = "THROWING KNIFE RETRIEVED";
            pickupToastTimer = 1.4f;
        }

        public bool GrantImpulseGrenades(int count)
        {
            if (impulseGrenadeCount >= maxImpulseGrenades) return false;
            impulseGrenadeCount = Mathf.Min(maxImpulseGrenades, impulseGrenadeCount + count);
            pickupToastText = $"+{count} IMPULSE GRENADE [F]";
            pickupToastTimer = 1.8f;
            return true;
        }

        public bool GrantTripmines(int count)
        {
            if (tripmineCount >= maxTripmines) return false;
            tripmineCount = Mathf.Min(maxTripmines, tripmineCount + count);
            pickupToastText = $"+{count} TRIPMINE [T]";
            pickupToastTimer = 1.8f;
            return true;
        }

        public bool GrantMeleePickup(MeleeType type)
        {
            if (equippedMelee == type)
                return false;

            equippedMelee = type;
            pickupToastText = $"EQUIPPED {MeleeDatabase.Get(type).displayName} [3 / V]";
            pickupToastTimer = 2.0f;

            if (isHoldingMelee && viewmodel != null)
                viewmodel.SelectMelee(type);

            return true;
        }

        public bool IsHoldingWeapon(WeaponSlot slot)
        {
            return (heldSlots[0].HasValue && heldSlots[0].Value == slot) ||
                   (heldSlots[1].HasValue && heldSlots[1].Value == slot);
        }

        public bool TryPickupOrPromptWeapon(PickupItem pickup)
        {
            if (pickup == null) return false;
            WeaponSlot slot = pickup.weaponSlot;
            WeaponStats stats = WeaponDatabase.Get(slot);

            // Already holding this gun -> top up ammo if below max
            if (IsHoldingWeapon(slot))
            {
                int idx = (int)slot;
                if (ammoByWeapon[idx] >= stats.maxAmmo)
                    return false;

                int prev = ammoByWeapon[idx];
                ammoByWeapon[idx] = Mathf.Min(stats.maxAmmo, prev + stats.ammoPickup);
                int added = ammoByWeapon[idx] - prev;
                pickupToastText = $"+{added} {stats.displayName} AMMO";
                pickupToastTimer = 2.0f;
                return true;
            }

            // Empty second slot -> equip automatically
            if (!heldSlots[1].HasValue)
            {
                heldSlots[1] = slot;
                ammoByWeapon[(int)slot] = stats.startingAmmo;
                pickupToastText = $"EQUIPPED {stats.displayName} [2]";
                pickupToastTimer = 2.0f;
                EquipHand(1);
                return true;
            }

            // Already holding 2 different guns -> show [E] Swap prompt
            nearbySwapPickup = pickup;
            return false;
        }

        public bool GrantAmmoPack()
        {
            bool anyAdded = false;
            for (int h = 0; h < heldSlots.Length; h++)
            {
                if (!heldSlots[h].HasValue) continue;
                int idx = (int)heldSlots[h].Value;
                WeaponStats stats = WeaponDatabase.All[idx];
                if (ammoByWeapon[idx] < stats.maxAmmo)
                {
                    ammoByWeapon[idx] = Mathf.Min(stats.maxAmmo, ammoByWeapon[idx] + stats.ammoPickup);
                    anyAdded = true;
                }
            }

            if (anyAdded)
            {
                pickupToastText = "AMMO REFILLED";
                pickupToastTimer = 1.8f;
            }
            return anyAdded;
        }

        public bool GrantGrenades(int count)
        {
            if (grenadeCount >= maxGrenades)
                return false;

            grenadeCount = Mathf.Min(maxGrenades, grenadeCount + count);
            pickupToastText = $"+{count} FRAG GRENADE ({grenadeCount}/{maxGrenades})";
            pickupToastTimer = 2.0f;
            return true;
        }

        public void NotifyHit(bool crit) => NotifyHit(crit ? 80 : 25, crit);

        public void NotifyHit(int damage, bool crit)
        {
            hitmarkerTimer = 0.16f;
            lastHitWasCrit = crit;
            ProceduralRetroAudio.PlayHitScaled(damage, crit);
        }

        public void NotifyHit(int damage, bool crit, Vector3 hitWorldPos)
        {
            NotifyHit(damage, crit);
            Color c = crit ? new Color(1f, 0.85f, 0.15f) : Color.white;
            ArenaMatchManager.Instance?.AddDamagePopup(hitWorldPos, crit ? $"-{damage}!" : $"-{damage}", c);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (zeroCooldownsMode)
            {
                _cooldownTimer = 0f;
                _swapTimer = 0f;
                _grenadeCooldown = 0f;
                _grappleCooldown = 0f;
                _slamCooldown = 0f;
                _throwingKnifeReady = true;
            }
            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_swapTimer > 0f) _swapTimer -= dt;
            if (_grenadeCooldown > 0f) _grenadeCooldown -= dt;
            if (_grappleCooldown > 0f) _grappleCooldown -= dt;
            if (_slamCooldown > 0f) _slamCooldown -= dt;
            if (_parryGuardTimer > 0f) _parryGuardTimer -= dt;
            if (quadDamageTimer > 0f)
            {
                bool wasActive = quadDamageTimer > 0f;
                quadDamageTimer = Mathf.Max(0f, quadDamageTimer - dt);
                if (wasActive && quadDamageTimer <= 0f)
                    Net1v1Manager.Instance?.SendQuadState(false);
            }
            if (!_throwingKnifeReady)
            {
                _throwingKnifeRecharge -= dt;
                if (_throwingKnifeRecharge <= 0f) _throwingKnifeReady = true;
            }
            if (hitmarkerTimer > 0f) hitmarkerTimer = Mathf.Max(0f, hitmarkerTimer - dt);
            if (pickupToastTimer > 0f) pickupToastTimer = Mathf.Max(0f, pickupToastTimer - dt);

            bool canAim = !inputLocked && (ownerHealth == null || !ownerHealth.isDead);
            bool guarding = canAim && isHoldingMelee && (equippedMelee == MeleeType.Shield || equippedMelee == MeleeType.Katana) && KeybindsConfig.GetKey(GameBindAction.AimAds);
            if (ownerHealth != null) ownerHealth.isGuardBlocking = guarding && equippedMelee == MeleeType.Shield;
            viewmodel?.SetGuardPose(guarding || _parryGuardTimer > 0f);

            if (!canAim || isHoldingMelee)
            {
                isAiming = false;
                adsProgress = Mathf.Lerp(adsProgress, 0f, 16f * dt);
            }
            else
            {
                if (toggleAds)
                {
                    if (KeybindsConfig.GetKeyDown(GameBindAction.AimAds))
                        isAiming = !isAiming;
                }
                else
                {
                    isAiming = KeybindsConfig.GetKey(GameBindAction.AimAds);
                }

                float adsSpeed = currentSlot == WeaponSlot.Railgun ? 13f : 15f;
                adsProgress = Mathf.Lerp(adsProgress, isAiming ? 1f : 0f, adsSpeed * dt);
            }

            if (movement != null)
            {
                float targetZoomFov = currentSlot == WeaponSlot.Railgun ? railScopeFov : ironAdsFov;
                float targetSensMult = currentSlot == WeaponSlot.Railgun ? 0.42f : 0.78f;
                movement.targetZoomFov = targetZoomFov;
                movement.fovOverrideWeight = adsProgress;
                movement.lookSensitivityMultiplier = Mathf.Lerp(1f, targetSensMult, adsProgress);
            }

            if (viewmodel != null && movement != null)
                viewmodel.UpdateMotion(movement.HorizontalSpeed, movement.isGrounded, adsProgress, IsRailgunScoped, dt);

            if (nearbySwapPickup != null &&
                (!nearbySwapPickup.IsAvailable || Vector3.Distance(transform.position, nearbySwapPickup.transform.position) > 2.5f))
            {
                nearbySwapPickup = null;
            }

            if (!canAim)
            {
                StopGrapple();
                return;
            }

            HandleGrappleHook(dt);
            HandleWeaponSwapInteract();
            HandleSwitching();
            HandleMeleeInput();
            HandleFiring();
            HandleGrenadeThrow();
            HandleTripminePlant();
        }

        private void HandleWeaponSwapInteract()
        {
            if (nearbySwapPickup == null || !nearbySwapPickup.IsAvailable)
                return;

            if (KeybindsConfig.GetKeyDown(GameBindAction.SwapPickup))
            {
                WeaponSlot newSlot = nearbySwapPickup.weaponSlot;
                WeaponStats stats = WeaponDatabase.Get(newSlot);
                heldSlots[activeHandIndex] = newSlot;
                ammoByWeapon[(int)newSlot] = stats.startingAmmo;
                EquipHand(activeHandIndex, true);

                pickupToastText = $"SWAPPED TO {stats.displayName}";
                pickupToastTimer = 2.0f;
                nearbySwapPickup.ConsumeFromSwap(true);
                nearbySwapPickup = null;
            }
        }

        private void HandleSwitching()
        {
            if (KeybindsConfig.GetKeyDown(GameBindAction.Weapon1)) EquipHand(0);
            else if (KeybindsConfig.GetKeyDown(GameBindAction.Weapon2)) EquipHand(1);
            else if (KeybindsConfig.GetKeyDown(GameBindAction.MeleeSlot)) EquipMelee();
            else if (KeybindsConfig.GetKeyDown(GameBindAction.QuickSwitch))
            {
                if (isHoldingMelee) EquipHand(activeHandIndex);
                else EquipHand(1 - activeHandIndex);
            }

            float scroll = Input.GetAxisRaw("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                if (isHoldingMelee) EquipHand(activeHandIndex);
                else EquipHand(1 - activeHandIndex);
            }
        }

        public void EquipHand(int handIndex, bool instant = false)
        {
            if (handIndex < 0 || handIndex >= heldSlots.Length || !heldSlots[handIndex].HasValue)
                return;

            WeaponSlot target = heldSlots[handIndex].Value;
            if (!isHoldingMelee && handIndex == activeHandIndex && target == currentSlot && !instant)
                return;

            isHoldingMelee = false;
            previousSlot = currentSlot;
            activeHandIndex = handIndex;
            currentSlot = target;
            _swapTimer = instant ? 0f : 0.16f;

            if (viewmodel != null)
                viewmodel.SelectWeapon(target, instant);
        }

        public void EquipMelee(bool instant = false)
        {
            if (isHoldingMelee && !instant)
                return;

            isHoldingMelee = true;
            isAiming = false;
            _swapTimer = instant ? 0f : 0.14f;
            if (viewmodel != null)
                viewmodel.SelectMelee(equippedMelee, instant);
        }

        private void HandleMeleeInput()
        {
            if (isHoldingMelee && KeybindsConfig.GetKeyDown(GameBindAction.AimAds))
                HandleMeleeAltFire();

            if (_parryGuardTimer > 0f)
                TryParryProjectiles(playerCamera.transform.position, playerCamera.transform.forward, 3.6f);

            bool swingPressed = KeybindsConfig.GetKeyDown(GameBindAction.QuickMelee) || (isHoldingMelee && KeybindsConfig.GetKeyDown(GameBindAction.Fire));
            if (!swingPressed || _cooldownTimer > 0f || _swapTimer > 0f)
                return;

            PerformMeleeSwing();
        }

        private void HandleMeleeAltFire()
        {
            Vector3 camOrigin = playerCamera.transform.position;
            Vector3 camDir = playerCamera.transform.forward;
            string attacker = ownerHealth != null ? ownerHealth.playerName : "YOU";

            if (equippedMelee == MeleeType.Knife)
            {
                if (!_throwingKnifeReady) return;
                _throwingKnifeReady = false;
                _throwingKnifeRecharge = 4.0f;
                Vector3 spawnPos = camOrigin + camDir * 0.65f;
                ThrowingKnifeProjectile.Spawn(spawnPos, camDir, attacker, transform, true);
                viewmodel?.TriggerMeleeSwing();
                ProceduralRetroAudio.PlayMeleeSwing();
            }
            else if (equippedMelee == MeleeType.Katana || equippedMelee == MeleeType.Shield)
            {
                _parryGuardTimer = 0.42f;
                ProceduralRetroAudio.PlayMeleeParry();
            }
            else if (equippedMelee == MeleeType.Hammer && _slamCooldown <= 0f)
            {
                _slamCooldown = 1.25f;
                viewmodel?.TriggerMeleeSwing();
                ProceduralRetroAudio.PlayExplosion();
                if (movement != null) movement.AddImpulse(Vector3.up * 8.5f, true);

                // Gravity shockwave bounces enemies & projectiles in 5m
                foreach (var ph in FindObjectsOfType<PlayerHealth>())
                {
                    if (ph == null || ph.isDead || ph == ownerHealth) continue;
                    Vector3 d = ph.transform.position - transform.position;
                    if (d.magnitude <= 5.2f)
                    {
                        Vector3 slamPush = ((d.sqrMagnitude > 0.01f ? d.normalized : camDir) + Vector3.up * 0.85f).normalized * 21f;
                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(42, false, slamPush, WeaponSlot.Pistol, "GRAVITY SLAM");
                        else
                            ph.TakeDamage(42, attacker, false, slamPush, "GRAVITY SLAM");
                        NotifyHit(42, false);
                    }
                }
                foreach (var g in FindObjectsOfType<GrenadeProjectile>())
                {
                    if ((g.transform.position - transform.position).magnitude <= 5.5f)
                        g.velocity += Vector3.up * 16f + (g.transform.position - transform.position).normalized * 12f;
                }
            }
        }

        private void PerformMeleeSwing()
        {
            MeleeStats ms = CurrentMeleeStats;
            _cooldownTimer = ms.cooldown * fireRateScale;
            lastMeleeSwingTime = Time.time;

            viewmodel?.TriggerMeleeSwing();
            ProceduralRetroAudio.PlayMeleeSwing();

            Vector3 camOrigin = playerCamera.transform.position;
            Vector3 camDir = playerCamera.transform.forward;

            if (movement != null)
                movement.AddImpulse(camDir * ms.lungeForce, camDir.y > 0.2f);

            Color arcCol = (viewmodel != null && viewmodel.useBambooMelee &&
                            (equippedMelee == MeleeType.Knife || equippedMelee == MeleeType.Katana))
                ? new Color(0.32f, 0.96f, 0.40f)
                : ms.accentColor;

            SlashArcFX.Spawn(
                camOrigin + camDir * 0.45f,
                camDir,
                playerCamera.transform.right,
                playerCamera.transform.up,
                arcCol,
                ms.reach * 0.52f);
            KillcamRecorder.Instance?.RecordShot(camOrigin + camDir * 0.45f, camOrigin + camDir * (0.45f + ms.reach), arcCol, 0.16f, 0.16f);

            Net1v1Manager.Instance?.SendMeleeSwing(equippedMelee, camOrigin + camDir * 0.45f, camDir);

            // STRAFTAT/Ultrakill-style projectile parry on rockets, grenades, arrows, discs, vortex & throwing knives
            if (TryParryProjectiles(camOrigin, camDir, 3.6f))
            {
                ArenaMatchManager.Instance?.RecordParry();
                GrantOneInChamberRound();
                pickupToastText = "PARRY DEFLECT!";
                pickupToastTimer = 1.2f;
            }

            // Swept sphere melee hit detection
            RaycastHit[] hits = Physics.SphereCastAll(camOrigin, 0.55f, camDir, ms.reach, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit closest = default;
            bool hitTarget = false;
            float minDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                if (_ownColliders.Contains(hits[i].collider))
                    continue;
                if (hits[i].distance < minDist)
                {
                    minDist = hits[i].distance;
                    closest = hits[i];
                    hitTarget = true;
                }
            }

            if (hitTarget)
            {
                PlayerHealth targetHealth = closest.collider.GetComponentInParent<PlayerHealth>();
                if (targetHealth != null && !targetHealth.isDead && targetHealth != ownerHealth)
                {
                    // Check Parry Clash (simultaneous melee swings)
                    ArenaBotAI bot = targetHealth.GetComponent<ArenaBotAI>();
                    float oppSwing = bot != null ? bot.lastMeleeSwingTime : (Net1v1Manager.Instance != null ? Net1v1Manager.Instance.LastRemoteMeleeSwingTime : -10f);
                    bool clash = (Time.time - oppSwing) <= 0.32f;

                    string attacker = ownerHealth != null ? ownerHealth.playerName : "YOU";
                    if (clash)
                    {
                        lastMeleeClashTime = Time.time;
                        ProceduralRetroAudio.PlayClashClang();
                        if (movement != null) movement.AddImpulse(-camDir * 12f + Vector3.up * 4f, true);
                        Vector3 enemyBounce = camDir * 13f + Vector3.up * 4.5f;
                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(15, true, enemyBounce, WeaponSlot.Pistol, ms.displayName, "CLASH");
                        else
                            targetHealth.TakeDamage(15, attacker, false, enemyBounce, ms.displayName, "CLASH");
                        pickupToastText = "MELEE CLASH!";
                        pickupToastTimer = 1.2f;
                        NotifyHit(15, true);
                    }
                    else
                    {
                        int meleeDmg = Mathf.RoundToInt(ms.damage * EffectiveDamageMultiplier);
                        Vector3 knock = (camDir * ms.knockbackForce + Vector3.up * 4.5f) * knockbackMultiplier;
                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                            Net1v1Manager.Instance.SendDamageToOpponent(meleeDmg, true, knock, WeaponSlot.Pistol, ms.displayName);
                        else
                            targetHealth.TakeDamage(meleeDmg, attacker, false, knock, ms.displayName);

                        GrantOneInChamberRound();
                        HealFromVampire(meleeDmg);
                        ProceduralRetroAudio.PlayMeleeHit();
                        NotifyHit(meleeDmg, true, closest.point);
                    }
                }
            }
        }

        private bool TryParryProjectiles(Vector3 camOrigin, Vector3 camDir, float range)
        {
            bool parriedAny = false;
            foreach (var rocket in FindObjectsOfType<RocketProjectile>())
            {
                Vector3 toProj = rocket.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    if (rocket.ownerRoot == transform && rocket.velocity.magnitude > 46f) continue;
                    rocket.velocity = camDir * Mathf.Max(50f, rocket.velocity.magnitude * 1.3f);
                    rocket.transform.rotation = Quaternion.LookRotation(camDir);
                    rocket.ownerRoot = transform;
                    rocket.ownerName = ownerHealth != null ? ownerHealth.playerName : "YOU";
                    rocket.dealDamage = true;
                    parriedAny = true;
                }
            }
            foreach (var gren in FindObjectsOfType<GrenadeProjectile>())
            {
                Vector3 toProj = gren.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    gren.velocity = camDir * 32f + Vector3.up * 4f;
                    gren.ownerRoot = transform;
                    gren.ownerName = ownerHealth != null ? ownerHealth.playerName : "YOU";
                    gren.dealDamage = true;
                    parriedAny = true;
                }
            }
            foreach (var arrow in FindObjectsOfType<SeekingArrowProjectile>())
            {
                Vector3 toProj = arrow.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    arrow.OnParried(camDir, transform, ownerHealth != null ? ownerHealth.playerName : "YOU");
                    parriedAny = true;
                }
            }
            foreach (var disc in FindObjectsOfType<RicochetDiscProjectile>())
            {
                Vector3 toProj = disc.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    disc.OnParried(camDir, transform, ownerHealth != null ? ownerHealth.playerName : "YOU");
                    parriedAny = true;
                }
            }
            foreach (var vortex in FindObjectsOfType<VortexGrenadeProjectile>())
            {
                Vector3 toProj = vortex.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    vortex.OnParried(camDir, transform, ownerHealth != null ? ownerHealth.playerName : "YOU");
                    parriedAny = true;
                }
            }
            foreach (var knife in FindObjectsOfType<ThrowingKnifeProjectile>())
            {
                Vector3 toProj = knife.transform.position - camOrigin;
                if (toProj.magnitude <= range && Vector3.Dot(toProj.normalized, camDir) > 0.25f)
                {
                    knife.ownerRoot = transform;
                    knife.ownerName = ownerHealth != null ? ownerHealth.playerName : "YOU";
                    knife.velocity = camDir * 48f;
                    parriedAny = true;
                }
            }

            if (parriedAny)
                ProceduralRetroAudio.PlayMeleeParry();
            return parriedAny;
        }

        private void HandleGrenadeThrow()
        {
            bool throwFrag = KeybindsConfig.GetKeyDown(GameBindAction.FragGrenade) || Input.GetMouseButtonDown(2);
            bool throwImpulse = KeybindsConfig.GetKeyDown(GameBindAction.ImpulseGrenade);
            bool throwVortex = KeybindsConfig.GetKeyDown(GameBindAction.VortexGrenade);
            if (_grenadeCooldown > 0f) return;

            if (throwFrag && (grenadeCount > 0 || infiniteAmmoMode))
            {
                if (!infiniteAmmoMode) grenadeCount--;
                _grenadeCooldown = 0.55f;
                SpawnGrenade(false);
            }
            else if (throwImpulse && (impulseGrenadeCount > 0 || infiniteAmmoMode))
            {
                if (!infiniteAmmoMode) impulseGrenadeCount--;
                _grenadeCooldown = 0.55f;
                SpawnGrenade(true);
            }
            else if (throwVortex && (vortexGrenadeCount > 0 || infiniteAmmoMode))
            {
                if (!infiniteAmmoMode) vortexGrenadeCount--;
                _grenadeCooldown = 0.65f;
                Vector3 camOrigin = playerCamera.transform.position;
                Vector3 camDir = playerCamera.transform.forward;
                Vector3 spawnPos = camOrigin + camDir * 0.65f;
                Vector3 inheritVel = movement != null ? movement.velocity * 0.35f : Vector3.zero;
                Vector3 throwVel = camDir * 21f + Vector3.up * 5.0f + inheritVel;
                string attacker = ownerHealth != null ? ownerHealth.playerName : "YOU";
                VortexGrenadeProjectile.Spawn(spawnPos, throwVel, attacker, transform, true);
                ProceduralRetroAudio.PlayGrenadeThrow();
                Net1v1Manager.Instance?.SendVortexThrow(spawnPos, throwVel);
            }
        }

        private void SpawnGrenade(bool isImpulse)
        {
            Vector3 camOrigin = playerCamera.transform.position;
            Vector3 camDir = playerCamera.transform.forward;
            Vector3 spawnPos = camOrigin + camDir * 0.65f;
            Vector3 inheritVel = movement != null ? movement.velocity * 0.35f : Vector3.zero;
            Vector3 throwVel = camDir * 22f + Vector3.up * 5.2f + inheritVel;
            string attacker = ownerHealth != null ? ownerHealth.playerName : "YOU";

            GrenadeProjectile.Spawn(spawnPos, throwVel, attacker, transform, true, isImpulse);
            ProceduralRetroAudio.PlayGrenadeThrow();
            Net1v1Manager.Instance?.SendGrenadeThrow(spawnPos, throwVel, isImpulse);
        }

        private void HandleTripminePlant()
        {
            if ((tripmineCount <= 0 && !infiniteAmmoMode) || !KeybindsConfig.GetKeyDown(GameBindAction.PlantTripmine))
                return;

            Vector3 camOrigin = playerCamera.transform.position;
            Vector3 camDir = playerCamera.transform.forward;
            if (Physics.Raycast(camOrigin, camDir, out RaycastHit hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_ownColliders.Contains(hit.collider) || hit.collider.GetComponentInParent<PlayerHealth>() != null)
                    return;

                if (!infiniteAmmoMode) tripmineCount--;
                string attacker = ownerHealth != null ? ownerHealth.playerName : "YOU";
                TripmineGadget.Spawn(hit.point, hit.normal, attacker, transform, true);
                ProceduralRetroAudio.PlayTripminePlant();
                Net1v1Manager.Instance?.SendTripminePlant(hit.point, hit.normal);
                pickupToastText = "TRIPMINE ARMED";
                pickupToastTimer = 1.4f;
            }
        }

        private void HandleGrappleHook(float dt)
        {
            if (KeybindsConfig.GetKeyDown(GameBindAction.GrappleHook) && !_isGrappling && _grappleCooldown <= 0f)
            {
                Vector3 origin = playerCamera.transform.position;
                Vector3 dir = playerCamera.transform.forward;
                if (Physics.Raycast(origin, dir, out RaycastHit hit, 38f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!_ownColliders.Contains(hit.collider) && hit.collider.GetComponentInParent<PlayerHealth>() == null)
                    {
                        _isGrappling = true;
                        _grappleAnchor = hit.point;
                        _grappleActiveTimer = 1.65f;
                        _grappleCooldown = grappleCooldownDuration;
                        ProceduralRetroAudio.PlayGrapple();
                    }
                }
            }

            if (_isGrappling)
            {
                _grappleActiveTimer -= dt;
                if (KeybindsConfig.GetKeyDown(GameBindAction.Jump))
                {
                    if (movement != null) movement.AddImpulse(Vector3.up * 6.0f, true);
                    StopGrapple();
                    return;
                }
                if (!KeybindsConfig.GetKey(GameBindAction.GrappleHook) || _grappleActiveTimer <= 0f || Vector3.Distance(transform.position, _grappleAnchor) < 2.2f)
                {
                    StopGrapple();
                    return;
                }

                if (movement != null)
                {
                    Vector3 pullDir = (_grappleAnchor - transform.position).normalized;
                    movement.AddImpulse(pullDir * (44f * dt), true);
                }
                UpdateGrappleVisual();
            }
        }

        private void UpdateGrappleVisual()
        {
            if (_grappleLine == null)
            {
                GameObject lg = new GameObject("GrappleTether");
                _grappleLine = lg.AddComponent<LineRenderer>();
                _grappleLine.useWorldSpace = true;
                _grappleLine.positionCount = 2;
                _grappleLine.startWidth = 0.045f;
                _grappleLine.endWidth = 0.045f;
                _grappleLine.material = ProceduralTextures.CreateUnlitMaterial(new Color(0.25f, 1f, 0.72f));
            }
            _grappleLine.enabled = true;
            Vector3 start = playerCamera != null
                ? playerCamera.transform.position - playerCamera.transform.right * 0.25f - playerCamera.transform.up * 0.2f
                : transform.position;
            _grappleLine.SetPosition(0, start);
            _grappleLine.SetPosition(1, _grappleAnchor);
        }

        private void StopGrapple()
        {
            _isGrappling = false;
            if (_grappleLine != null)
                _grappleLine.enabled = false;
        }

        private void OnDestroy()
        {
            if (_grappleLine != null)
                Destroy(_grappleLine.gameObject);
        }

        private void HandleFiring()
        {
            if (isHoldingMelee)
                return;

            bool trigger = currentSlot == WeaponSlot.Pistol
                ? KeybindsConfig.GetKeyDown(GameBindAction.Fire)
                : KeybindsConfig.GetKey(GameBindAction.Fire);

            if (!trigger || _cooldownTimer > 0f || _swapTimer > 0f)
                return;

            int slotIdx = (int)currentSlot;
            if (!infiniteAmmoMode && ammoByWeapon[slotIdx] <= 0)
            {
                if (KeybindsConfig.GetKeyDown(GameBindAction.Fire))
                {
                    ProceduralRetroAudio.PlayDryFire();
                    pickupToastText = "OUT OF AMMO — SWAP WEAPON OR GRAB AMMO";
                    pickupToastTimer = 1.2f;
                }
                return;
            }

            if (!infiniteAmmoMode) ammoByWeapon[slotIdx]--;
            WeaponStats stats = CurrentStats;
            _cooldownTimer = stats.cooldown * fireRateScale;

            ProceduralRetroAudio.PlayWeapon(currentSlot);
            if (viewmodel != null)
            {
                float kick = currentSlot == WeaponSlot.SMG ? 0.04f : (currentSlot == WeaponSlot.Shotgun ? 0.14f : 0.12f);
                viewmodel.TriggerRecoil(kick);
            }

            Vector3 camOrigin = playerCamera.transform.position;
            Vector3 camDir = playerCamera.transform.forward;
            Vector3 muzzlePos = viewmodel != null ? viewmodel.MuzzleWorldPoint.position : camOrigin + camDir * 0.5f;
            string attacker = ownerHealth != null ? ownerHealth.playerName : "Player";

            if (stats.isProjectile)
            {
                Vector3 spawnPos = camOrigin + camDir * 0.65f;
                if (currentSlot == WeaponSlot.GrenadeLauncher)
                {
                    SeekingArrowProjectile arrow = SeekingArrowProjectile.Spawn(spawnPos, camDir, attacker, transform, true);
                    arrow.damage = stats.damage * EffectiveDamageMultiplier;
                    KillcamRecorder.Instance?.RecordShot(muzzlePos, spawnPos + camDir * 16f, stats.accentColor, 0.045f, 0.18f);
                    Net1v1Manager.Instance?.SendArrowFire(spawnPos, camDir);
                }
                else if (currentSlot == WeaponSlot.DiscLauncher)
                {
                    RicochetDiscProjectile disc = RicochetDiscProjectile.Spawn(spawnPos, camDir, attacker, transform, true);
                    disc.damage = stats.damage * EffectiveDamageMultiplier;
                    KillcamRecorder.Instance?.RecordShot(muzzlePos, spawnPos + camDir * 16f, stats.accentColor, 0.07f, 0.22f);
                    Net1v1Manager.Instance?.SendDiscFire(spawnPos, camDir);
                }
                else
                {
                    RocketProjectile rp = RocketProjectile.Spawn(spawnPos, camDir, attacker, transform, true);
                    rp.directDamage *= EffectiveDamageMultiplier;
                    rp.splashDamage *= EffectiveDamageMultiplier;
                    rp.knockbackForce *= knockbackMultiplier;
                    if (zeroSelfDamage) rp.selfSplashDamage = 0f;
                    KillcamRecorder.Instance?.RecordShot(muzzlePos, spawnPos + camDir * 16f, stats.accentColor, 0.08f, 0.24f);
                    Net1v1Manager.Instance?.SendRocketFire(spawnPos, camDir);
                }
            }
            else
            {
                FireHitscan(stats, camOrigin, camDir, muzzlePos, attacker);
            }
        }

        private void FireHitscan(WeaponStats stats, Vector3 camOrigin, Vector3 camDir, Vector3 muzzlePos, string attacker)
        {
            int totalHitDmg = 0;
            bool scoredHit = false;
            bool scoredCrit = false;

            for (int p = 0; p < stats.pellets; p++)
            {
                float effectiveSpread = isAiming ? stats.spreadDegrees * 0.65f : stats.spreadDegrees;
                Vector3 dir = ApplySpread(camDir, effectiveSpread);
                RaycastHit[] hits = Physics.RaycastAll(camOrigin, dir, 140f, ~0, QueryTriggerInteraction.Ignore);

                RaycastHit closest = default;
                bool hitAnything = false;
                float bestDist = float.MaxValue;

                for (int i = 0; i < hits.Length; i++)
                {
                    if (_ownColliders.Contains(hits[i].collider))
                        continue;
                    if (hits[i].distance < bestDist)
                    {
                        bestDist = hits[i].distance;
                        closest = hits[i];
                        hitAnything = true;
                    }
                }

                Vector3 endPoint = hitAnything ? closest.point : camOrigin + dir * 110f;

                float beamWidth = currentSlot == WeaponSlot.Railgun ? 0.085f : (currentSlot == WeaponSlot.LightningGun ? 0.06f : 0.028f);
                float beamLife = currentSlot == WeaponSlot.Railgun ? 0.34f : (currentSlot == WeaponSlot.LightningGun ? 0.075f : 0.09f);
                RailBeamEffect.Spawn(muzzlePos, endPoint, stats.accentColor, beamWidth, beamLife);
                KillcamRecorder.Instance?.RecordShot(muzzlePos, endPoint, stats.accentColor, beamWidth, beamLife);
                Net1v1Manager.Instance?.SendBeamFire(currentSlot, muzzlePos, endPoint);

                if (hitAnything)
                {
                    TripmineGadget mine = closest.collider.GetComponent<TripmineGadget>();
                    if (mine != null)
                        mine.TriggerFromShot(attacker);

                    DestructibleBridge bridge = closest.collider.GetComponent<DestructibleBridge>();
                    if (bridge != null)
                        bridge.TriggerCrack();

                    ArenaSwitch sw = closest.collider.GetComponent<ArenaSwitch>();
                    if (sw != null)
                        sw.TriggerSwitch();

                    Hitbox hb = closest.collider.GetComponent<Hitbox>();
                    PlayerHealth targetHealth = hb != null ? hb.owner : closest.collider.GetComponentInParent<PlayerHealth>();
                    if (targetHealth != null && !targetHealth.isDead && targetHealth != ownerHealth)
                    {
                        bool crit = hb != null && hb.isHead;
                        if (headshotOnlyMode && !crit)
                            continue;

                        int dmg = Mathf.RoundToInt(stats.damage * (crit ? stats.headshotMultiplier : 1f) * EffectiveDamageMultiplier);
                        if ((ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.activeGameMode == ArenaGameMode.Instagib && currentSlot == WeaponSlot.Railgun) || oneInChamberMode)
                            dmg = 999;
                        Vector3 knock = (currentSlot == WeaponSlot.Shotgun
                            ? dir * 2.1f
                            : (currentSlot == WeaponSlot.Railgun ? dir * 4.5f : (currentSlot == WeaponSlot.LightningGun ? dir * 2.8f + Vector3.up * 0.9f : Vector3.zero))) * knockbackMultiplier;
                        string tag = crit ? "HEADSHOT" : "";

                        if (Net1v1Manager.Instance != null && Net1v1Manager.Instance.IsOnlineSession)
                        {
                            Net1v1Manager.Instance.SendDamageToOpponent(dmg, crit, knock, stats.slot, "", tag);
                        }
                        else
                        {
                            targetHealth.TakeDamage(dmg, attacker, false, knock, stats.displayName, tag);
                        }

                        if (crit) ArenaMatchManager.Instance?.RecordHeadshot();
                        HealFromVampire(dmg);
                        if (oneInChamberMode && targetHealth.isDead)
                            GrantOneInChamberRound();
                        ArenaMatchManager.Instance?.AddDamagePopup(closest.point, crit ? $"-{dmg}!" : $"-{dmg}", crit ? new Color(1f, 0.85f, 0.15f) : Color.white);
                        totalHitDmg += dmg;
                        scoredHit = true;
                        if (crit) scoredCrit = true;
                    }
                }
            }

            if (scoredHit)
                NotifyHit(totalHitDmg, scoredCrit);
        }

        private static Vector3 ApplySpread(Vector3 forward, float spreadDegrees)
        {
            if (spreadDegrees <= 0.001f)
                return forward.normalized;

            float rad = spreadDegrees * Mathf.Deg2Rad;
            Vector2 rnd = Random.insideUnitCircle * Mathf.Tan(rad);
            Quaternion rot = Quaternion.LookRotation(forward);
            Vector3 local = new Vector3(rnd.x, rnd.y, 1f).normalized;
            return (rot * local).normalized;
        }
    }
}
