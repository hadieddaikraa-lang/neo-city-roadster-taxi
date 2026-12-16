using UnityEngine;

namespace NeonKouba
{
    public sealed partial class WorldObstaclesManager
    {
        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_playerBounceCooldown > 0f) _playerBounceCooldown -= dt;

            bool hasPlayer = player != null;
            Vector3 playerPos = hasPlayer ? player.transform.position : Vector3.zero;
            float time = Time.time;

            UpdateTrafficCars(dt, hasPlayer, playerPos);
            UpdatePatrolDrones(dt, time, hasPlayer, playerPos);
            UpdateBoostRings(dt, hasPlayer, playerPos);
            UpdateLaserGates(time, hasPlayer, playerPos);
            UpdateJumpHurdles(dt, hasPlayer, playerPos);
            UpdateMovingBeams(time, hasPlayer, playerPos);
        }

        private void UpdateTrafficCars(float dt, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _cars.Count; i++)
            {
                TrafficCarState c = _cars[i];
                c.dist += c.speed * dt;
                if (c.dist > c.length) c.dist -= c.length;
                Vector3 pos = c.startPos + c.dir * c.dist;
                c.tf.position = pos;
                _cars[i] = c;

                if (!hasPlayer || _playerBounceCooldown > 0f) continue;
                Vector3 diff = playerPos - (pos + Vector3.up * 0.6f);
                if (diff.sqrMagnitude >= 12.5f) continue;

                _playerBounceCooldown = 0.55f;
                player.ApplyObstacleBounce(diff + Vector3.up * 0.3f, 34f);
                if (hud != null) hud.ShowToast("COLLISION TRAFIC !", new Color(1f, 0.35f, 0.2f));
            }
        }

        private void UpdatePatrolDrones(float dt, float time, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _drones.Count; i++)
            {
                DroneState d = _drones[i];
                d.angle += d.angularSpeed * dt;
                Vector3 pos = d.center + new Vector3(
                    Mathf.Cos(d.angle) * d.radius,
                    Mathf.Sin(time * 2.5f + d.bobPhase) * 2.6f,
                    Mathf.Sin(d.angle) * d.radius);
                Vector3 tangent = new Vector3(-Mathf.Sin(d.angle) * d.angularSpeed, 0f, Mathf.Cos(d.angle) * d.angularSpeed);
                d.tf.position = pos;
                if (tangent.sqrMagnitude > 0.001f) d.tf.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                _drones[i] = d;

                if (!hasPlayer || _playerBounceCooldown > 0f) continue;
                Vector3 diff = playerPos - (pos + Vector3.up * 0.7f);
                if (diff.sqrMagnitude >= 10.5f) continue;

                _playerBounceCooldown = 0.55f;
                player.ApplyObstacleBounce(diff + Vector3.up * 0.25f, 38f);
                if (hud != null) hud.ShowToast("DRONE DE SÉCURITÉ !", new Color(1f, 0.25f, 0.45f));
            }
        }

        private void UpdateBoostRings(float dt, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                BoostRingState r = _rings[i];
                if (r.cooldown > 0f) r.cooldown -= dt;
                r.tf.Rotate(Vector3.forward, 42f * dt, Space.Self);
                _rings[i] = r;

                if (!hasPlayer || r.cooldown > 0f || (playerPos - r.center).sqrMagnitude >= 52f) continue;
                r.cooldown = 2.0f;
                _rings[i] = r;
                Vector3 ringFwd = r.tf.forward;
                if (Vector3.Dot(ringFwd, player.transform.forward) < 0f) ringFwd = -ringFwd;
                player.ApplyBoostRingImpulse(ringFwd);
                if (missions != null) missions.AwardBonusCredits(50);
                if (hud != null) hud.ShowToast("ANNEAU TURBO ! +50 CR", new Color(0.15f, 0.95f, 1f));
            }
        }

        private void UpdateLaserGates(float time, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _gates.Count; i++)
            {
                LaserGateState g = _gates[i];
                bool active = Mathf.Repeat(time + g.phaseOffset, 4.4f) < 2.2f;
                if (active != g.active)
                {
                    g.active = active;
                    if (g.beamRenderer != null) g.beamRenderer.enabled = active;
                    _gates[i] = g;
                }

                if (!active || !hasPlayer || _playerBounceCooldown > 0f) continue;
                Vector3 local = g.invRot * (playerPos - g.center);
                if (Mathf.Abs(local.x) >= g.halfW || Mathf.Abs(local.y) >= g.halfH || Mathf.Abs(local.z) >= 2.3f) continue;

                _playerBounceCooldown = 0.6f;
                Vector3 push = playerPos - g.center;
                push.y = 0.2f;
                player.ApplyObstacleBounce(push, 42f);
                if (hud != null) hud.ShowToast("BARRIÈRE LASER ACTIVE !", new Color(1f, 0.18f, 0.35f));
            }
        }

        private void UpdateJumpHurdles(float dt, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _hurdles.Count; i++)
            {
                JumpHurdleState h = _hurdles[i];
                if (h.bonusCooldown > 0f)
                {
                    h.bonusCooldown -= dt;
                    _hurdles[i] = h;
                    continue;
                }
                if (!hasPlayer || player.IsGrounded) continue;
                float dx = playerPos.x - h.pos.x, dz = playerPos.z - h.pos.z;
                if (dx * dx + dz * dz >= 48f || playerPos.y <= h.pos.y + 3.2f || playerPos.y >= h.pos.y + 12f) continue;

                h.bonusCooldown = 3.0f;
                _hurdles[i] = h;
                GameSettingsAndPR.IncrementObstacleJumps();
                if (missions != null && missions.ShiftActive) missions.AwardBonusCredits(40);
                if (hud != null) hud.ShowToast("SAUT D'OBSTACLE ! +40 CR", new Color(1f, 0.72f, 0.12f));
            }
        }

        private void UpdateMovingBeams(float time, bool hasPlayer, Vector3 playerPos)
        {
            for (int i = 0; i < _movingBeams.Count; i++)
            {
                MovingBeamState mb = _movingBeams[i];
                mb.currentY = mb.basePos.y + Mathf.Lerp(1.3f, 7.2f, 0.5f + 0.5f * Mathf.Sin(time * 2.1f + mb.phaseOffset));
                mb.barTf.position = new Vector3(mb.basePos.x, mb.currentY, mb.basePos.z);
                _movingBeams[i] = mb;

                if (!hasPlayer || _playerBounceCooldown > 0f) continue;
                Vector3 center = new Vector3(mb.basePos.x, mb.currentY, mb.basePos.z);
                Vector3 local = mb.invRot * (playerPos + Vector3.up * 0.65f - center);
                if (Mathf.Abs(local.x) >= mb.halfW || Mathf.Abs(local.y) >= 1.15f || Mathf.Abs(local.z) >= 1.55f) continue;

                _playerBounceCooldown = 0.6f;
                Vector3 push = playerPos - center;
                push.y = 0.25f;
                player.ApplyObstacleBounce(push, 38f);
                if (hud != null) hud.ShowToast("RAYON LASER MOBILE !", new Color(1f, 0.2f, 0.6f));
            }
        }
    }
}
