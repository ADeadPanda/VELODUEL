using UnityEngine;

namespace LowFiArena
{
    public enum BotDifficulty
    {
        Chill,
        Arena,
        Sweaty
    }

    /// <summary>
    /// 1v1 Arena Bot that bunny-hops, strafes, uses jump pads, and switches between Railgun, Rocket, Shotgun, and SMG.
    /// </summary>
    public class ArenaBotAI : MonoBehaviour
    {
        public BotDifficulty difficulty = BotDifficulty.Arena;
        public Transform targetPlayer;
        public PlayerHealth botHealth;
        public OpponentVisual visual;

        private Vector3 _velocity;
        private bool _isGrounded;
        private float _fireCooldown;
        private float _strafeTimer;
        private float _strafeSign = 1f;
        private float _jumpTimer;
        private WeaponSlot _activeWeapon = WeaponSlot.Pistol;
        private CharacterController _cc;
        private readonly WeaponSlot?[] _heldSlots = new WeaponSlot?[2];
        private readonly int[] _ammo = new int[WeaponDatabase.All.Length];
        private MeleeType _meleeType = MeleeType.Knife;
        private int _grenadeCount = 1;
        private int _vortexCount;
        private float _grenadeCooldown;
        private float _quadDamageTimer;
        private float _dashCooldown;
        private Vector3 _lastSafePos;
        public float lastMeleeSwingTime = -10f;
        public float speedScale = 1f;
        public float gravityScaleOverride = 1f;
        public float dashCooldownDuration = 2.6f;
        public float vampireHealRatio;
        public bool meleeOnlyMode;
        public bool oneInChamberMode;
        public bool headshotOnlyMode;
        public bool zeroSelfDamage;
        public bool lockWeaponPickups;
        public bool infiniteAmmoMode;
        public bool isFrozen;

        public float EffectiveDamageMult => _quadDamageTimer > 0f ? 3f : 1f;

        public void Initialize(PlayerHealth health, Transform player, BotDifficulty diff)
        {
            botHealth = health;
            targetPlayer = player;
            difficulty = diff;

            _cc = gameObject.GetComponent<CharacterController>();
            if (_cc == null)
                _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.44f;
            _cc.stepOffset = 0.45f;
            ResetLoadout();
        }

        public void ResetLoadout()
        {
            for (int i = 0; i < _ammo.Length && i < WeaponDatabase.All.Length; i++)
                _ammo[i] = WeaponDatabase.All[i].startingAmmo;

            _heldSlots[0] = WeaponSlot.Pistol;
            _heldSlots[1] = null;
            _meleeType = MeleeType.Knife;
            _grenadeCount = 1;
            _vortexCount = 0;
            _grenadeCooldown = 2.0f;
            _quadDamageTimer = 0f;
            _dashCooldown = 0f;
            _activeWeapon = WeaponSlot.Pistol;
            lastMeleeSwingTime = -10f;
            if (botHealth != null) botHealth.isGuardBlocking = false;
            visual?.SetQuadAura(false);
            visual?.SetWeaponColor(WeaponSlot.Pistol);
            visual?.SetBackMelee(MeleeType.Knife);
        }

        public void SetCustomLoadout(WeaponSlot s0, WeaponSlot? s1, MeleeType melee, int frags, bool infiniteBias = false)
        {
            ResetLoadout();
            _heldSlots[0] = s0;
            _heldSlots[1] = s1;
            _meleeType = melee;
            _grenadeCount = frags;
            _activeWeapon = s0;
            infiniteAmmoMode = infiniteBias;
            if (infiniteBias)
            {
                for (int i = 0; i < _ammo.Length && i < WeaponDatabase.All.Length; i++)
                    _ammo[i] = WeaponDatabase.All[i].maxAmmo * 3;
            }
            if (botHealth != null) botHealth.isGuardBlocking = melee == MeleeType.Shield;
            visual?.SetWeaponColor(s0);
            visual?.SetBackMelee(melee);
        }

        public void SetSingleChamberAmmo(WeaponSlot slot, int rounds)
        {
            _heldSlots[0] = slot;
            _heldSlots[1] = null;
            _ammo[(int)slot] = Mathf.Max(0, rounds);
            infiniteAmmoMode = false;
            _activeWeapon = slot;
            if (meleeOnlyMode || rounds <= 0)
                visual?.SetHeldMelee(_meleeType);
            else
                visual?.SetWeaponColor(slot);
        }

