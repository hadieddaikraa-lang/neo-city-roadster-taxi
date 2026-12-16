using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonKouba
{
    /// <summary>
    /// Full Keyboard + Mouse + Gamepad 360° orbit and 4-perspective flight camera,
    /// plus a live 3D Car Showroom cinematic orbit mode for the Main Menu.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DynamicFlightCamera : MonoBehaviour
    {
        public FlyingTeslaController target;
        public TaxiHUD hud;
        public float baseFov = 62f;
        public float boostFov = 84f;

        public bool IsShowroomMode { get; set; }

        private Camera _cam;
        private Rigidbody _targetRb;
        private Vector3 _smoothPos;
        private float _shakeAmount;
        private int _presetIndex;
        private float _orbitYawOffset;
        private float _orbitPitch = 15f;
        private float _zoomDistance = 10.5f;
        private float _timeSinceCamInput = 10f;
        private float _showroomAngle = 32f;
        private bool _manualCursorUnlock;

        private static readonly string[] PresetNames =
        {
            "VUE : POURSUITE LIBRE",
            "VUE : ACTION RAPPROCHÉE",
            "VUE : COCKPIT / CAPOT",
            "VUE : PANORAMA LARGE"
        };
        private static readonly float[] PresetDistances = { 10.5f, 6.8f, 0f, 19.0f };
        private static readonly float[] PresetPitches   = { 15.0f, 11.0f, 4.0f, 24.0f };

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.nearClipPlane = 0.35f;
            ApplyQualityAndSensitivity();
        }

        private void Start()
        {
            if (target == null) target = FindAnyObjectByType<FlyingTeslaController>();
            if (hud == null) hud = FindAnyObjectByType<TaxiHUD>();
            if (target != null)
            {
                _targetRb = target.GetComponent<Rigidbody>();
                _smoothPos = transform.position;
            }
            ApplyQualityAndSensitivity();
        }

        public void ApplyQualityAndSensitivity()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            int q = GameSettingsAndPR.QualityLevel;
            _cam.farClipPlane = q == 0 ? 1150f : (q == 1 ? 1650f : 2250f);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var gp = Gamepad.current;

            if (IsShowroomMode) { UpdateShowroomOrbit(mouse, gp); return; }
            HandleViewSwitch(kb, gp);

            bool gameplayActive = target != null && target.InputEnabled && Time.timeScale > 0.01f;
            UpdateCursorLock(mouse, gameplayActive);

            float invertSign = GameSettingsAndPR.InvertCameraY ? 1f : -1f;
            bool moved = HandleMouseOrbit(mouse, gameplayActive, invertSign) | HandleGamepadOrbit(gp, gameplayActive, invertSign);
            ClampAndRecenterOrbit(mouse, gameplayActive, moved);
        }

        private void UpdateShowroomOrbit(Mouse mouse, Gamepad gp)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
                _showroomAngle += mouse.delta.ReadValue().x * 0.25f;
            else if (gp != null && Mathf.Abs(gp.rightStick.ReadValue().x) > 0.1f)
                _showroomAngle += gp.rightStick.ReadValue().x * 90f * Time.deltaTime;
            else
                _showroomAngle += 16f * Time.deltaTime;
        }

        private void HandleViewSwitch(Keyboard kb, Gamepad gp)
        {
            bool switchView = (kb != null && kb.vKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);
            if (switchView)
            {
                _presetIndex = (_presetIndex + 1) % PresetNames.Length;
                _zoomDistance = PresetDistances[_presetIndex];
                _orbitPitch = PresetPitches[_presetIndex];
                _orbitYawOffset = 0f;
                if (hud != null) hud.ShowToast(PresetNames[_presetIndex], new Color(0.35f, 0.92f, 1f));
            }
            if (kb != null && kb.leftAltKey.wasPressedThisFrame) _manualCursorUnlock = !_manualCursorUnlock;
        }

        private void UpdateCursorLock(Mouse mouse, bool gameplayActive)
        {
            if (!gameplayActive || _manualCursorUnlock)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
#else
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
#endif
        }

        private bool HandleMouseOrbit(Mouse mouse, bool gameplayActive, float invertSign)
        {
            if (mouse == null || !gameplayActive) return false;
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && _presetIndex != 2)
                _zoomDistance = Mathf.Clamp(_zoomDistance - Mathf.Sign(scroll) * 1.4f, 5.2f, 28.0f);

            bool allow = Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed || mouse.leftButton.isPressed;
            Vector2 delta = allow ? mouse.delta.ReadValue() : Vector2.zero;
            if (delta.sqrMagnitude <= 0.05f) return false;

            float sens = GameSettingsAndPR.MouseSensitivity;
            _orbitYawOffset += delta.x * sens;
            _orbitPitch += delta.y * sens * invertSign;
            _timeSinceCamInput = 0f;
            return true;
        }

        private bool HandleGamepadOrbit(Gamepad gp, bool gameplayActive, float invertSign)
        {
            if (gp == null || !gameplayActive) return false;
            float dpadY = gp.dpad.up.isPressed ? 1f : (gp.dpad.down.isPressed ? -1f : 0f);
            if (Mathf.Abs(dpadY) > 0.1f && _presetIndex != 2)
                _zoomDistance = Mathf.Clamp(_zoomDistance - dpadY * 14f * Time.deltaTime, 5.2f, 28.0f);

            Vector2 rStick = gp.rightStick.ReadValue();
            if (rStick.sqrMagnitude <= 0.02f) return false;

            float gpSens = GameSettingsAndPR.GamepadSensitivity;
            _orbitYawOffset += rStick.x * gpSens * Time.deltaTime;
            _orbitPitch += rStick.y * gpSens * Time.deltaTime * invertSign;
            _timeSinceCamInput = 0f;
            return true;
        }

        private void ClampAndRecenterOrbit(Mouse mouse, bool gameplayActive, bool userMovingCam)
        {
            if (_presetIndex == 2)
            {
                _orbitYawOffset = Mathf.Clamp(_orbitYawOffset, -85f, 85f);
                _orbitPitch = Mathf.Clamp(_orbitPitch, -18f, 45f);
            }
            else
            {
                _orbitPitch = Mathf.Clamp(_orbitPitch, -12f, 65f);
            }
            bool holdingFreeInspect = (mouse != null && mouse.rightButton.isPressed) || userMovingCam;
            _timeSinceCamInput += Time.deltaTime;
            if (_timeSinceCamInput > 2.8f && !holdingFreeInspect && _presetIndex != 2 && target != null && gameplayActive)
            {
                _orbitYawOffset = Mathf.LerpAngle(_orbitYawOffset, 0f, 1f - Mathf.Exp(-1.8f * Time.deltaTime));
                _orbitPitch = Mathf.Lerp(_orbitPitch, PresetPitches[_presetIndex], 1f - Mathf.Exp(-1.5f * Time.deltaTime));
            }
            if (_shakeAmount > 0f) _shakeAmount = Mathf.Max(0f, _shakeAmount - Time.deltaTime * 2.4f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (IsShowroomMode) { ApplyShowroomFraming(dt); return; }

            float carYaw = target.transform.eulerAngles.y;
            if (_presetIndex == 2)
            {
                transform.position = target.transform.TransformPoint(new Vector3(0f, 1.42f, 0.35f));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(_orbitPitch, carYaw + _orbitYawOffset, 0f), 1f - Mathf.Exp(-22f * dt));
            }
            else
            {
                ApplyOrbitChaseFraming(dt, carYaw);
            }
            float speedNorm = _targetRb != null ? Mathf.Clamp01(_targetRb.linearVelocity.magnitude / target.turboDriveSpeed) : 0f;
            float targetFov = Mathf.Lerp(baseFov, boostFov, speedNorm) + (target.IsBoosting ? 4f : 0f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, 1f - Mathf.Exp(-6f * dt));
        }

        private void ApplyShowroomFraming(float dt)
        {
            float rad = _showroomAngle * Mathf.Deg2Rad;
            Vector3 desired = target.transform.position + new Vector3(Mathf.Sin(rad) * 6.4f, 1.85f, Mathf.Cos(rad) * 6.4f);
            _smoothPos = Vector3.Lerp(_smoothPos, desired, 1f - Mathf.Exp(-8f * dt));
            transform.position = _smoothPos;
            Vector3 lookAt = target.transform.position + Vector3.up * 0.72f + transform.right * -1.15f;
            transform.rotation = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 48f, 1f - Mathf.Exp(-6f * dt));
        }

        private void ApplyOrbitChaseFraming(float dt, float carYaw)
        {
            Quaternion orbitRot = Quaternion.Euler(_orbitPitch, carYaw + _orbitYawOffset, 0f);
            Vector3 pivot = target.transform.position + Vector3.up * 1.35f;
            Vector3 desiredPos = pivot - (orbitRot * Vector3.forward) * _zoomDistance;
            desiredPos.y = Mathf.Max(1.6f, desiredPos.y);
            _smoothPos = Vector3.Lerp(_smoothPos, desiredPos, 1f - Mathf.Exp(-16f * dt));

            Vector3 finalPos = _smoothPos;
            if (_shakeAmount > 0.001f)
                finalPos += new Vector3(Mathf.PerlinNoise(Time.time * 40f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 40f) - 0.5f, 0f) * (_shakeAmount * 1.35f);

            transform.position = finalPos;
            Quaternion desiredRot = Quaternion.LookRotation(pivot + (orbitRot * Vector3.forward) * 12f - finalPos, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-18f * dt));
        }

        public void AddShake(float amount) => _shakeAmount = Mathf.Clamp(_shakeAmount + amount, 0f, 1.2f);
    }
}
