using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// Zero-GC pooled manager for traffic cars, patrol drones, speed boost rings,
    /// laser gates, road barriers, propulsion jump hurdles, and oscillating overhead beams.
    /// </summary>
    public sealed partial class WorldObstaclesManager : MonoBehaviour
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
            SpawnTrafficLanes();
            SpawnDrones();
            SpawnBoostRings();
            SpawnLaserGates();
            SpawnRoadBarriers();
            SpawnJumpHurdles();
            SpawnMovingBeams();
        }

        private void SpawnTrafficLanes()
        {
            var trafficRoot = new GameObject("Dynamic_Traffic").transform;
            trafficRoot.SetParent(transform, false);
            for (int i = 0; i < city.trafficLanes.Count; i++)
                SpawnTrafficLane(city.trafficLanes[i], trafficRoot);
        }

        private void SpawnTrafficLane(TrafficLaneInfo lane, Transform root)
        {
            Quaternion rot = Quaternion.LookRotation(lane.direction, Vector3.up);
            int count = Mathf.Max(1, lane.carsInLane);
            for (int c = 0; c < lane.carsInLane; c++)
            {
                float offset = (lane.length / count) * c;
                Vector3 p = lane.startPos + lane.direction * offset;
                GameObject go = SpawnVisual(trafficCarModel, "TrafficCar", root, p, rot);
                _cars.Add(new TrafficCarState { tf = go.transform, startPos = lane.startPos, dir = lane.direction, length = lane.length, speed = lane.speed, dist = offset });
            }
        }

        private void SpawnDrones()
        {
            var droneRoot = new GameObject("Dynamic_Drones").transform;
            droneRoot.SetParent(transform, false);
            for (int i = 0; i < city.droneOrbits.Count; i++)
            {
                DroneOrbitInfo d = city.droneOrbits[i];
                GameObject go = SpawnVisual(patrolDroneModel, $"PatrolDrone_{i}", droneRoot, d.center, Quaternion.identity);
                go.transform.localScale = Vector3.one * 1.4f;
                _drones.Add(new DroneState { tf = go.transform, center = d.center, radius = d.radius, angularSpeed = d.angularSpeed, angle = d.phase, bobPhase = i * 0.7f });
            }
        }

        private void SpawnBoostRings()
        {
            var ringsRoot = new GameObject("Dynamic_BoostRings").transform;
            ringsRoot.SetParent(transform, false);
            for (int i = 0; i < city.boostRings.Count; i++)
            {
                BoostRingInfo r = city.boostRings[i];
                GameObject go = SpawnVisual(boostRingModel, $"BoostRing_{i}", ringsRoot, r.position, r.rotation);
                _rings.Add(new BoostRingState { tf = go.transform, center = r.position + Vector3.up * 6.0f, cooldown = 0f });
            }
        }

        private void SpawnLaserGates()
        {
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
                if (palette != null && palette.neonRed != null) mr.sharedMaterial = palette.neonRed;

                _gates.Add(new LaserGateState { beamTf = beamParent.transform, beamRenderer = mr, center = g.position, invRot = Quaternion.Inverse(g.rotation), halfW = g.width * 0.5f, halfH = g.height * 0.5f, phaseOffset = g.phaseOffset, active = true });
            }
        }

        private void SpawnRoadBarriers()
        {
            if (city.roadBarriers == null || city.roadBarriers.Count == 0) return;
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

        private void SpawnJumpHurdles()
        {
            if (city.jumpHurdles == null || city.jumpHurdles.Count == 0) return;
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

        private void SpawnMovingBeams()
        {
            if (city.movingBeams == null || city.movingBeams.Count == 0) return;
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
                if (palette != null && palette.neonMagenta != null) mr.sharedMaterial = palette.neonMagenta;

                _movingBeams.Add(new MovingBeamState { barTf = bar.transform, basePos = mb.position, invRot = Quaternion.Inverse(mb.rotation), halfW = mb.width * 0.5f, phaseOffset = mb.phaseOffset, currentY = mb.position.y + 4f });
            }
        }

        private GameObject SpawnVisual(GameObject prefab, string fallbackName, Transform parent, Vector3 pos, Quaternion rot)
        {
            if (prefab != null)
            {
                GameObject inst = Instantiate(prefab, pos, rot, parent);
                if (palette != null) palette.ApplyToHierarchy(inst);
                return inst;
            }
            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.name = fallbackName;
            Destroy(fallback.GetComponent<Collider>());
            fallback.transform.SetParent(parent, false);
            fallback.transform.SetPositionAndRotation(pos, rot);
            return fallback;
        }
    }
}