        public void GrantOneInChamberRound()
        {
            if (!oneInChamberMode) return;
            WeaponSlot s = _heldSlots[0] ?? _activeWeapon;
            _ammo[(int)s] = Mathf.Min(3, _ammo[(int)s] + 1);
            visual?.SetWeaponColor(s);
        }

        public bool GrantQuadDamage(float seconds)
        {
            _quadDamageTimer = Mathf.Max(_quadDamageTimer, seconds);
            visual?.SetQuadAura(true);
            return true;
        }

        public bool GrantVortexGrenades(int count)
        {
            if (_vortexCount >= 2) return false;
            _vortexCount = Mathf.Min(2, _vortexCount + count);
            return true;
        }

        public void HealFromVampire(int damageDealt)
        {
            if (vampireHealRatio <= 0.001f || botHealth == null || botHealth.isDead) return;
            int heal = Mathf.Max(1, Mathf.RoundToInt(damageDealt * vampireHealRatio));
            botHealth.ApplyPickup(heal, 0);
        }

        public void AdvanceGunGameWeapon(WeaponSlot slot)
        {
            _heldSlots[0] = slot;
            _heldSlots[1] = null;
            _ammo[(int)slot] = WeaponDatabase.Get(slot).maxAmmo * 2;
            _activeWeapon = slot;
            visual?.SetWeaponColor(slot);
        }

        public bool GrantWeaponPickup(WeaponSlot slot)
        {
            WeaponStats stats = WeaponDatabase.Get(slot);
            if ((_heldSlots[0].HasValue && _heldSlots[0].Value == slot) ||
                (_heldSlots[1].HasValue && _heldSlots[1].Value == slot))
            {
                int idx = (int)slot;
                if (_ammo[idx] >= stats.maxAmmo) return false;
                _ammo[idx] = Mathf.Min(stats.maxAmmo, _ammo[idx] + stats.ammoPickup);
                return true;
            }

            if (!_heldSlots[1].HasValue)
            {
                _heldSlots[1] = slot;
                _ammo[(int)slot] = stats.startingAmmo;
                return true;
            }

            // Upgrade out of Pistol if holding 2 guns and Pistol is one of them
            if (_heldSlots[0].Value == WeaponSlot.Pistol)
            {
                _heldSlots[0] = slot;
                _ammo[(int)slot] = stats.startingAmmo;
                return true;
            }

            return false;
        }

        public bool GrantAmmoPack()
        {
            bool added = false;
            for (int i = 0; i < _heldSlots.Length; i++)
            {
                if (!_heldSlots[i].HasValue) continue;
                int idx = (int)_heldSlots[i].Value;
                WeaponStats stats = WeaponDatabase.All[idx];
                if (_ammo[idx] < stats.maxAmmo)
                {
                    _ammo[idx] = Mathf.Min(stats.maxAmmo, _ammo[idx] + stats.ammoPickup);
                    added = true;
                }
            }
            return added;
        }

        public bool GrantGrenades(int count)
        {
            if (_grenadeCount >= 3)
                return false;
            _grenadeCount = Mathf.Min(3, _grenadeCount + count);
            return true;
        }

        public bool GrantMeleePickup(MeleeType type)
        {
            if (_meleeType == type)
                return false;
            _meleeType = type;
            if (botHealth != null) botHealth.isGuardBlocking = type == MeleeType.Shield;
            visual?.SetBackMelee(type);
            return true;
        }

        public void Teleport(Vector3 feetPos, float yaw)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = feetPos + Vector3.up * 0.95f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _velocity = Vector3.zero;
            _lastSafePos = transform.position;
            if (_cc != null) _cc.enabled = true;
        }

        public void ApplyJumpPad(Vector3 launchVel, bool overrideY)
        {
            if (overrideY) _velocity.y = 0f;
            _velocity += launchVel;
            _isGrounded = false;
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            _velocity += impulse;
        }

        private void Update()
        {
            if (botHealth == null || botHealth.isDead || targetPlayer == null || isFrozen)
                return;

            if (transform.position.y < -9f)
            {
                botHealth.armor = 0;
                botHealth.TakeDamage(999, "THE VOID", false, Vector3.zero, "VOID FALL");
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_quadDamageTimer > 0f)
            {
                _quadDamageTimer = Mathf.Max(0f, _quadDamageTimer - dt);
                if (_quadDamageTimer <= 0f)
                    visual?.SetQuadAura(false);
            }
            if (_dashCooldown > 0f)
                _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
            UpdateMovement(dt);
            UpdateCombat(dt);
        }

