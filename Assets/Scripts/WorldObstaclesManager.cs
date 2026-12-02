using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// Zero-GC pooled manager for traffic cars, patrol drones, speed boost rings,
    /// laser gates, road barriers, propulsion jump hurdles, and oscillating overhead beams.
    /// </summary>
    public sealed class WorldObstaclesManager : MonoBehaviour
    {
        [Header("Scene References")]
        public NeonKoubaCityGenerator city;
        public CityMaterialsPalette palette;
        public FlyingTeslaController player;
        public TaxiMissionManager missions;
        public TaxiHUD hud;

        [Header("Prefabs / Models")]
        public GameObject trafficCarModel;
        public GameObject patrolDroneModel;
        public GameObject boostRingModel;
        public GameObject roadBarrierModel;
        public GameObject jumpWallModel;
        public GameObject overheadBeamModel;

        private struct TrafficCarState
        {
            public Transform tf;
            public Vector3 startPos;
            public Vector3 dir;
            public float length;
            public float speed;
            public float dist;
        }

        private struct DroneState
        {
            public Transform tf;
            public Vector3 center;
            public float radius;
            public float angularSpeed;
            public float angle;
            public float bobPhase;
        }

        private struct BoostRingState
        {
            public Transform tf;
            public Vector3 center;
            public float cooldown;
        }

        private struct LaserGateState
        {
            public Transform beamTf;
            public Renderer beamRenderer;
            public Vector3 center;
            public Quaternion invRot;
            public float halfW;
            public float halfH;
            public float phaseOffset;
            public bool active;
        }

        private struct JumpHurdleState
        {
            public Vector3 pos;
            public float bonusCooldown;
        }

        private struct MovingBeamState
        {
            public Transform barTf;
            public Vector3 basePos;
            public Quaternion invRot;
            public float halfW;
            public float phaseOffset;
            public float currentY;
        }

        private readonly List<TrafficCarState> _cars = new List<TrafficCarState>();
        private readonly List<DroneState> _drones = new List<DroneState>();
        private readonly List<BoostRingState> _rings = new List<BoostRingState>();
        private readonly List<LaserGateState> _gates = new List<LaserGateState>();
        private readonly List<JumpHurdleState> _hurdles = new List<JumpHurdleState>();
        private readonly List<MovingBeamState> _movingBeams = new List<MovingBeamState>();
        private float _playerBounceCooldown;

        private void Start()
        {
            if (city == null) city = FindAnyObjectByType<NeonKoubaCityGenerator>();
            if (player == null) player = FindAnyObjectByType<FlyingTeslaController>();
            if (missions == null) missions = FindAnyObjectByType<TaxiMissionManager>();
            if (hud == null) hud = FindAnyObjectByType<TaxiHUD>();

            if (palette != null) palette.BuildLookup();
            SpawnAllDynamicObstacles();
        }

        private void SpawnAllDynamicObstacles()
        {
            if (city == null) return;

            var trafficRoot = new GameObject("Dynamic_Traffic").transform;
            trafficRoot.SetParent(transform, false);
            for (int i = 0; i < city.trafficLanes.Count; i++)
            {
                TrafficLaneInfo lane = city.trafficLanes[i];
                Quaternion rot = Quaternion.LookRotation(lane.direction, Vector3.up);
                for (int c = 0; c < lane.carsInLane; c++)
                {
                    float offset = (lane.length / Mathf.Max(1, lane.carsInLane)) * c;
                    Vector3 p = lane.startPos + lane.direction * offset;
                    GameObject go = SpawnVisual(trafficCarModel, "TrafficCar", trafficRoot, p, rot);
                    _cars.Add(new TrafficCarState
                    {
                        tf = go.transform,
                        startPos = lane.startPos,
                        dir = lane.direction,
                        length = lane.length,
                        speed = lane.speed,
                        dist = offset
                    });
                }
            }

            var droneRoot = new GameObject("Dynamic_Drones").transform;
            droneRoot.SetParent(transform, false);
            for (int i = 0; i < city.droneOrbits.Count; i++)
            {
                DroneOrbitInfo d = city.droneOrbits[i];
                GameObject go = SpawnVisual(patrolDroneModel, $"PatrolDrone_{i}", droneRoot, d.center, Quaternion.identity);
                go.transform.localScale = Vector3.one * 1.4f;
                _drones.Add(new DroneState
                {
                    tf = go.transform,
                    center = d.center,
                    radius = d.radius,
                    angularSpeed = d.angularSpeed,
                    angle = d.phase,
                    bobPhase = i * 0.7f
                });
            }

            var ringsRoot = new GameObject("Dynamic_BoostRings").transform;
            ringsRoot.SetParent(transform, false);
            for (int i = 0; i < city.boostRings.Count; i++)
            {
                BoostRingInfo r = city.boostRings[i];
                GameObject go = SpawnVisual(boostRingModel, $"BoostRing_{i}", ringsRoot, r.position, r.rotation);
                _rings.Add(new BoostRingState
                {
                    tf = go.transform,
                    center = r.position + Vector3.up * 6.0f,
                    cooldown = 0f
                });
            }

            var gatesRoot = new GameObject("Dynamic_LaserGates").transform;
            gatesRoot.SetParent(transform, false);
            for (int i = 0; i < city.laserGates.Count; i++)
            {
                LaserGateInfo g = city.laserGates[i];
                var beamParent = new GameObject($"LaserGate_{i}");
                beamParent.transform.SetParent(gatesRoot, false);
                beamParent.transform.SetPositionAndRotation(g.position, g.rotation);

                var beamVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(beamVisual.GetComponent<Collider>());
                beamVisual.transform.SetParent(beamParent.transform, false);
                beamVisual.transform.localScale = new Vector3(g.width, 1.8f, 0.55f);
                var mr = beamVisual.GetComponent<MeshRenderer>();
                if (palette != null && palette.neonRed != null)
                    mr.sharedMaterial = palette.neonRed;

                _gates.Add(new LaserGateState
                {
                    beamTf = beamParent.transform,
                    beamRenderer = mr,
                    center = g.position,
                    invRot = Quaternion.Inverse(g.rotation),
                    halfW = g.width * 0.5f,
                    halfH = g.height * 0.5f,
                    phaseOffset = g.phaseOffset,
                    active = true
                });
            }

            if (city.roadBarriers != null && city.roadBarriers.Count > 0)
            {
                var barriersRoot = new GameObject("Dynamic_RoadBarriers").transform;
                barriersRoot.SetParent(transform, false);
                for (int i = 0; i < city.roadBarriers.Count; i++)
                {
                    RoadBarrierInfo b = city.roadBarriers[i];
                    GameObject go = SpawnVisual(roadBarrierModel, $"RoadBarrier_{i}", barriersRoot, b.position, b.rotation);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, 0.75f, 0f);
                    bc.size = new Vector3(5.4f, 1.5f, 1.0f);
                }
            }

            if (city.jumpHurdles != null && city.jumpHurdles.Count > 0)
            {
                var hurdlesRoot = new GameObject("Dynamic_JumpHurdles").transform;
                hurdlesRoot.SetParent(transform, false);
                for (int i = 0; i < city.jumpHurdles.Count; i++)
                {
                    JumpHurdleInfo h = city.jumpHurdles[i];
                    GameObject go = SpawnVisual(jumpWallModel, $"JumpHurdle_{i}", hurdlesRoot, h.position, h.rotation);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, 1.55f, 0f);
                    bc.size = new Vector3(13.6f, 3.1f, 1.1f);
                    _hurdles.Add(new JumpHurdleState { pos = h.position, bonusCooldown = 0f });
                }
            }

            if (city.movingBeams != null && city.movingBeams.Count > 0)
            {
                var beamsRoot = new GameObject("Dynamic_MovingBeams").transform;
                beamsRoot.SetParent(transform, false);
                for (int i = 0; i < city.movingBeams.Count; i++)
                {
                    MovingBeamInfo mb = city.movingBeams[i];
                    SpawnVisual(overheadBeamModel, $"OverheadGantry_{i}", beamsRoot, mb.position, mb.rotation);

                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = $"MovingBeamBar_{i}";
                    Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(beamsRoot, false);
                    bar.transform.SetPositionAndRotation(mb.position + Vector3.up * 4f, mb.rotation);
                    bar.transform.localScale = new Vector3(mb.width, 0.9f, 0.7f);
                    var mr = bar.GetComponent<MeshRenderer>();
                    if (palette != null && palette.neonMagenta != null)
                        mr.sharedMaterial = palette.neonMagenta;

                    _movingBeams.Add(new MovingBeamState
                    {
                        barTf = bar.transform,
                        basePos = mb.position,
                        invRot = Quaternion.Inverse(mb.rotation),
                        halfW = mb.width * 0.5f,
                        phaseOffset = mb.phaseOffset,
                        currentY = mb.position.y + 4f
                    });
                }
            }
        }

        private GameObject SpawnVisual(GameObject prefab, string fallbackName, Transform parent, Vector3 pos, Quaternion rot)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, pos, rot, parent);
                if (palette != null) palette.ApplyToHierarchy(go);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = fallbackName;
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(pos, rot);
            }
            return go;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_playerBounceCooldown > 0f)
                _playerBounceCooldown -= dt;

            bool hasPlayer = player != null;
            Vector3 playerPos = hasPlayer ? player.transform.position : Vector3.zero;
            float time = Time.time;

            // 1. Traffic Cars
            for (int i = 0; i < _cars.Count; i++)
            {
                TrafficCarState c = _cars[i];
                c.dist += c.speed * dt;
                if (c.dist > c.length) c.dist -= c.length;
                Vector3 pos = c.startPos + c.dir * c.dist;
                c.tf.position = pos;
                _cars[i] = c;

                if (hasPlayer && _playerBounceCooldown <= 0f)
                {
                    Vector3 diff = playerPos - (pos + Vector3.up * 0.6f);
                    if (diff.sqrMagnitude < 12.5f)
                    {
                        _playerBounceCooldown = 0.55f;
                        player.ApplyObstacleBounce(diff + Vector3.up * 0.3f, 34f);
                        if (hud != null) hud.ShowToast("COLLISION TRAFIC !", new Color(1f, 0.35f, 0.2f));
                    }
                }
            }

            // 2. Patrol Drones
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
                if (tangent.sqrMagnitude > 0.001f)
                    d.tf.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                _drones[i] = d;

                if (hasPlayer && _playerBounceCooldown <= 0f)
                {
                    Vector3 diff = playerPos - (pos + Vector3.up * 0.7f);
                    if (diff.sqrMagnitude < 10.5f)
                    {
                        _playerBounceCooldown = 0.55f;
                        player.ApplyObstacleBounce(diff + Vector3.up * 0.25f, 38f);
                        if (hud != null) hud.ShowToast("DRONE DE SÉCURITÉ !", new Color(1f, 0.25f, 0.45f));
                    }
                }
            }

            // 3. Boost Rings
            for (int i = 0; i < _rings.Count; i++)
            {
                BoostRingState r = _rings[i];
                if (r.cooldown > 0f) r.cooldown -= dt;
                r.tf.Rotate(Vector3.forward, 42f * dt, Space.Self);
                _rings[i] = r;

                if (hasPlayer && r.cooldown <= 0f && (playerPos - r.center).sqrMagnitude < 52f)
                {
                    r.cooldown = 2.0f;
                    _rings[i] = r;
                    Vector3 ringFwd = r.tf.forward;
                    if (Vector3.Dot(ringFwd, player.transform.forward) < 0f)
                        ringFwd = -ringFwd;
                    player.ApplyBoostRingImpulse(ringFwd);
                    if (missions != null) missions.AwardBonusCredits(50);
                    if (hud != null) hud.ShowToast("ANNEAU TURBO ! +50 CR", new Color(0.15f, 0.95f, 1f));
                }
            }

            // 4. Pulsing Laser Gates
            for (int i = 0; i < _gates.Count; i++)
            {
                LaserGateState g = _gates[i];
                float cycle = Mathf.Repeat(time + g.phaseOffset, 4.4f);
                bool active = cycle < 2.2f;
                if (active != g.active)
                {
                    g.active = active;
                    if (g.beamRenderer != null) g.beamRenderer.enabled = active;
                    _gates[i] = g;
                }

                if (active && hasPlayer && _playerBounceCooldown <= 0f)
                {
                    Vector3 local = g.invRot * (playerPos - g.center);
                    if (Mathf.Abs(local.x) < g.halfW && Mathf.Abs(local.y) < g.halfH && Mathf.Abs(local.z) < 2.3f)
                    {
                        _playerBounceCooldown = 0.6f;
                        Vector3 push = playerPos - g.center;
                        push.y = 0.2f;
                        player.ApplyObstacleBounce(push, 42f);
                        if (hud != null) hud.ShowToast("BARRIÈRE LASER ACTIVE !", new Color(1f, 0.18f, 0.35f));
                    }
                }
            }

            // 5. Propulsion Jump Hurdles (Award +40 CR for rocket-hopping cleanly over!)
            for (int i = 0; i < _hurdles.Count; i++)
            {
                JumpHurdleState h = _hurdles[i];
                if (h.bonusCooldown > 0f)
                {
                    h.bonusCooldown -= dt;
                    _hurdles[i] = h;
                    continue;
                }

                if (hasPlayer && !player.IsGrounded)
                {
                    float dx = playerPos.x - h.pos.x;
                    float dz = playerPos.z - h.pos.z;
                    if (dx * dx + dz * dz < 48f && playerPos.y > h.pos.y + 3.2f && playerPos.y < h.pos.y + 12f)
                    {
                        h.bonusCooldown = 3.0f;
                        _hurdles[i] = h;
                        GameSettingsAndPR.IncrementObstacleJumps();
                        if (missions != null && missions.ShiftActive)
                            missions.AwardBonusCredits(40);
                        if (hud != null)
                            hud.ShowToast("SAUT D'OBSTACLE ! +40 CR", new Color(1f, 0.72f, 0.12f));
                    }
                }
            }

            // 6. Oscillating Vertical Overhead Beams (Drive under when high, or jump over with Space!)
            for (int i = 0; i < _movingBeams.Count; i++)
            {
                MovingBeamState mb = _movingBeams[i];
                float hOffset = Mathf.Lerp(1.3f, 7.2f, 0.5f + 0.5f * Mathf.Sin(time * 2.1f + mb.phaseOffset));
                mb.currentY = mb.basePos.y + hOffset;
                mb.barTf.position = new Vector3(mb.basePos.x, mb.currentY, mb.basePos.z);
                _movingBeams[i] = mb;

                if (hasPlayer && _playerBounceCooldown <= 0f)
                {
                    Vector3 center = new Vector3(mb.basePos.x, mb.currentY, mb.basePos.z);
                    Vector3 local = mb.invRot * (playerPos + Vector3.up * 0.65f - center);
                    if (Mathf.Abs(local.x) < mb.halfW && Mathf.Abs(local.y) < 1.15f && Mathf.Abs(local.z) < 1.55f)
                    {
                        _playerBounceCooldown = 0.6f;
                        Vector3 push = playerPos - center;
                        push.y = 0.25f;
                        player.ApplyObstacleBounce(push, 38f);
                        if (hud != null) hud.ShowToast("RAYON LASER MOBILE !", new Color(1f, 0.2f, 0.6f));
                    }
                }
            }
        }
    }
}
