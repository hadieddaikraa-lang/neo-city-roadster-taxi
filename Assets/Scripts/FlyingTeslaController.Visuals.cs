using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonKouba
{
    public sealed partial class FlyingTeslaController
    {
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

            float fwd = 0f, steer = 0f;
            bool thrust = false, dive = false, boost = false;
            int rollRequested = 0;

            ReadKeyboardInputs(ref fwd, ref steer, ref thrust, ref dive, ref boost, ref rollRequested);
            ReadGamepadInputs(ref fwd, ref steer, ref thrust, ref dive, ref boost, ref rollRequested);

            _throttleIn = Mathf.Clamp(fwd, -1f, 1f);
            _steerIn = Mathf.Clamp(steer, -1f, 1f);
            _thrustHeld = thrust;
            _diveHeld = dive;
            _boostHeld = boost;
            if (rollRequested != 0 && _rollCooldownTimer <= 0f) TriggerRoll(rollRequested);
        }

        private void ReadKeyboardInputs(ref float fwd, ref float steer, ref bool thrust, ref bool dive, ref bool boost, ref int rollRequested)
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    { fwd += 1f; LastInputWasGamepad = false; }
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  { fwd -= 1f; LastInputWasGamepad = false; }
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { steer += 1f; LastInputWasGamepad = false; }
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  { steer -= 1f; LastInputWasGamepad = false; }

            if (kb.spaceKey.isPressed) { thrust = true; LastInputWasGamepad = false; }
            if (kb.leftCtrlKey.isPressed || kb.cKey.isPressed) { dive = true; LastInputWasGamepad = false; }
            if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) { boost = true; LastInputWasGamepad = false; }

            if (kb.qKey.wasPressedThisFrame) { rollRequested = -1; LastInputWasGamepad = false; }
            if (kb.eKey.wasPressedThisFrame) { rollRequested =  1; LastInputWasGamepad = false; }
            if (kb.rKey.wasPressedThisFrame) ResetToSafePosition();
        }

        private void ReadGamepadInputs(ref float fwd, ref float steer, ref bool thrust, ref bool dive, ref bool boost, ref int rollRequested)
        {
            var gp = Gamepad.current;
            if (gp == null) return;

            Vector2 stick = gp.leftStick.ReadValue();
            if (Mathf.Abs(stick.x) > 0.14f) { steer = Mathf.Clamp(steer + stick.x, -1f, 1f); LastInputWasGamepad = true; }
            if (Mathf.Abs(stick.y) > 0.14f) { fwd = Mathf.Clamp(fwd + stick.y, -1f, 1f); LastInputWasGamepad = true; }

            float rt = gp.rightTrigger.ReadValue(), lt = gp.leftTrigger.ReadValue();
            if (rt > 0.12f) { fwd = Mathf.Max(fwd, rt); LastInputWasGamepad = true; }
            if (lt > 0.12f) { fwd = Mathf.Min(fwd, -lt); LastInputWasGamepad = true; }

            if (gp.buttonSouth.isPressed) { thrust = true; LastInputWasGamepad = true; }
            if (gp.buttonEast.isPressed)  { dive = true; LastInputWasGamepad = true; }
            if (gp.buttonWest.isPressed || gp.leftStickButton.isPressed) { boost = true; LastInputWasGamepad = true; }
            if (gp.leftShoulder.wasPressedThisFrame)  { rollRequested = -1; LastInputWasGamepad = true; }
            if (gp.rightShoulder.wasPressedThisFrame) { rollRequested =  1; LastInputWasGamepad = true; }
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
                if (_missions != null && _missions.ShiftActive) _missions.AwardBonusCredits(75);
                if (_hud != null) _hud.ShowToast("BARREL ROLL ! +75 CR", new Color(0.95f, 0.45f, 1f));
                return;
            }
            _groundFlickAngle = -dir * 18f;
            _rb.linearVelocity += transform.right * (dir * groundFlickDodgeSpeed);
        }

        private void UpdateVisuals(float dt)
        {
            UpdateChassisTilt(dt);
            UpdateWheelsVisual(dt);
            UpdateThrusterEffects();
        }

        private void UpdateChassisTilt(float dt)
        {
            if (visualModel == null) return;
            float targetRoll = -_steerIn * (IsGrounded ? 5.5f : 14f) * Mathf.Clamp01(_rb.linearVelocity.magnitude / 28f);
            _groundFlickAngle = Mathf.Lerp(_groundFlickAngle, 0f, 1f - Mathf.Exp(-12f * dt));
            targetRoll += _groundFlickAngle;

            float barrelAngle = 0f;
            if (_barrelRollTimer > 0f)
            {
                float t = 1f - (_barrelRollTimer / barrelRollDuration);
                barrelAngle = _barrelRollDir * 360f * (t * t * (3f - 2f * t));
            }

            float targetPitch = IsGrounded ? (_groundSlopePitch - _throttleIn * 2.0f) : Mathf.Clamp(-_verticalVel * 0.65f, -18f, 16f);
            _visualRoll = Mathf.Lerp(_visualRoll, targetRoll, 1f - Mathf.Exp(-12f * dt));
            _visualPitch = Mathf.Lerp(_visualPitch, targetPitch, 1f - Mathf.Exp(-12f * dt));
            visualModel.localPosition = Vector3.zero;
            visualModel.localRotation = Quaternion.Euler(_visualPitch, 0f, _visualRoll + barrelAngle);
        }

        private void UpdateWheelsVisual(float dt)
        {
            if (wheels == null) return;
            float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            _wheelSpinAngle = (_wheelSpinAngle + fwdSpeed * 165f * dt) % 360f;
            float frontSteer = IsGrounded ? _steerIn * 22f : _steerIn * 10f;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] != null)
                    wheels[i].localRotation = Quaternion.Euler(_wheelSpinAngle, (i < 2) ? frontSteer : 0f, 0f);
            }
        }

        private void UpdateThrusterEffects()
        {
            if (hoverJets != null)
            {
                float pulse = 0.95f + Mathf.Sin(Time.time * 48f) * 0.18f;
                Vector3 jetScale = IsThrusting ? new Vector3(1.1f, pulse * 1.35f, 1.1f) : Vector3.zero;
                for (int i = 0; i < hoverJets.Length; i++)
                    if (hoverJets[i] != null) hoverJets[i].localScale = jetScale;
            }
            if (boostFlames != null)
            {
                Vector3 flameScale = IsBoosting ? Vector3.one : Vector3.zero;
                for (int i = 0; i < boostFlames.Length; i++)
                    if (boostFlames[i] != null) boostFlames[i].localScale = flameScale;
            }
            if (wingTrails != null)
            {
                bool emit = IsBoosting || IsThrusting || IsBarrelRolling;
                for (int i = 0; i < wingTrails.Length; i++)
                    if (wingTrails[i] != null) wingTrails[i].emitting = emit;
            }
        }
    }
}