        private void UpdateMovement(float dt)
        {
            Vector3 toTarget = targetPlayer.position - transform.position;
            Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
            float dist = flatToTarget.magnitude;
            Vector3 fwd = dist > 0.1f ? flatToTarget / dist : transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);

            transform.rotation = Quaternion.LookRotation(fwd);

            _strafeTimer -= dt;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(0.55f, 1.35f);
                _strafeSign = Random.value < 0.5f ? -1f : 1f;
            }

            bool rushWithMelee = meleeOnlyMode || (oneInChamberMode && !HasAnyAmmo());
            float desiredRange = rushWithMelee ? 1.4f : (ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.activeGameMode == ArenaGameMode.Instagib ? 16f : 13f);
            float fwdInput = dist > desiredRange + 3f ? 1f : (!rushWithMelee && dist < desiredRange - 4f ? -0.7f : 0f);
            Vector3 wishDir = (fwd * fwdInput + right * _strafeSign).normalized;

            // Only seek weapons/ammo in modes that allow ground weapon pickups; otherwise pursue powerups/health
            if (!rushWithMelee && !lockWeaponPickups && (!_heldSlots[1].HasValue || !HasAnyAmmo()))
            {
                PickupItem nearestPickup = FindNearestPickup(!HasAnyAmmo() ? PickupType.Ammo : PickupType.Weapon);
                if (nearestPickup != null)
                {
                    Vector3 toPickup = nearestPickup.transform.position - transform.position;
                    toPickup.y = 0f;
                    if (toPickup.sqrMagnitude > 0.5f)
                        wishDir = (toPickup.normalized * 0.85f + right * _strafeSign * 0.25f).normalized;
                }
            }
            else if (rushWithMelee && _dashCooldown <= 0f && dist > 5f && dist < 17f && HasGroundAt(transform.position + fwd * 3.5f))
            {
                _dashCooldown = dashCooldownDuration;
                _velocity += fwd * 14f + Vector3.up * 2.5f;
                ProceduralRetroAudio.PlayDash();
            }
            else if (botHealth != null && botHealth.health < 55)
            {
                PickupItem hpPickup = FindNearestPickup(PickupType.Health);
                if (hpPickup != null)
                {
                    Vector3 toHp = hpPickup.transform.position - transform.position;
                    toHp.y = 0f;
                    if (toHp.sqrMagnitude > 0.5f)
                        wishDir = (toHp.normalized * 0.8f + right * _strafeSign * 0.25f).normalized;
                }
            }

            // Keep bot from strafing or jumping off void edges (both grounded and airborne)
            bool safeToJump = true;
            if (wishDir.sqrMagnitude > 0.01f)
            {
                bool groundNear = HasGroundAt(transform.position + wishDir * 2.4f);
                bool groundArc = HasGroundAt(transform.position + wishDir * 4.0f);
                safeToJump = groundNear && groundArc;

                if (!groundNear)
                {
                    _strafeSign = -_strafeSign;
                    Vector3 toSafe = _lastSafePos - transform.position;
                    toSafe.y = 0f;
                    if (toSafe.sqrMagnitude > 0.5f && HasGroundAt(transform.position + toSafe.normalized * 1.5f))
                        wishDir = toSafe.normalized;
                    else
                    {
                        Vector3 toCenter = new Vector3(-transform.position.x, 0f, -transform.position.z);
                        wishDir = toCenter.sqrMagnitude > 1f ? toCenter.normalized : -fwd;
                    }
                }
            }

            float moveSpeed = (difficulty == BotDifficulty.Sweaty ? 12.2f : (difficulty == BotDifficulty.Arena ? 10.2f : 8.0f)) * speedScale;
            Vector3 targetHoriz = wishDir * moveSpeed;

            float frictionScale = ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.mapBuilder != null
                ? ArenaMatchManager.Instance.mapBuilder.groundFrictionScale
                : 1f;
            float gravScale = (ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.mapBuilder != null
                ? ArenaMatchManager.Instance.mapBuilder.gravityScale
                : 1f) * gravityScaleOverride;

            if (_cc != null && _cc.isGrounded)
            {
                _isGrounded = true;
                if (HasGroundAt(transform.position))
                    _lastSafePos = transform.position;

                float groundBlend = Mathf.Lerp(2.5f, 10f, Mathf.Clamp01(frictionScale));
                _velocity.x = Mathf.Lerp(_velocity.x, targetHoriz.x, groundBlend * dt);
                _velocity.z = Mathf.Lerp(_velocity.z, targetHoriz.z, groundBlend * dt);

                // Carry bot with moving platforms underneath
                if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit floorHit, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    MovingPlatform mp = floorHit.collider.GetComponentInParent<MovingPlatform>();
                    if (mp != null)
                        _cc.Move(mp.DeltaPosition);
                }

                _jumpTimer -= dt;
                if (_jumpTimer <= 0f)
                {
                    if (safeToJump)
                    {
                        _jumpTimer = difficulty == BotDifficulty.Chill ? Random.Range(1.2f, 2.2f) : Random.Range(0.15f, 0.55f);
                        _velocity.y = 9.0f;
                        _isGrounded = false;
                    }
                    else
                    {
                        _jumpTimer = 0.25f;
                    }
                }
            }
            else
            {
                _isGrounded = false;
                _velocity.y -= 24f * gravScale * dt;
                bool movingOverVoid = !HasGroundAt(transform.position + new Vector3(_velocity.x, 0f, _velocity.z).normalized * 1.8f);
                float airSteer = movingOverVoid ? 9.5f : 2.8f;
                _velocity.x = Mathf.Lerp(_velocity.x, targetHoriz.x, airSteer * dt);
                _velocity.z = Mathf.Lerp(_velocity.z, targetHoriz.z, airSteer * dt);
            }

            if (_cc != null && _cc.enabled)
                _cc.Move(_velocity * dt);
        }

        private void UpdateCombat(float dt)
        {
            if (_grenadeCooldown > 0f) _grenadeCooldown -= dt;
            _fireCooldown -= dt;
            if (_fireCooldown > 0f)
                return;

            Vector3 eyePos = transform.position + Vector3.up * 0.65f;
            Vector3 targetCenter = targetPlayer.position + Vector3.up * 0.1f;
            Vector3 toTarget = targetCenter - eyePos;
            float dist = toTarget.magnitude;
            Vector3 dir = toTarget.normalized;

            // Line of sight check (ignore self)
            if (Physics.Raycast(eyePos, dir, out RaycastHit losHit, dist - 0.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!losHit.collider.transform.IsChildOf(targetPlayer))
                    return;
            }

            // Throw Frag or Vortex grenade occasionally at mid-range (not in BladeDuel / 1-Chamber)
            if (!meleeOnlyMode && !oneInChamberMode && _grenadeCooldown <= 0f && dist > 8f && dist < 21f && Random.value < 0.25f)
            {
                if (_vortexCount > 0)
                {
                    _vortexCount--;
                    _grenadeCooldown = 6.0f;
                    Vector3 throwVel = dir * 19f + Vector3.up * 5.8f;
                    VortexGrenadeProjectile.Spawn(eyePos + dir * 0.7f, throwVel, botHealth.playerName, transform, true);
                    ProceduralRetroAudio.PlayGrenadeThrow();
                }
                else if (_grenadeCount > 0)
                {
                    _grenadeCount--;
                    _grenadeCooldown = 5.5f;
                    Vector3 throwVel = dir * 19f + Vector3.up * 5.8f;
                    GrenadeProjectile.Spawn(eyePos + dir * 0.7f, throwVel, botHealth.playerName, transform, true);
                    ProceduralRetroAudio.PlayGrenadeThrow();
                }
            }

            // Close-quarters STRAFTAT melee lunge if player is in reach (or out of ammo / BladeDuel)
            MeleeStats ms = MeleeDatabase.Get(_meleeType);
            if (dist <= ms.reach + 0.35f)
            {
                lastMeleeSwingTime = Time.time;
                _fireCooldown = ms.cooldown * (meleeOnlyMode ? 1.05f : 1.25f);
                _velocity += dir * ms.lungeForce;
                ProceduralRetroAudio.PlayMeleeSwing();
                SlashArcFX.Spawn(eyePos + dir * 0.45f, dir, transform.right, Vector3.up, ms.accentColor, ms.reach * 0.5f);
                KillcamRecorder.Instance?.RecordShot(eyePos + dir * 0.45f, eyePos + dir * (0.45f + ms.reach), ms.accentColor, 0.16f, 0.16f);

                PlayerHealth victim = targetPlayer.GetComponent<PlayerHealth>();
                if (victim != null && !victim.isDead && dist <= ms.reach)
                {
                    WeaponController pwc = victim.GetComponent<WeaponController>();
                    bool clash = pwc != null && (Time.time - pwc.lastMeleeSwingTime) <= 0.32f;
                    if (clash)
                    {
                        ProceduralRetroAudio.PlayClashClang();
                        _velocity += -dir * 11f + Vector3.up * 4f;
                        victim.TakeDamage(15, botHealth.playerName, false, dir * 12f + Vector3.up * 4f, ms.displayName, "CLASH");
                    }
                    else
                    {
                        int meleeDmg = Mathf.RoundToInt(ms.damage * EffectiveDamageMult);
                        victim.TakeDamage(meleeDmg, botHealth.playerName, false, dir * ms.knockbackForce + Vector3.up * 4f, ms.displayName);
                        HealFromVampire(meleeDmg);
                        ProceduralRetroAudio.PlayMeleeHit();
                    }
                }
                return;
            }

            // Pick best held weapon with ammo
            if (meleeOnlyMode || !TryChooseBestHeldWeapon(dist, out _activeWeapon))
                return;

            if (!infiniteAmmoMode)
            {
                _ammo[(int)_activeWeapon] = Mathf.Max(0, _ammo[(int)_activeWeapon] - 1);
                if (oneInChamberMode && _ammo[(int)_activeWeapon] <= 0)
                    visual?.SetHeldMelee(_meleeType);
            }

            WeaponStats stats = WeaponDatabase.Get(_activeWeapon);
            float fireScale = difficulty == BotDifficulty.Chill ? 1.55f : (difficulty == BotDifficulty.Arena ? 1.18f : 0.96f);
            _fireCooldown = stats.cooldown * fireScale;

            float inaccuracyDeg = difficulty == BotDifficulty.Chill ? 5.5f : (difficulty == BotDifficulty.Arena ? 2.6f : 1.0f);
            Vector3 headAimTarget = targetPlayer.position + Vector3.up * (headshotOnlyMode ? 0.65f : 0.10f);
            Vector3 aimDir = (headAimTarget - eyePos).normalized;

            if (_activeWeapon == WeaponSlot.RocketLauncher)
            {
                Vector3 feetTarget = targetPlayer.position - Vector3.up * 0.6f;
                Vector3 rocketDir = AddSpread((feetTarget - eyePos).normalized, inaccuracyDeg);
                RocketProjectile rp = RocketProjectile.Spawn(eyePos + rocketDir * 0.8f, rocketDir, botHealth.playerName, transform, true);
                rp.directDamage *= EffectiveDamageMult;
                rp.splashDamage *= EffectiveDamageMult;
                if (zeroSelfDamage) rp.selfSplashDamage = 0f;
                KillcamRecorder.Instance?.RecordShot(eyePos + transform.right * 0.3f, eyePos + rocketDir * 16f, stats.accentColor, 0.08f, 0.24f);
                ProceduralRetroAudio.PlayWeapon(WeaponSlot.RocketLauncher);
            }
            else if (_activeWeapon == WeaponSlot.GrenadeLauncher)
            {
                Vector3 arrowDir = AddSpread(aimDir, inaccuracyDeg * 0.85f);
                SeekingArrowProjectile arr = SeekingArrowProjectile.Spawn(eyePos + arrowDir * 0.8f, arrowDir, botHealth.playerName, transform, true);
                arr.damage = stats.damage * EffectiveDamageMult;
                KillcamRecorder.Instance?.RecordShot(eyePos + transform.right * 0.3f, eyePos + arrowDir * 16f, stats.accentColor, 0.045f, 0.18f);
                ProceduralRetroAudio.PlayWeapon(WeaponSlot.GrenadeLauncher);
            }
            else if (_activeWeapon == WeaponSlot.DiscLauncher)
            {
                Vector3 discDir = AddSpread(aimDir, inaccuracyDeg * 0.8f);
                RicochetDiscProjectile disc = RicochetDiscProjectile.Spawn(eyePos + discDir * 0.8f, discDir, botHealth.playerName, transform, true);
                disc.damage = stats.damage * EffectiveDamageMult;
                KillcamRecorder.Instance?.RecordShot(eyePos + transform.right * 0.3f, eyePos + discDir * 16f, stats.accentColor, 0.07f, 0.22f);
                ProceduralRetroAudio.PlayWeapon(WeaponSlot.DiscLauncher);
            }
            else
            {
                ProceduralRetroAudio.PlayWeapon(_activeWeapon);
                for (int p = 0; p < stats.pellets; p++)
                {
                    Vector3 shotDir = AddSpread(aimDir, inaccuracyDeg + stats.spreadDegrees);
                    Vector3 endPos = eyePos + shotDir * 95f;

                    if (Physics.Raycast(eyePos, shotDir, out RaycastHit hit, 95f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!hit.collider.transform.IsChildOf(transform))
                        {
                            endPos = hit.point;
                            PlayerHealth victim = hit.collider.GetComponentInParent<PlayerHealth>();
                            if (victim != null && victim != botHealth && !victim.isDead)
                            {
                                bool crit = hit.point.y >= victim.transform.position.y + 0.42f;
                                if (!headshotOnlyMode || crit)
                                {
                                    int dmg = Mathf.RoundToInt(stats.damage * (crit ? stats.headshotMultiplier : 1f) * EffectiveDamageMult);
                                    if ((ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.activeGameMode == ArenaGameMode.Instagib && _activeWeapon == WeaponSlot.Railgun) || oneInChamberMode)
                                        dmg = 999;
                                    Vector3 knock = _activeWeapon == WeaponSlot.Railgun ? shotDir * 3.5f : (_activeWeapon == WeaponSlot.LightningGun ? shotDir * 2.2f : Vector3.zero);
                                    victim.TakeDamage(dmg, botHealth.playerName, false, knock, stats.displayName, crit ? "HEADSHOT" : "");
                                    HealFromVampire(dmg);
                                }
                            }
                        }
                    }

                    float bw = _activeWeapon == WeaponSlot.Railgun ? 0.08f : 0.025f;
                    float bl = _activeWeapon == WeaponSlot.Railgun ? 0.28f : 0.08f;
                    Vector3 bStart = eyePos + transform.right * 0.3f;
                    RailBeamEffect.Spawn(bStart, endPos, stats.accentColor, bw, bl);
                    KillcamRecorder.Instance?.RecordShot(bStart, endPos, stats.accentColor, bw, bl);
                }
            }
        }

        private bool HasAnyAmmo()
        {
            for (int i = 0; i < _heldSlots.Length; i++)
            {
                if (_heldSlots[i].HasValue && _ammo[(int)_heldSlots[i].Value] > 0)
                    return true;
            }
            return false;
        }

        private bool TryChooseBestHeldWeapon(float dist, out WeaponSlot chosen)
        {
            chosen = WeaponSlot.Pistol;
            bool has0 = _heldSlots[0].HasValue && _ammo[(int)_heldSlots[0].Value] > 0;
            bool has1 = _heldSlots[1].HasValue && _ammo[(int)_heldSlots[1].Value] > 0;

            if (!has0 && !has1) return false;
            if (has0 && !has1) { chosen = _heldSlots[0].Value; return true; }
            if (!has0 && has1) { chosen = _heldSlots[1].Value; return true; }

            WeaponSlot w0 = _heldSlots[0].Value;
            WeaponSlot w1 = _heldSlots[1].Value;
            if (dist > 18f && (w0 == WeaponSlot.Railgun || w1 == WeaponSlot.Railgun))
                chosen = w0 == WeaponSlot.Railgun ? w0 : w1;
            else
                chosen = w1 != WeaponSlot.Pistol ? w1 : w0;
            return true;
        }

        private bool HasGroundAt(Vector3 worldPos)
        {
            Vector3 origin = new Vector3(worldPos.x, transform.position.y + 0.6f, worldPos.z);
            return Physics.Raycast(origin, Vector3.down, 7.5f, ~0, QueryTriggerInteraction.Ignore);
        }

        private PickupItem FindNearestPickup(PickupType desiredType)
        {
            PickupItem[] items = FindObjectsOfType<PickupItem>();
            PickupItem best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < items.Length; i++)
            {
                PickupItem item = items[i];
                if (!item.IsAvailable) continue;
                if (item.pickupType != desiredType) continue;
                if (desiredType == PickupType.Weapon && lockWeaponPickups) continue;

                // Don't walk straight off a void ledge toward an island pickup across a gap
                Vector3 p = item.transform.position;
                if (!HasGroundAt(Vector3.Lerp(transform.position, p, 0.25f)) ||
                    !HasGroundAt(Vector3.Lerp(transform.position, p, 0.50f)))
                    continue;

                float dSq = (p - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = item;
                }
            }
            return best;
        }

        private static Vector3 AddSpread(Vector3 dir, float degrees)
        {
            Vector2 r = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            return (Quaternion.LookRotation(dir) * new Vector3(r.x, r.y, 1f)).normalized;
        }
    }
}
