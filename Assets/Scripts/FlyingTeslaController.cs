using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// GTA-style driving + smooth dual-raycast ramp climbing + SpaceX Vertical Thruster Propulsion
    /// + 360° Barrel Roll / Dodge system across 3 vertical city floors.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed partial class FlyingTeslaController : MonoBehaviour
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
            if (InputEnabled && CurrentSpeedKmh > 10f) GameSettingsAndPR.RecordTopSpeed(CurrentSpeedKmh);
            if (_audio != null) _audio.UpdateEngineAudio(v.magnitude / turboDriveSpeed, IsBoosting || IsThrusting);
            if (IsGrounded && v.magnitude > 2f) _lastSafePos = transform.position;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            TickTimers(dt);
            if (!InputEnabled)
            {
                _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, dt * 5f);
                IsThrusting = false;
                _groundSlopePitch = 0f;
                return;
            }

            UpdateBoostEnergy(dt);
            Vector3 pos = _rb.position;
            SampleGroundSurface(pos, out bool hasSurface, out float groundY, out float targetSlopePitch);
            UpdateVerticalPhysics(dt, ref pos, hasSurface, groundY, targetSlopePitch);
            UpdateHorizontalDriving(dt, ref pos);
        }

        private void TickTimers(float dt)
        {
            if (_ringBoostTimer > 0f) _ringBoostTimer -= dt;
            if (_impactLockTimer > 0f) _impactLockTimer -= dt;
            if (_rollCooldownTimer > 0f) _rollCooldownTimer -= dt;
            if (_barrelRollTimer > 0f) _barrelRollTimer = Mathf.Max(0f, _barrelRollTimer - dt);
        }

        private void UpdateBoostEnergy(float dt)
        {
            bool wantsBoost = (_boostHeld && BoostEnergy > 2f) || _ringBoostTimer > 0f;
            IsBoosting = wantsBoost && (_throttleIn >= -0.1f);
            if (_boostHeld && _ringBoostTimer <= 0f && IsBoosting)
                BoostEnergy = Mathf.Max(0f, BoostEnergy - boostDrainPerSec * dt);
            else if (!_boostHeld)
                BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + boostRegenPerSec * dt);
        }

        private void SampleGroundSurface(Vector3 pos, out bool hasSurface, out float groundY, out float targetSlopePitch)
        {
            Vector3 fwdFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            bool hitFront = Physics.Raycast(pos + fwdFlat * 1.55f + Vector3.up * 1.65f, Vector3.down, out RaycastHit fHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);
            bool hitRear  = Physics.Raycast(pos - fwdFlat * 1.55f + Vector3.up * 1.65f, Vector3.down, out RaycastHit rHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);
            bool hitMid   = Physics.Raycast(pos + Vector3.up * 1.65f, Vector3.down, out RaycastHit mHit, 3.1f, _groundMask, QueryTriggerInteraction.Ignore);

            groundY = 0f;
            targetSlopePitch = 0f;
            hasSurface = hitFront || hitRear || hitMid;
            if (!hasSurface) return;

            if (hitFront && hitRear)
            {
                groundY = (fHit.point.y + rHit.point.y) * 0.5f;
                if (hitMid) groundY = Mathf.Max(groundY, mHit.point.y * 0.5f + groundY * 0.5f);
                targetSlopePitch = Mathf.Clamp(-Mathf.Atan2(fHit.point.y - rHit.point.y, 3.1f) * Mathf.Rad2Deg, -32f, 32f);
                return;
            }
            groundY = hitMid ? mHit.point.y : (hitFront ? fHit.point.y : rHit.point.y);
        }

        private void UpdateVerticalPhysics(float dt, ref Vector3 pos, bool hasSurface, float groundY, float targetSlopePitch)
        {
            IsThrusting = _thrustHeld && ThrusterFuel > 0.02f;
            if (IsThrusting)
            {
                ThrusterFuel = Mathf.Max(0f, ThrusterFuel - dt);
                if (_verticalVel < 7f && IsGrounded) _verticalVel = 10f;
                _verticalVel = Mathf.Min(_verticalVel + (thrusterUpAccel - roadGravity) * dt, maxUpSpeed);
                IsGrounded = false;
                _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, 0f, 1f - Mathf.Exp(-6f * dt));
                _wasGrounded = false;
                return;
            }

            float heightAboveSurface = pos.y - groundY;
            bool nearSurface = hasSurface && heightAboveSurface <= 0.72f && heightAboveSurface >= -1.25f && _verticalVel <= 11f;
            if (nearSurface)
                SnapToSurface(dt, ref pos, groundY, targetSlopePitch);
            else
                ApplyAirborneGravity(dt, ref pos);

            if (IsGrounded) ThrusterFuel = Mathf.Min(maxThrusterFuel, ThrusterFuel + thrusterRechargePerSec * dt);
            _wasGrounded = IsGrounded;
        }

        private void SnapToSurface(float dt, ref Vector3 pos, float groundY, float targetSlopePitch)
        {
            if (!_wasGrounded && _verticalVel < -14f && _cam != null)
                _cam.AddShake(Mathf.Clamp01(-_verticalVel / 45f) * 0.30f);

            IsGrounded = true;
            _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, targetSlopePitch, 1f - Mathf.Exp(-14f * dt));
            float slopeUpVel = (targetSlopePitch < -1f && _currentForwardSpeed > 2f)
                ? _currentForwardSpeed * Mathf.Sin(-targetSlopePitch * Mathf.Deg2Rad)
                : 0f;
            _verticalVel = Mathf.Max(0f, slopeUpVel);
            pos.y = Mathf.Lerp(pos.y, groundY + 0.03f, 1f - Mathf.Exp(-28f * dt));
            _rb.position = pos;
        }

        private void ApplyAirborneGravity(float dt, ref Vector3 pos)
        {
            IsGrounded = false;
            _groundSlopePitch = Mathf.Lerp(_groundSlopePitch, 0f, 1f - Mathf.Exp(-4f * dt));
            _verticalVel -= (roadGravity + (_diveHeld ? extraDownAccel : 0f)) * dt;
            if (pos.y > 0.04f || _verticalVel >= 0f) return;

            pos.y = 0.04f;
            _verticalVel = 0f;
            IsGrounded = true;
            _rb.position = pos;
        }

        private void UpdateHorizontalDriving(float dt, ref Vector3 pos)
        {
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

            float targetSpeed = _throttleIn > 0.05f ? _throttleIn * topFwd : (_throttleIn < -0.05f ? _throttleIn * reverseSpeed : 0f);
            if (_ringBoostTimer > 0f && _throttleIn >= 0f) targetSpeed = Mathf.Max(targetSpeed, topFwd);

            float accelRate = IsGrounded
                ? ((Mathf.Abs(targetSpeed) > Mathf.Abs(_currentForwardSpeed)) ? 3.5f : (_throttleIn < -0.05f ? 5.2f : 2.1f))
                : ((_throttleIn > 0.05f || IsBoosting) ? 1.8f : 0.40f);
            if (_impactLockTimer > 0f) accelRate = 1.5f;

            Vector3 nextHoriz = (IsGrounded || _throttleIn > 0.05f || IsBoosting || _ringBoostTimer > 0f)
                ? Vector3.Lerp(horizVel, transform.forward * targetSpeed, 1f - Mathf.Exp(-accelRate * dt))
                : Vector3.Lerp(horizVel, Vector3.zero, 1f - Mathf.Exp(-0.32f * dt));

            if (pos.y > 105f && _verticalVel > 0f) _verticalVel = 0f;
            Vector3 nextVel = new Vector3(nextHoriz.x, _verticalVel, nextHoriz.z);
            ApplyCityBounds(ref pos, ref nextVel);
            _rb.linearVelocity = nextVel;
        }

        private static void ApplyCityBounds(ref Vector3 pos, ref Vector3 nextVel)
        {
            if (Mathf.Abs(pos.x) > 1160f) nextVel.x = -Mathf.Sign(pos.x) * 28f;
            if (Mathf.Abs(pos.z) > 1160f) nextVel.z = -Mathf.Sign(pos.z) * 28f;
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
            if (normal.y > 0.45f) { if (_verticalVel < 0f) _verticalVel = 0f; return; }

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
