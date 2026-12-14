using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Classic Quake / Source-style movement controller using swept capsule collision.
    /// Supports air-strafing, bunny-hopping, surf/ramp sliding, crouch, jump buffering, and rocket-jump impulses.
    /// </summary>
    public class QuakeMovement : MonoBehaviour
    {
        [Header("Look")]
        public Transform cameraPivot;
        public Camera playerCamera;
        public float mouseSensitivity = 2.2f;
        public float baseFov = 98f;
        public float maxSpeedFovBoost = 14f;
        public float strafeRollAngle = 1.6f;
        public bool invertY;
        public bool strafeTiltEnabled = true;

        [HideInInspector] public float lookSensitivityMultiplier = 1f;
        [HideInInspector] public float fovOverrideWeight;
        [HideInInspector] public float targetZoomFov = 98f;

        [Header("Dimensions")]
        public float radius = 0.44f;
        public float standingHeight = 1.85f;
        public float crouchHeight = 1.05f;
        public float standEyeOffset = 0.72f;
        public float crouchEyeOffset = 0.30f;
        public float stepHeight = 0.45f;

        [Header("Classic Arena Physics")]
        public float gravity = 24f;
        public float maxGroundSpeed = 10.5f;
        public float crouchSpeed = 5.8f;
        public float groundAccel = 14f;
        public float groundFriction = 6.2f;
        public float stopSpeed = 2.8f;
        public float airAccel = 125f;
        public float airWishCap = 2.4f;
        public float jumpSpeed = 9.2f;
        public bool autoBhop = true;
        public float moveSpeedScale = 1f;

        [Header("Runtime State")]
        public Vector3 velocity;
        public bool isGrounded;
        public bool isCrouching;
        public bool isSurfing;
        public float yaw;
        public float pitch;
        public bool inputLocked;
        public bool noclipMode;
        public bool infiniteAirJumps;

        private float _currentHeight;
        private float _jumpBufferTimer;
        private float _coyoteTimer;
        private float _ungroundTimer;
        private float _wallKickCooldown;
        public float wallKickToastTimer;
        public float dashToastTimer;
        public float dashCooldownDuration = 2.6f;
        public float dashForce = 21.5f;
        public float StrafeAlignmentScore { get; private set; }
        public float DashCooldownRemaining => Mathf.Max(0f, _dashCooldown);
        public float gravityScaleOverride = 1f;
        private float _dashCooldown;
        private float _footstepTimer;
        private float _currentRoll;
        private float _currentFov;
        private Vector3 _groundNormal = Vector3.up;
        private MovingPlatform _groundPlatform;
        private readonly HashSet<Collider> _ownColliders = new HashSet<Collider>();
        private PlayerHealth _health;

        public float HorizontalSpeed => new Vector3(velocity.x, 0f, velocity.z).magnitude;

        private void Awake()
        {
            _currentHeight = standingHeight;
            _currentFov = baseFov;
            _health = GetComponent<PlayerHealth>();
            RefreshOwnColliders();
        }

        public void RefreshOwnColliders()
        {
            _ownColliders.Clear();
            foreach (var col in GetComponentsInChildren<Collider>(true))
                _ownColliders.Add(col);
        }

        private bool IsOwnCollider(Collider col)
        {
            return col == null || _ownColliders.Contains(col) || col.transform.IsChildOf(transform);
        }

        public void Teleport(Vector3 feetPosition, float newYaw)
        {
            TeleportPreserveVelocity(feetPosition, newYaw, Vector3.zero);
            pitch = 0f;
            fovOverrideWeight = 0f;
            lookSensitivityMultiplier = 1f;
            _currentFov = baseFov;
            ApplyCameraTransform(0f, Time.deltaTime);
        }

        public void TeleportPreserveVelocity(Vector3 feetPosition, float newYaw, Vector3 newVelocity)
        {
            transform.position = feetPosition + Vector3.up * (_currentHeight * 0.5f);
            velocity = newVelocity;
            yaw = newYaw;
            isGrounded = false;
            _groundPlatform = null;
            _ungroundTimer = 0.08f;
            ApplyCameraTransform(ReadStrafeInput(), Mathf.Max(Time.deltaTime, 0.016f));
            Physics.SyncTransforms();
        }

        public void AddImpulse(Vector3 impulse, bool unground = true)
        {
            velocity += impulse;
            if (unground && impulse.y > 0.5f)
            {
                isGrounded = false;
                _ungroundTimer = 0.12f;
                _coyoteTimer = 0f;
            }
        }

        private void Update()
        {
            if (inputLocked)
                return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_health != null && _health.isDead)
            {
                if (cameraPivot != null)
                {
                    Vector3 pivotPos = cameraPivot.localPosition;
                    pivotPos.y = Mathf.Lerp(pivotPos.y, -0.35f, 10f * dt);
                    cameraPivot.localPosition = pivotPos;
                    _currentRoll = Mathf.Lerp(_currentRoll, 16f, 10f * dt);
                    pitch = Mathf.Lerp(pitch, -14f, 8f * dt);
                    cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, _currentRoll);
                }
                return;
            }

            UpdateLook(dt);
            UpdateMovement(dt);
            ProceduralRetroAudio.UpdateSpeedWind(HorizontalSpeed);
            if (wallKickToastTimer > 0f) wallKickToastTimer = Mathf.Max(0f, wallKickToastTimer - dt);
            if (dashToastTimer > 0f) dashToastTimer = Mathf.Max(0f, dashToastTimer - dt);
        }

        private static float ReadForwardInput()
        {
            float v = 0f;
            if (KeybindsConfig.GetKey(GameBindAction.MoveForward) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (KeybindsConfig.GetKey(GameBindAction.MoveBack) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            return v;
        }

        private static float ReadStrafeInput()
        {
            float h = 0f;
            if (KeybindsConfig.GetKey(GameBindAction.MoveRight) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (KeybindsConfig.GetKey(GameBindAction.MoveLeft) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            return h;
        }

        private void UpdateLook(float dt)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float effSens = mouseSensitivity * lookSensitivityMultiplier;
                float mx = Input.GetAxisRaw("Mouse X") * effSens;
                float my = Input.GetAxisRaw("Mouse Y") * effSens;

                yaw += mx;
                float invertSign = invertY ? -1f : 1f;
                pitch = Mathf.Clamp(pitch - my * invertSign, -89f, 89f);
            }

            float strafeInput = ReadStrafeInput();
            ApplyCameraTransform(strafeInput, dt);
        }

        private void ApplyCameraTransform(float strafeInput, float dt)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (cameraPivot != null)
            {
                float targetEye = isCrouching ? crouchEyeOffset : standEyeOffset;
                Vector3 pivotPos = cameraPivot.localPosition;
                pivotPos.y = Mathf.Lerp(pivotPos.y, targetEye, 18f * dt);
                cameraPivot.localPosition = pivotPos;

                float rollScale = 1f - fovOverrideWeight * 0.8f;
                float targetRoll = strafeTiltEnabled ? (-strafeInput * strafeRollAngle * rollScale) : 0f;
                _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, 14f * dt);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, _currentRoll);
            }

            if (playerCamera != null)
            {
                float speedRatio = Mathf.Clamp01((HorizontalSpeed - maxGroundSpeed) / 22f);
                float hipFov = baseFov + speedRatio * maxSpeedFovBoost;
                float targetFov = Mathf.Lerp(hipFov, targetZoomFov, fovOverrideWeight);
                _currentFov = Mathf.Lerp(_currentFov, targetFov, 14f * dt);
                playerCamera.fieldOfView = _currentFov;
            }
        }

        private void UpdateMovement(float dt)
        {
            if (noclipMode)
            {
                float fwdIn = ReadForwardInput();
                float strIn = ReadStrafeInput();
                float upIn = (KeybindsConfig.GetKey(GameBindAction.Jump) ? 1f : 0f) - (KeybindsConfig.GetKey(GameBindAction.Crouch) ? 1f : 0f);
                Vector3 lookFwd = playerCamera != null ? playerCamera.transform.forward : transform.forward;
                Vector3 lookRight = playerCamera != null ? playerCamera.transform.right : transform.right;
                Vector3 flyDir = lookFwd * fwdIn + lookRight * strIn + Vector3.up * upIn;
                if (flyDir.sqrMagnitude > 1f) flyDir.Normalize();
                float flySpd = maxGroundSpeed * moveSpeedScale * 1.9f;
                velocity = flyDir * flySpd;
                transform.position += velocity * dt;
                isGrounded = false;
                return;
            }

            if (isGrounded && _groundPlatform != null)
                transform.position += _groundPlatform.DeltaPosition;

            HandleCrouch(dt);

            if (_ungroundTimer > 0f)
                _ungroundTimer -= dt;
            if (_wallKickCooldown > 0f)
                _wallKickCooldown -= dt;
            if (_dashCooldown > 0f)
                _dashCooldown -= dt;

            if (KeybindsConfig.GetKeyDown(GameBindAction.Jump))
                _jumpBufferTimer = 0.14f;
            else if (autoBhop && KeybindsConfig.GetKey(GameBindAction.Jump))
                _jumpBufferTimer = 0.05f;
            else
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

            CheckGround();

            if (isGrounded)
                _coyoteTimer = 0.1f;
            else
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);

            float forward = ReadForwardInput();
            float right = ReadStrafeInput();

            Vector3 wishForward = transform.forward;
            Vector3 wishRight = transform.right;
            Vector3 wishDir = (wishForward * forward + wishRight * right);
            if (wishDir.sqrMagnitude > 1f)
                wishDir.Normalize();

            // Directional Air/Ground Dash
            if (_dashCooldown <= 0f && KeybindsConfig.GetKeyDown(GameBindAction.AirDash))
            {
                Vector3 dashDir = wishDir.sqrMagnitude > 0.01f ? wishDir.normalized : wishForward;
                float keepSpeed = Mathf.Max(HorizontalSpeed, dashForce * moveSpeedScale);
                velocity.x = dashDir.x * keepSpeed;
                velocity.z = dashDir.z * keepSpeed;
                if (!isGrounded) velocity.y = Mathf.Max(velocity.y, 4.2f);
                else { velocity.y = 3.2f; isGrounded = false; _ungroundTimer = 0.08f; }
                _dashCooldown = dashCooldownDuration;
                dashToastTimer = 0.55f;
                ProceduralRetroAudio.PlayDash();
            }

            // Strafe Alignment Trainer metric (how perpendicular air-strafe input is to velocity)
            if (!isGrounded && wishDir.sqrMagnitude > 0.05f && HorizontalSpeed > 3f)
            {
                Vector3 horizVel = new Vector3(velocity.x, 0f, velocity.z).normalized;
                float dot = Vector3.Dot(horizVel, wishDir.normalized);
                StrafeAlignmentScore = 1f - Mathf.Clamp01(Mathf.Abs(dot - 0.18f) * 1.4f);
            }
            else
            {
                StrafeAlignmentScore = Mathf.Lerp(StrafeAlignmentScore, 0f, 8f * dt);
            }

            bool jumpedThisFrame = false;
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                // Inherit moving platform momentum on jump-off
                if (_groundPlatform != null)
                    velocity += _groundPlatform.CurrentVelocity * 0.85f;

                // Classic Quake bhop: skip ground friction on the jump tick to preserve speed
                velocity.y = Mathf.Max(velocity.y, jumpSpeed);
                isGrounded = false;
                _groundPlatform = null;
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                _ungroundTimer = 0.08f;
                jumpedThisFrame = true;
                ProceduralRetroAudio.PlayBhopJump();
            }
            else if (!isGrounded && _coyoteTimer <= 0f && KeybindsConfig.GetKeyDown(GameBindAction.Jump))
            {
                if (_wallKickCooldown <= 0f && TryWallKick())
                {
                    // Wall-kick handled
                }
                else if (infiniteAirJumps)
                {
                    velocity.y = Mathf.Max(velocity.y * 0.35f, jumpSpeed);
                    _ungroundTimer = 0.08f;
                    ProceduralRetroAudio.PlayBhopJump();
                }
            }

            if (isGrounded && !jumpedThisFrame)
            {
                GroundMove(wishDir, dt);
            }
            else
            {
                AirMove(wishDir, dt);
            }

            SlideMove(dt);
            ResolveOverlaps();
            Physics.SyncTransforms();
            CheckTriggerInteractions();

            if (isGrounded && HorizontalSpeed > 3.5f)
            {
                _footstepTimer -= dt * (HorizontalSpeed / maxGroundSpeed);
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = 0.34f;
                    ProceduralRetroAudio.PlayFootstep();
                }
            }
        }

        private void HandleCrouch(float dt)
        {
            bool wantsCrouch = KeybindsConfig.GetKey(GameBindAction.Crouch);
            if (!wantsCrouch && isCrouching)
            {
                // Ensure headroom before uncrouching
                float halfStand = standingHeight * 0.5f - radius;
                Vector3 feet = transform.position - Vector3.up * (_currentHeight * 0.5f);
                Vector3 center = feet + Vector3.up * (standingHeight * 0.5f);
                if (!CheckCapsuleBlocked(center - Vector3.up * halfStand, center + Vector3.up * halfStand, radius * 0.96f))
                    isCrouching = false;
            }
            else if (wantsCrouch)
            {
                isCrouching = true;
            }

            float targetHeight = isCrouching ? crouchHeight : standingHeight;
            float prevHeight = _currentHeight;
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, 20f * dt);

            float deltaH = _currentHeight - prevHeight;
            if (isGrounded)
                transform.position += Vector3.up * (deltaH * 0.5f);
        }

        private void CheckGround()
        {
            isSurfing = false;
            if (_ungroundTimer > 0f || velocity.y > 4.5f)
            {
                isGrounded = false;
                _groundPlatform = null;
                _groundNormal = Vector3.up;
                return;
            }

            GetCapsulePoints(transform.position, out Vector3 p1, out Vector3 p2);
            float checkDist = 0.09f;

            if (CastClosest(p1, p2, radius * 0.96f, Vector3.down, checkDist, out RaycastHit hit))
            {
                if (hit.normal.y >= 0.7f)
                {
                    isGrounded = true;
                    _groundNormal = hit.normal;
                    _groundPlatform = hit.collider.GetComponentInParent<MovingPlatform>();
                    DestructibleBridge bridge = hit.collider.GetComponent<DestructibleBridge>();
                    if (bridge != null) bridge.TriggerCrack();
                    return;
                }
                else if (hit.normal.y > 0.1f)
                {
                    // Steep surf ramp: remain airborne so gravity redirects down the slope
                    isSurfing = true;
                }
            }

            isGrounded = false;
            _groundPlatform = null;
            _groundNormal = Vector3.up;
        }

        private void GroundMove(Vector3 wishDir, float dt)
        {
            ApplyFriction(dt);

            float accelScale = ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.mapBuilder != null
                ? ArenaMatchManager.Instance.mapBuilder.groundAccelScale
                : 1f;

            float targetSpeed = (isCrouching ? crouchSpeed : maxGroundSpeed) * moveSpeedScale;
            Vector3 projectedWish = Vector3.ProjectOnPlane(wishDir, _groundNormal).normalized;
            Accelerate(projectedWish, targetSpeed, groundAccel * accelScale, dt);

            // Stick slightly to walkable ground slopes
            velocity = Vector3.ProjectOnPlane(velocity, _groundNormal);
            if (velocity.y > 0f && _groundNormal.y > 0.99f)
                velocity.y = 0f;
        }

        private void AirMove(Vector3 wishDir, float dt)
        {
            float gravScale = (ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.mapBuilder != null
                ? ArenaMatchManager.Instance.mapBuilder.gravityScale
                : 1f) * gravityScaleOverride;
            velocity.y -= gravity * gravScale * dt;

            // Classic Source / Quake air-strafe math:
            // Clamp wishspeed for dot-product check while accelerating toward full airAccel
            float wishSpeed = wishDir.magnitude * maxGroundSpeed * moveSpeedScale;
            float cappedSpeed = Mathf.Min(wishSpeed, airWishCap);

            if (cappedSpeed > 0.001f)
            {
                float currentSpeed = Vector3.Dot(velocity, wishDir);
                float addSpeed = cappedSpeed - currentSpeed;
                if (addSpeed > 0f)
                {
                    float accelSpeed = Mathf.Min(airAccel * wishSpeed * dt, addSpeed);
                    velocity += wishDir * accelSpeed;
                }
            }
        }

        private void ApplyFriction(float dt)
        {
            Vector3 horiz = new Vector3(velocity.x, 0f, velocity.z);
            float speed = horiz.magnitude;
            if (speed < 0.001f)
            {
                velocity.x = 0f;
                velocity.z = 0f;
                return;
            }

            float frictionScale = ArenaMatchManager.Instance != null && ArenaMatchManager.Instance.mapBuilder != null
                ? ArenaMatchManager.Instance.mapBuilder.groundFrictionScale
                : 1f;

            float control = speed < stopSpeed ? stopSpeed : speed;
            float drop = control * (groundFriction * frictionScale) * dt;
            float newSpeed = Mathf.Max(0f, speed - drop) / speed;

            velocity.x *= newSpeed;
            velocity.z *= newSpeed;
        }

        private void Accelerate(Vector3 wishDir, float wishSpeed, float accel, float dt)
        {
            float currentSpeed = Vector3.Dot(velocity, wishDir);
            float addSpeed = wishSpeed - currentSpeed;
            if (addSpeed <= 0f)
                return;

            float accelSpeed = Mathf.Min(accel * dt * wishSpeed, addSpeed);
            velocity += wishDir * accelSpeed;
        }

        private void SlideMove(float dt)
        {
            float timeLeft = dt;
            const int maxBumps = 4;
            const float skin = 0.015f;

            Vector3[] planes = new Vector3[5];
            int numPlanes = 0;

            for (int bump = 0; bump < maxBumps; bump++)
            {
                Vector3 move = velocity * timeLeft;
                float dist = move.magnitude;
                if (dist < 0.0001f)
                    break;

                Vector3 dir = move / dist;
                GetCapsulePoints(transform.position, out Vector3 p1, out Vector3 p2);

                if (!CastClosest(p1, p2, radius, dir, dist + skin, out RaycastHit hit))
                {
                    transform.position += move;
                    break;
                }

                float safeDist = Mathf.Max(0f, hit.distance - skin);
                if (safeDist <= 0.0001f)
                {
                    timeLeft *= 0.5f;
                }
                else
                {
                    float fraction = safeDist / (dist + skin);
                    transform.position += dir * safeDist;
                    timeLeft -= timeLeft * fraction;
                }

                // Try stepping up low ledges when grounded
                if (isGrounded && hit.normal.y < 0.7f && TryStepUp(dir * (dist - safeDist), skin))
                    continue;

                Vector3 normal = hit.normal;
                if (numPlanes < planes.Length)
                    planes[numPlanes++] = normal;

                velocity = ClipVelocity(velocity, normal, 1.001f);

                // Resolve crease between two planes
                if (numPlanes >= 2)
                {
                    for (int i = 0; i < numPlanes - 1; i++)
                    {
                        if (Vector3.Dot(velocity, planes[i]) < -0.001f)
                        {
                            Vector3 crease = Vector3.Cross(planes[i], normal).normalized;
                            if (crease.sqrMagnitude > 0.001f)
                            {
                                float d = Vector3.Dot(velocity, crease);
                                velocity = crease * d;
                            }
                            else
                            {
                                velocity = Vector3.zero;
                            }
                        }
                    }
                }
            }
        }

        private bool TryStepUp(Vector3 remainingHoriz, float skin)
        {
            Vector3 upStep = Vector3.up * stepHeight;
            GetCapsulePoints(transform.position, out Vector3 p1, out Vector3 p2);
            float upDist = stepHeight;
            if (CastClosest(p1, p2, radius, Vector3.up, stepHeight + skin, out RaycastHit upHit))
                upDist = Mathf.Max(0f, upHit.distance - skin);

            if (upDist < 0.08f)
                return false;

            Vector3 elevated = transform.position + Vector3.up * upDist;
            Vector3 flat = new Vector3(remainingHoriz.x, 0f, remainingHoriz.z);
            float flatDist = flat.magnitude;
            if (flatDist < 0.001f)
                return false;

            GetCapsulePoints(elevated, out Vector3 ep1, out Vector3 ep2);
            if (CastClosest(ep1, ep2, radius, flat / flatDist, flatDist + skin, out RaycastHit fwdHit))
            {
                if (fwdHit.distance <= skin + 0.01f)
                    return false;
                elevated += (flat / flatDist) * Mathf.Max(0f, fwdHit.distance - skin);
            }
            else
            {
                elevated += flat;
            }

            GetCapsulePoints(elevated, out Vector3 dp1, out Vector3 dp2);
            if (CastClosest(dp1, dp2, radius, Vector3.down, upDist + skin, out RaycastHit downHit))
            {
                if (downHit.normal.y < 0.7f)
                    return false;
                transform.position = elevated + Vector3.down * Mathf.Max(0f, downHit.distance - skin);
                return true;
            }

            return false;
        }

        private static Vector3 ClipVelocity(Vector3 vel, Vector3 normal, float overbounce)
        {
            float backoff = Vector3.Dot(vel, normal);
            if (backoff < 0f)
                backoff *= overbounce;
            else
                backoff /= overbounce;

            Vector3 change = normal * backoff;
            Vector3 res = vel - change;
            if (Mathf.Abs(res.x) < 0.0005f) res.x = 0f;
            if (Mathf.Abs(res.y) < 0.0005f) res.y = 0f;
            if (Mathf.Abs(res.z) < 0.0005f) res.z = 0f;
            return res;
        }

        private void ResolveOverlaps()
        {
            GetCapsulePoints(transform.position, out Vector3 p1, out Vector3 p2);
            Collider[] hits = Physics.OverlapCapsule(p1, p2, radius, ~0, QueryTriggerInteraction.Ignore);
            CapsuleCollider tempCapsule = GetComponent<CapsuleCollider>();
            if (tempCapsule == null)
                return;

            tempCapsule.height = _currentHeight;
            tempCapsule.radius = radius;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider other = hits[i];
                if (IsOwnCollider(other))
                    continue;

                if (Physics.ComputePenetration(
                    tempCapsule, transform.position, Quaternion.identity,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 dir, out float dist))
                {
                    transform.position += dir * (dist + 0.002f);
                    if (Vector3.Dot(velocity, dir) < 0f)
                        velocity = ClipVelocity(velocity, dir, 1.0f);
                }
            }
        }

        private void CheckTriggerInteractions()
        {
            GetCapsulePoints(transform.position, out Vector3 p1, out Vector3 p2);
            Collider[] overlaps = Physics.OverlapCapsule(p1, p2, radius + 0.12f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider col = overlaps[i];
                if (!col.isTrigger || IsOwnCollider(col))
                    continue;

                JumpPad pad = col.GetComponentInParent<JumpPad>();
                if (pad != null)
                {
                    pad.TriggerForPlayer(this);
                    continue;
                }

                ArenaTeleporter portal = col.GetComponentInParent<ArenaTeleporter>();
                if (portal != null)
                {
                    portal.TryTeleportPlayer(this);
                    continue;
                }

                UpdraftVent vent = col.GetComponentInParent<UpdraftVent>();
                if (vent != null)
                {
                    vent.ApplyToPlayer(this, Mathf.Min(Time.deltaTime, 0.05f));
                    continue;
                }

                ArenaSwitch sw = col.GetComponentInParent<ArenaSwitch>();
                if (sw != null)
                {
                    sw.TriggerSwitch();
                    continue;
                }

                if (_health != null)
                {
                    SwitchableLaserGate gate = col.GetComponentInParent<SwitchableLaserGate>();
                    if (gate != null)
                    {
                        gate.HitPlayer(_health, transform.position);
                        continue;
                    }

                    PickupItem item = col.GetComponentInParent<PickupItem>();
                    if (item != null)
                    {
                        item.TryCollect(_health);
                        continue;
                    }

                    VoidHazard hazard = col.GetComponentInParent<VoidHazard>();
                    if (hazard != null)
                        hazard.Eliminate(_health);
                }
            }
        }

        private bool TryWallKick()
        {
            Vector3[] probeDirs =
            {
                transform.right, -transform.right, transform.forward, -transform.forward,
                (transform.forward + transform.right).normalized,
                (transform.forward - transform.right).normalized
            };

            Vector3 bestNormal = Vector3.zero;
            float bestDist = float.MaxValue;
            bool isWallKickStrip = false;

            for (int i = 0; i < probeDirs.Length; i++)
            {
                if (Physics.Raycast(transform.position, probeDirs[i], out RaycastHit hit, radius + 0.55f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (IsOwnCollider(hit.collider)) continue;
                    if (Mathf.Abs(hit.normal.y) > 0.30f) continue;

                    bool strip = hit.collider.gameObject.name.Contains("WallKick");
                    if (strip || (!isWallKickStrip && hit.distance < bestDist))
                    {
                        bestDist = hit.distance;
                        bestNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                        isWallKickStrip = strip;
                    }
                }
            }

            if (bestNormal.sqrMagnitude < 0.01f)
                return false;

            float kickOut = isWallKickStrip ? 13.5f : 10.2f;
            float kickUp = isWallKickStrip ? 10.6f : 9.0f;
            velocity.y = Mathf.Max(velocity.y * 0.25f, kickUp);
            velocity += bestNormal * kickOut;
            _wallKickCooldown = 0.42f;
            _ungroundTimer = 0.12f;
            wallKickToastTimer = 0.65f;
            ProceduralRetroAudio.PlayWallKick();
            return true;
        }

        private bool CastClosest(Vector3 p1, Vector3 p2, float castRadius, Vector3 dir, float distance, out RaycastHit closest)
        {
            RaycastHit[] hits = Physics.CapsuleCastAll(p1, p2, castRadius, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            float minDist = float.MaxValue;
            closest = default;

            for (int i = 0; i < hits.Length; i++)
            {
                if (IsOwnCollider(hits[i].collider))
                    continue;
                if (hits[i].distance < minDist)
                {
                    minDist = hits[i].distance;
                    closest = hits[i];
                    found = true;
                }
            }

            return found;
        }

        private bool CheckCapsuleBlocked(Vector3 p1, Vector3 p2, float checkRadius)
        {
            Collider[] hits = Physics.OverlapCapsule(p1, p2, checkRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (!IsOwnCollider(hits[i]))
                    return true;
            }
            return false;
        }

        private void GetCapsulePoints(Vector3 center, out Vector3 bottomSphere, out Vector3 topSphere)
        {
            float half = Mathf.Max(0.01f, _currentHeight * 0.5f - radius);
            bottomSphere = center - Vector3.up * half;
            topSphere = center + Vector3.up * half;
        }
    }
}
