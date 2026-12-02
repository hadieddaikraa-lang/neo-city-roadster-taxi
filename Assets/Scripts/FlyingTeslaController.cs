using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonKouba
{
    /// <summary>
    /// GTA-style driving + smooth dual-raycast ramp climbing + SpaceX Vertical Thruster Propulsion
    /// + 360° Barrel Roll / Dodge system across 3 vertical city floors.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class FlyingTeslaController : MonoBehaviour
    {
        [Header("GTA Driving Physics")]
        public float maxDriveSpeed = 58f;
        public float turboDriveSpeed = 104f;
        public float reverseSpeed = 24f;
        public float driveTurnSpeedDeg = 115f;
        public float airTurnSpeedDeg = 88f;
        public float roadGravity = 32f;

        [Header("SpaceX Vertical Thruster Propulsion")]
        public float maxThrusterFuel = 2.25f;
        public float thrusterRechargePerSec = 1.75f;
        public float thrusterUpAccel = 74f;
        public float maxUpSpeed = 33f;
        public float extraDownAccel = 22f;

        [Header("SpaceX Horizontal Boost")]
        public float maxBoostEnergy = 100f;
        public float boostDrainPerSec = 26f;
        public float boostRegenPerSec = 18f;

        [Header("Rolling / Dodge System")]
        public float rollCooldown = 0.65f;
        public float barrelRollDuration = 0.42f;
        public float airRollDodgeSpeed = 21f;
        public float groundFlickDodgeSpeed = 13.5f;

        [Header("Visual Rig References")]
        public Transform visualModel;
        public Transform[] wheels;
        public Transform[] hoverJets;
        public Transform[] boostFlames;
        public TrailRenderer[] wingTrails;

        public float BoostEnergy { get; private set; }
        public float BoostNormalized => BoostEnergy / Mathf.Max(1f, maxBoostEnergy);
        public float ThrusterFuel { get; private set; }
        public float ThrusterFuelNormalized => ThrusterFuel / Mathf.Max(0.1f, maxThrusterFuel);
        public float BarrelRollCooldownNormalized => 1f - Mathf.Clamp01(_rollCooldownTimer / Mathf.Max(0.05f, rollCooldown));
        public bool IsBoosting { get; private set; }
        public bool IsThrusting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsBarrelRolling => _barrelRollTimer > 0f;
        public bool LastInputWasGamepad { get; private set; }
        public float CurrentSpeedKmh { get; private set; }
        public bool InputEnabled { get; set; } = true;

        private Rigidbody _rb;
        private float _yawDeg;
        private float _currentForwardSpeed;
        private float _verticalVel;
        private float _groundSlopePitch;
        private float _visualRoll;
        private float _visualPitch;
        private float _wheelSpinAngle;
        private float _ringBoostTimer;
        private float _impactLockTimer;
        private float _rollCooldownTimer;
        private float _barrelRollTimer;
        private float _barrelRollDir;
        private float _groundFlickAngle;
        private int _groundMask;
        private Vector3 _lastSafePos;
        private DynamicFlightCamera _cam;
        private ProceduralAudioManager _audio;
        private TaxiMissionManager _missions;
        private TaxiHUD _hud;

        private float _throttleIn;
        private float _steerIn;
        private bool _thrustHeld;
        private bool _diveHeld;
        private bool _boostHeld;
        private bool _wasGrounded = true;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.linearDamping = 0.35f;
            _rb.angularDamping = 6f;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            // Raise collider bottom to 0.50m above wheel contact so front bumper NEVER snags ramp lips
            var box = GetComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.92f, 0f);
            box.size = new Vector3(2.05f, 0.85f, 4.30f);

            gameObject.layer = 2;
            _groundMask = ~(1 << 2);

            BoostEnergy = maxBoostEnergy;
            ThrusterFuel = maxThrusterFuel;
            _yawDeg = transform.eulerAngles.y;
            _lastSafePos = transform.position;
        }

        private void Start()
        {
            _cam = FindAnyObjectByType<DynamicFlightCamera>();
            _audio = FindAnyObjectByType<ProceduralAudioManager>();
            _missions = FindAnyObjectByType<TaxiMissionManager>();
            _hud = FindAnyObjectByType<TaxiHUD>();
        }

        private void Update()
        {
            ReadInputs();
            UpdateVisuals(Time.deltaTime);

            Vector3 v = _rb.linearVelocity;
            CurrentSpeedKmh = v.magnitude * 3.6f;
            if (InputEnabled && CurrentSpeedKmh > 10f)
                GameSettingsAndPR.RecordTopSpeed(CurrentSpeedKmh);

            if (_audio != null)
                _audio.UpdateEngineAudio(v.magnitude / turboDriveSpeed, IsBoosting || IsThrusting);

            if (IsGrounded && v.magnitude > 2f)
                _lastSafePos = transform.position;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (_ringBoostTimer > 0f) _ringBoostTimer -= dt;
            if (_impactLockTimer > 0f) _impactLockTimer -= dt;
            if (_rollCooldownTimer > 0f) _rollCooldownTimer -= dt;
            if (_barrelRollTimer > 0f) _barrelRollTimer = Mathf.Max(0f, _barrelRollTimer - dt);

            if (!InputEnabled)
            {
                _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, dt * 5f);
                IsThrusting = false;
                _groundSlopePitch = 0f;
                return;
            }

            bool wantsBoost = (_boostHeld && BoostEnergy > 2f) || _ringBoostTimer > 0f;
            IsBoosting = wantsBoost && (_throttleIn >= -0.1f);
            if (_boostHeld && _ringBoostTimer <= 0f && IsBoosting)
                BoostEnergy = Mathf.Max(0f, BoostEnergy - boostDrainPerSec * dt);
            else if (!_boostHeld)
                BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + boostRegenPerSec * dt);

            // Dual front + rear axle raycasts so climbing ramps is silky smooth at all speeds
            Vector3 pos = _rb.position;
            Vector3 fwdFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 frontOrigin = pos + fwdFlat * 1.55f + Vector3.up * 1.65f;
            Vector3 rearOrigin  = pos - fwdFlat * 1.55f + Vector3.up * 1.65f;
            Vector3 midOrigin   = pos + Vector3.up * 1.65f;

            bool hitFront = Physics.Raycast(frontOrigin, Vector3.down, out RaycastHit fHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);
            bool hitRear  = Physics.Raycast(rearOrigin,  Vector3.down, out RaycastHit rHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);
            bool hitMid   = Physics.Raycast(midOrigin,   Vector3.down, out RaycastHit mHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);

            float groundY = 0f;
            bool hasSurface = false;
            float targetSlopePitch = 0f;

            if (hitFront && hitRear)
            {
                hasSurface = true;
                groundY = (fHit.point.y + rHit.point.y) * 0.5f;
                if (hitMid) groundY = Mathf.Max(groundY, mHit.point.y * 0.5f + groundY * 0.5f);
                float dy = fHit.point.y - rHit.point.y;
                targetSlopePitch = Mathf.Clamp(-Mathf.Atan2(dy, 3.1f) * Mathf.Rad2Deg, -32f, 32f);
            }
            else if (hitFront || hitRear || hitMid)
            {
                hasSurface = true;
                if (hitMid) groundY = mHit.point.y;
                else if (hitFront) groundY = fHit.point.y;
                else groundY = rHit.point.y;
            }

            // Vertical SpaceX Thruster Propulsion (burst only, gravity always active!)
            IsThrusting = _thrustHeld && ThrusterFuel > 0.02f;
            if (IsThrusting)
            {
                ThrusterFuel = Mathf.Max(0f, ThrusterFuel - dt);
                if (_verticalVel < 7f && IsGrounded)
                    _verticalVel = 10f;
                _verticalVel += (thrusterUpAccel - roadGravity) * dt;
                _verticalVel = Mathf.Min(_verticalVel, maxUpSpeed);
                IsGrounded = false;
                _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, 0f, 1f - Mathf.Exp(-6f * dt));
            }
            else
            {
                float heightAboveSurface = pos.y - groundY;
                bool nearSurface = hasSurface && heightAboveSurface <= 0.72f && heightAboveSurface >= -1.25f && _verticalVel <= 11f;

                if (nearSurface)
                {
                    if (!_wasGrounded && _verticalVel < -14f && _cam != null)
                        _cam.AddShake(Mathf.Clamp01(-_verticalVel / 45f) * 0.30f);

                    IsGrounded = true;
                    _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, targetSlopePitch, 1f - Mathf.Exp(-14f * dt));

                    // Match upward ramp slope velocity so launching off a stunt ramp sends the car flying naturally!
                    float slopeUpVel = 0f;
                    if (targetSlopePitch < -1f && _currentForwardSpeed > 2f)
                        slopeUpVel = _currentForwardSpeed * Mathf.Sin(-targetSlopePitch * Mathf.Deg2Rad);

                    _verticalVel = Mathf.Max(0f, slopeUpVel);
                    pos.y = Mathf.Lerp(pos.y, groundY + 0.03f, 1f - Mathf.Exp(-28f * dt));
                    _rb.position = pos;
                }
                else
                {
                    IsGrounded = false;
                    _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, 0f, 1f - Mathf.Exp(-4f * dt));
                    float downAccel = roadGravity + (_diveHeld ? extraDownAccel : 0f);
                    _verticalVel -= downAccel * dt;
                    if (pos.y <= 0.04f && _verticalVel < 0f)
                    {
                        pos.y = 0.04f;
                        _verticalVel = 0f;
                        IsGrounded = true;
                        _rb.position = pos;
                    }
                }
            }

            if (IsGrounded && !IsThrusting)
                ThrusterFuel = Mathf.Min(maxThrusterFuel, ThrusterFuel + thrusterRechargePerSec * dt);

            _wasGrounded = IsGrounded;

            // Horizontal Steering & Acceleration
            Vector3 currentVel = _rb.linearVelocity;
            Vector3 horizVel = new Vector3(currentVel.x, 0f, currentVel.z);
            _currentForwardSpeed = Vector3.Dot(horizVel, transform.forward);

            float steerRate = IsGrounded ? driveTurnSpeedDeg : airTurnSpeedDeg;
            float steerWeight = IsGrounded ? Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(Mathf.Abs(_currentForwardSpeed) / 14f)) : 0.85f;
            float reverseSign = (_currentForwardSpeed < -1.5f && IsGrounded) ? -1f : 1f;
            _yawDeg += _steerIn * steerRate * steerWeight * reverseSign * dt;
            transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);

            float topFwd = IsBoosting ? turboDriveSpeed : maxDriveSpeed;
            if (_ringBoostTimer > 0f) topFwd = Mathf.Max(topFwd, turboDriveSpeed * 1.18f);

            float targetSpeed = 0f;
            if (_throttleIn > 0.05f)
                targetSpeed = _throttleIn * topFwd;
            else if (_throttleIn < -0.05f)
                targetSpeed = _throttleIn * reverseSpeed;

            if (_ringBoostTimer > 0f && _throttleIn >= 0f)
                targetSpeed = Mathf.Max(targetSpeed, topFwd);

            float accelRate;
            if (IsGrounded)
                accelRate = (Mathf.Abs(targetSpeed) > Mathf.Abs(_currentForwardSpeed)) ? 3.5f : (_throttleIn < -0.05f ? 5.2f : 2.1f);
            else
                accelRate = (_throttleIn > 0.05f || IsBoosting) ? 1.8f : 0.40f;

            if (_impactLockTimer > 0f) accelRate = 1.5f;

            Vector3 desiredHoriz = transform.forward * targetSpeed;
            Vector3 nextHoriz = (IsGrounded || _throttleIn > 0.05f || IsBoosting || _ringBoostTimer > 0f)
                ? Vector3.Lerp(horizVel, desiredHoriz, 1f - Mathf.Exp(-accelRate * dt))
                : Vector3.Lerp(horizVel, Vector3.zero, 1f - Mathf.Exp(-0.32f * dt));

            if (pos.y > 105f && _verticalVel > 0f)
                _verticalVel = 0f;

            Vector3 nextVel = new Vector3(nextHoriz.x, _verticalVel, nextHoriz.z);
            ApplyCityBounds(ref pos, ref nextVel);
            _rb.linearVelocity = nextVel;
        }

        private void ApplyCityBounds(ref Vector3 pos, ref Vector3 nextVel)
        {
            if (Mathf.Abs(pos.x) > 1160f)
                nextVel.x = -Mathf.Sign(pos.x) * 28f;
            if (Mathf.Abs(pos.z) > 1160f)
                nextVel.z = -Mathf.Sign(pos.z) * 28f;
        }

        private void ReadInputs()
        {
            if (!InputEnabled)
            {
                _throttleIn = 0f;
                _steerIn = 0f;
                _thrustHeld = false;
                _diveHeld = false;
                _boostHeld = false;
                return;
            }

            float fwd = 0f;
            float steer = 0f;
            bool thrust = false;
            bool dive = false;
            bool boost = false;
            int rollRequested = 0;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    { fwd += 1f; LastInputWasGamepad = false; }
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  { fwd -= 1f; LastInputWasGamepad = false; }
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { steer += 1f; LastInputWasGamepad = false; }
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  { steer -= 1f; LastInputWasGamepad = false; }

                if (kb.spaceKey.isPressed) { thrust = true; LastInputWasGamepad = false; }
                if (kb.leftCtrlKey.isPressed || kb.cKey.isPressed) { dive = true; LastInputWasGamepad = false; }
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) { boost = true; LastInputWasGamepad = false; }

                if (kb.qKey.wasPressedThisFrame) { rollRequested = -1; LastInputWasGamepad = false; }
                if (kb.eKey.wasPressedThisFrame) { rollRequested =  1; LastInputWasGamepad = false; }

                if (kb.rKey.wasPressedThisFrame)
                    ResetToSafePosition();
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 stick = gp.leftStick.ReadValue();
                if (Mathf.Abs(stick.x) > 0.14f) { steer = Mathf.Clamp(steer + stick.x, -1f, 1f); LastInputWasGamepad = true; }
                if (Mathf.Abs(stick.y) > 0.14f) { fwd = Mathf.Clamp(fwd + stick.y, -1f, 1f); LastInputWasGamepad = true; }

                float rt = gp.rightTrigger.ReadValue();
                float lt = gp.leftTrigger.ReadValue();
                if (rt > 0.12f) { fwd = Mathf.Max(fwd, rt); LastInputWasGamepad = true; }
                if (lt > 0.12f) { fwd = Mathf.Min(fwd, -lt); LastInputWasGamepad = true; }

                if (gp.buttonSouth.isPressed) { thrust = true; LastInputWasGamepad = true; }
                if (gp.buttonEast.isPressed)  { dive = true; LastInputWasGamepad = true; }
                if (gp.buttonWest.isPressed || gp.leftStickButton.isPressed) { boost = true; LastInputWasGamepad = true; }

                if (gp.leftShoulder.wasPressedThisFrame)  { rollRequested = -1; LastInputWasGamepad = true; }
                if (gp.rightShoulder.wasPressedThisFrame) { rollRequested =  1; LastInputWasGamepad = true; }
            }

            _throttleIn = Mathf.Clamp(fwd, -1f, 1f);
            _steerIn = Mathf.Clamp(steer, -1f, 1f);
            _thrustHeld = thrust;
            _diveHeld = dive;
            _boostHeld = boost;

            if (rollRequested != 0 && _rollCooldownTimer <= 0f)
                TriggerRoll(rollRequested);
        }

        private void TriggerRoll(int dir)
        {
            _rollCooldownTimer = rollCooldown;
            if (_audio != null) _audio.PlayBarrelRoll();

            if (!IsGrounded)
            {
                _barrelRollTimer = barrelRollDuration;
                _barrelRollDir = -dir;
                _rb.linearVelocity += transform.right * (dir * airRollDodgeSpeed);
                GameSettingsAndPR.IncrementBarrelRolls();
                if (_missions != null && _missions.ShiftActive)
                    _missions.AwardBonusCredits(75);
                if (_hud != null)
                    _hud.ShowToast("BARREL ROLL ! +75 CR", new Color(0.95f, 0.45f, 1f));
            }
            else
            {
                _groundFlickAngle = -dir * 18f;
                _rb.linearVelocity += transform.right * (dir * groundFlickDodgeSpeed);
            }
        }

        private void UpdateVisuals(float dt)
        {
            if (visualModel != null)
            {
                float targetRoll = -_steerIn * (IsGrounded ? 5.5f : 14f) * Mathf.Clamp01(_rb.linearVelocity.magnitude / 28f);
                _groundFlickAngle = Mathf.Lerp(_groundFlickAngle, 0f, 1f - Mathf.Exp(-12f * dt));
                targetRoll += _groundFlickAngle;

                float barrelAngle = 0f;
                if (_barrelRollTimer > 0f)
                {
                    float t = 1f - (_barrelRollTimer / barrelRollDuration);
                    float eased = t * t * (3f - 2f * t);
                    barrelAngle = _barrelRollDir * 360f * eased;
                }

                float targetPitch = IsGrounded
                    ? (_groundSlopePitch - _throttleIn * 2.0f)
                    : Mathf.Clamp(-_verticalVel * 0.65f, -18f, 16f);
                _visualRoll = Mathf.Lerp(_visualRoll, targetRoll, 1f - Mathf.Exp(-12f * dt));
                _visualPitch = Mathf.Lerp(_visualPitch, targetPitch, 1f - Mathf.Exp(-12f * dt));

                visualModel.localPosition = Vector3.zero;
                visualModel.localRotation = Quaternion.Euler(_visualPitch, 0f, _visualRoll + barrelAngle);
            }

            if (wheels != null)
            {
                float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
                _wheelSpinAngle = (_wheelSpinAngle + fwdSpeed * 165f * dt) % 360f;
                float frontSteer = IsGrounded ? _steerIn * 22f : _steerIn * 10f;
                for (int i = 0; i < wheels.Length; i++)
                {
                    if (wheels[i] == null) continue;
                    float ySteer = (i < 2) ? frontSteer : 0f;
                    wheels[i].localRotation = Quaternion.Euler(_wheelSpinAngle, ySteer, 0f);
                }
            }

            if (hoverJets != null)
            {
                Vector3 jetScale = Vector3.zero;
                if (IsThrusting)
                {
                    float pulse = 0.95f + Mathf.Sin(Time.time * 48f) * 0.18f;
                    jetScale = new Vector3(1.1f, pulse * 1.35f, 1.1f);
                }
                for (int i = 0; i < hoverJets.Length; i++)
                {
                    if (hoverJets[i] != null)
                        hoverJets[i].localScale = jetScale;
                }
            }

            if (boostFlames != null)
            {
                Vector3 flameScale = IsBoosting ? Vector3.one : Vector3.zero;
                for (int i = 0; i < boostFlames.Length; i++)
                {
                    if (boostFlames[i] != null)
                        boostFlames[i].localScale = flameScale;
                }
            }

            if (wingTrails != null)
            {
                for (int i = 0; i < wingTrails.Length; i++)
                {
                    if (wingTrails[i] != null)
                        wingTrails[i].emitting = IsBoosting || IsThrusting || IsBarrelRolling;
                }
            }
        }

        public void ApplyBoostRingImpulse(Vector3 forwardDir)
        {
            _ringBoostTimer = 1.65f;
            BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + 45f);
            ThrusterFuel = Mathf.Min(maxThrusterFuel, ThrusterFuel + 0.9f);
            Vector3 push = forwardDir.sqrMagnitude > 0.1f ? forwardDir.normalized : transform.forward;
            _rb.linearVelocity = push * turboDriveSpeed + Vector3.up * _verticalVel;
            if (_cam != null) _cam.AddShake(0.35f);
            if (_audio != null) _audio.PlayBoostRing();
        }

        public void ApplyObstacleBounce(Vector3 pushDir, float strength = 30f)
        {
            _impactLockTimer = 0.25f;
            Vector3 dir = pushDir.sqrMagnitude > 0.01f ? pushDir.normalized : -transform.forward;
            _rb.linearVelocity = dir * strength + Vector3.up * 4f;
            _verticalVel = Mathf.Max(_verticalVel, 4f);
            if (_cam != null) _cam.AddShake(0.55f);
            if (_audio != null) _audio.PlayImpact();
            if (_missions != null) _missions.NotifyPlayerImpact();
        }

        public void ResetToSafePosition()
        {
            _rb.linearVelocity = Vector3.zero;
            _verticalVel = 0f;
            _barrelRollTimer = 0f;
            Vector3 safe = _lastSafePos + Vector3.up * 2.5f;
            _rb.position = safe;
            transform.position = safe;
        }

        public void ResetForNewShift(Vector3 spawnPos, float yawDeg)
        {
            _yawDeg = yawDeg;
            IsGrounded = true;
            IsThrusting = false;
            _wasGrounded = true;
            _verticalVel = 0f;
            _groundSlopePitch = 0f;
            _currentForwardSpeed = 0f;
            _barrelRollTimer = 0f;
            _rollCooldownTimer = 0f;
            _groundFlickAngle = 0f;
            _rb.linearVelocity = Vector3.zero;
            _rb.position = spawnPos;
            transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, yawDeg, 0f));
            BoostEnergy = maxBoostEnergy;
            ThrusterFuel = maxThrusterFuel;
            _ringBoostTimer = 0f;
            _impactLockTimer = 0f;
            _lastSafePos = spawnPos;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0) return;
            Vector3 normal = collision.GetContact(0).normal;
            // Ignore floors, roads, and ramp slopes cleanly
            if (normal.y > 0.45f)
            {
                if (_verticalVel < 0f) _verticalVel = 0f;
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < 14f) return;

            _impactLockTimer = 0.20f;
            _rb.linearVelocity = normal * Mathf.Clamp(impactSpeed * 0.45f, 14f, 34f) + Vector3.up * 2f;
            if (_cam != null) _cam.AddShake(Mathf.Clamp01(impactSpeed / 90f));
            if (_audio != null) _audio.PlayImpact();
            if (_missions != null && impactSpeed > 32f) _missions.NotifyPlayerImpact();
        }
    }
}
