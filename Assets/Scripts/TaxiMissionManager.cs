using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    public enum MissionPhase
    {
        SearchingForPassenger,
        DeliveringPassenger
    }

    /// <summary>
    /// Crazy-Taxi style pickup & dropoff loop across Neon Kouba's 3 vertical tiers.
    /// Maintains 3 waiting passengers simultaneously, guides the player via a 3D floating arrow
    /// and towering light pillars, and rewards fast deliveries with ranks, combos, and bonus shift time.
    /// </summary>
    public sealed class TaxiMissionManager : MonoBehaviour
    {
        [Header("Scene References")]
        public NeonKoubaCityGenerator city;
        public CityMaterialsPalette palette;
        public FlyingTeslaController player;
        public ProceduralAudioManager audioMgr;
        public TaxiHUD hud;

        [Header("Models")]
        public GameObject landingPadModel;
        public GameObject passengerModel;
        public GameObject stopShelterModel;

        [Header("Shift Rules")]
        public float initialShiftSeconds = 150f;
        public int maxWaitingPassengers = 6;

        public MissionPhase Phase { get; private set; } = MissionPhase.SearchingForPassenger;
        public float ShiftTimeRemaining { get; private set; }
        public float FareTimeRemaining { get; private set; }
        public float FareTimeMax { get; private set; }
        public int TotalCredits { get; private set; }
        public int CompletedTrips { get; private set; }
        public int ComboCount { get; private set; }
        public int MaxCombo { get; private set; }
        public bool ShiftActive { get; private set; }
        public TaxiStopInfo ActiveDestination { get; private set; }

        private struct PadVisual
        {
            public TaxiStopInfo stop;
            public GameObject root;
            public GameObject passengerGo;
            public GameObject cyanBeacon;
            public GameObject goldBeacon;
            public bool hasWaitingPassenger;
            public bool isDropoffTarget;
        }

        private readonly List<PadVisual> _pads = new List<PadVisual>();
        private Transform _arrowRoot;
        private int _lastDropoffStopId = -1;

        public IReadOnlyList<TaxiStopInfo> AllStops => city != null ? city.stops : null;
        public Vector3 CurrentObjectivePosition { get; private set; }
        public int CurrentObjectiveTier { get; private set; }

        private void Start()
        {
            if (city == null) city = FindAnyObjectByType<NeonKoubaCityGenerator>();
            if (player == null) player = FindAnyObjectByType<FlyingTeslaController>();
            if (audioMgr == null) audioMgr = FindAnyObjectByType<ProceduralAudioManager>();
            if (hud == null) hud = FindAnyObjectByType<TaxiHUD>();

            if (palette != null) palette.BuildLookup();
            BuildPadVisuals();
            Build3DFloatingArrow();
        }

        public void BeginNewShift()
        {
            ShiftTimeRemaining = initialShiftSeconds;
            TotalCredits = 0;
            CompletedTrips = 0;
            ComboCount = 0;
            MaxCombo = 0;
            ShiftActive = true;
            Phase = MissionPhase.SearchingForPassenger;
            _lastDropoffStopId = -1;

            for (int i = 0; i < _pads.Count; i++)
                SetPadState(i, waiting: false, dropoff: false);

            RefillWaitingPassengers();
            UpdateNearestPickupObjective();
        }

        public void EndShift()
        {
            ShiftActive = false;
            if (_arrowRoot != null) _arrowRoot.gameObject.SetActive(false);
        }

        public void AwardBonusCredits(int amount)
        {
            if (!ShiftActive) return;
            TotalCredits += amount;
        }

        public void NotifyPlayerImpact()
        {
            if (ComboCount > 0)
                ComboCount = Mathf.Max(0, ComboCount - 1);
        }

        public bool IsStopWaitingPassenger(int stopId)
        {
            for (int i = 0; i < _pads.Count; i++)
            {
                if (_pads[i].stop.id == stopId)
                    return _pads[i].hasWaitingPassenger;
            }
            return false;
        }

        private void Update()
        {
            if (!ShiftActive || player == null || _pads.Count == 0) return;

            float dt = Time.deltaTime;
            ShiftTimeRemaining -= dt;
            if (ShiftTimeRemaining <= 10f && ShiftTimeRemaining > 0f)
            {
                if (Mathf.FloorToInt(ShiftTimeRemaining) != Mathf.FloorToInt(ShiftTimeRemaining + dt))
                {
                    if (audioMgr != null) audioMgr.PlayCountdownTick();
                }
            }

            if (ShiftTimeRemaining <= 0f)
            {
                ShiftTimeRemaining = 0f;
                EndShift();
                var gm = FindAnyObjectByType<GameManager>();
                if (gm != null) gm.TriggerGameOver();
                return;
            }

            Vector3 playerPos = player.transform.position;
            float speed = player.GetComponent<Rigidbody>() != null ? player.GetComponent<Rigidbody>().linearVelocity.magnitude : 0f;

            // Animate waiting passengers waving & pulsing beacons
            for (int i = 0; i < _pads.Count; i++)
            {
                PadVisual pad = _pads[i];
                if (pad.hasWaitingPassenger && pad.passengerGo != null)
                {
                    float bob = Mathf.Sin(Time.time * 4.5f + i) * 0.25f;
                    pad.passengerGo.transform.localPosition = new Vector3(2.8f, 0.5f + bob, 0f);
                    pad.passengerGo.transform.Rotate(Vector3.up, 60f * dt);
                }
                if (pad.goldBeacon != null && pad.isDropoffTarget)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.14f;
                    pad.goldBeacon.transform.localScale = new Vector3(pulse * 5.2f, 110f, pulse * 5.2f);
                }
            }

            if (Phase == MissionPhase.SearchingForPassenger)
            {
                UpdateNearestPickupObjective();

                // Check pickup against any waiting pad
                for (int i = 0; i < _pads.Count; i++)
                {
                    if (!_pads[i].hasWaitingPassenger) continue;
                    Vector3 padPos = _pads[i].stop.position;
                    Vector3 flatDelta = new Vector3(playerPos.x - padPos.x, 0f, playerPos.z - padPos.z);
                    float flatDist = flatDelta.magnitude;
                    float vertDist = Mathf.Abs(playerPos.y - (padPos.y + 1.5f));

                    if (flatDist < 13.0f && vertDist < 7.5f && speed < 30f)
                    {
                        PickupPassengerFromPad(i);
                        break;
                    }
                }
            }
            else // DeliveringPassenger
            {
                FareTimeRemaining -= dt;
                CurrentObjectivePosition = ActiveDestination.position;
                CurrentObjectiveTier = ActiveDestination.tier;

                Vector3 dstPos = ActiveDestination.position;
                float flatDist = new Vector2(playerPos.x - dstPos.x, playerPos.z - dstPos.z).magnitude;
                float vertDist = Mathf.Abs(playerPos.y - (dstPos.y + 1.5f));

                if (flatDist < 13.5f && vertDist < 8.0f && speed < 32f)
                {
                    CompleteDropoff();
                }
                else if (FareTimeRemaining <= 0f)
                {
                    // Fare expired -> passenger bails out, reset combo, search again
                    ComboCount = 0;
                    if (hud != null) hud.ShowToast("TEMPS ÉCOULÉ ! PASSAGER PARTI...", new Color(1f, 0.3f, 0.25f));
                    ResetToSearchingAfterDropoff();
                }
            }

            Update3DArrow(playerPos, dt);
        }

        private void PickupPassengerFromPad(int padIndex)
        {
            TaxiStopInfo origin = _pads[padIndex].stop;
            SetPadState(padIndex, waiting: false, dropoff: false);

            // Pick a rewarding destination in a different district / distant stop
            int bestIdx = -1;
            float bestScore = -1f;
            for (int i = 0; i < _pads.Count; i++)
            {
                if (i == padIndex) continue;
                float dist = Vector3.Distance(origin.position, _pads[i].stop.position);
                if (dist < 220f) continue;

                float tierBonus = _pads[i].stop.tier != origin.tier ? 350f : 0f;
                float score = dist + tierBonus + Random.Range(0f, 450f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0)
                bestIdx = (padIndex + 1) % _pads.Count;

            for (int i = 0; i < _pads.Count; i++)
            {
                if (_pads[i].hasWaitingPassenger)
                    SetPadState(i, waiting: true, dropoff: false);
            }

            SetPadState(bestIdx, waiting: false, dropoff: true);
            ActiveDestination = _pads[bestIdx].stop;
            CurrentObjectivePosition = ActiveDestination.position;
            CurrentObjectiveTier = ActiveDestination.tier;

            float tripDist = Vector3.Distance(origin.position, ActiveDestination.position);
            FareTimeMax = Mathf.Clamp(tripDist / 22f + 18f, 26f, 65f);
            FareTimeRemaining = FareTimeMax;
            Phase = MissionPhase.DeliveringPassenger;

            if (audioMgr != null) audioMgr.PlayPickup();
            if (hud != null) hud.ShowToast($"EN ROUTE : {ActiveDestination.stopName.ToUpper()}", new Color(1f, 0.85f, 0.15f));
        }

        private void CompleteDropoff()
        {
            CompletedTrips++;
            ComboCount++;
            if (ComboCount > MaxCombo) MaxCombo = ComboCount;
            _lastDropoffStopId = ActiveDestination.id;

            float timeRatio = FareTimeMax > 0.1f ? Mathf.Clamp01(FareTimeRemaining / FareTimeMax) : 0f;
            string rank = timeRatio > 0.55f ? "S" : (timeRatio > 0.28f ? "A" : "B");
            int basePay = rank == "S" ? 450 : (rank == "A" ? 300 : 180);
            int tierBonus = ActiveDestination.tier * 80;
            int earned = (basePay + tierBonus) * Mathf.Clamp(ComboCount, 1, 5);
            float bonusSeconds = rank == "S" ? 22f : (rank == "A" ? 16f : 11f);

            TotalCredits += earned;
            ShiftTimeRemaining = Mathf.Min(initialShiftSeconds + 30f, ShiftTimeRemaining + bonusSeconds);

            if (audioMgr != null) audioMgr.PlayDropoff();
            if (hud != null)
                hud.ShowToast($"RANG {rank} ! +{earned} CR  +{Mathf.RoundToInt(bonusSeconds)}s", new Color(0.25f, 1f, 0.45f));

            ResetToSearchingAfterDropoff();
        }

        private void ResetToSearchingAfterDropoff()
        {
            for (int i = 0; i < _pads.Count; i++)
            {
                if (_pads[i].isDropoffTarget)
                    SetPadState(i, waiting: false, dropoff: false);
            }
            Phase = MissionPhase.SearchingForPassenger;
            RefillWaitingPassengers();
            UpdateNearestPickupObjective();
        }

        private void RefillWaitingPassengers()
        {
            int currentWaiting = 0;
            for (int i = 0; i < _pads.Count; i++)
                if (_pads[i].hasWaitingPassenger) currentWaiting++;

            int safety = 0;
            while (currentWaiting < maxWaitingPassengers && currentWaiting < _pads.Count && safety < 100)
            {
                safety++;
                int idx = Random.Range(0, _pads.Count);
                if (_pads[idx].hasWaitingPassenger || _pads[idx].isDropoffTarget) continue;
                if (_pads[idx].stop.id == _lastDropoffStopId && _pads.Count > 4) continue;

                // On first spawn, guarantee one close pad near Kouba Central so player sees one immediately!
                if (CompletedTrips == 0 && currentWaiting == 0 && _pads[idx].stop.id != 0)
                    idx = 0;

                SetPadState(idx, waiting: true, dropoff: false);
                currentWaiting++;
            }
        }

        private void UpdateNearestPickupObjective()
        {
            if (player == null) return;
            Vector3 pPos = player.transform.position;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _pads.Count; i++)
            {
                if (!_pads[i].hasWaitingPassenger) continue;
                float d = (pPos - _pads[i].stop.position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    CurrentObjectivePosition = _pads[i].stop.position;
                    CurrentObjectiveTier = _pads[i].stop.tier;
                }
            }
        }

        private void BuildPadVisuals()
        {
            if (city == null || city.stops == null) return;

            var padsRoot = new GameObject("TaxiStops_Root").transform;
            padsRoot.SetParent(transform, false);

            for (int i = 0; i < city.stops.Count; i++)
            {
                TaxiStopInfo s = city.stops[i];
                var go = new GameObject($"Stop_{i}_{s.stopName}");
                go.transform.SetParent(padsRoot, false);
                go.transform.position = s.position;

                if (landingPadModel != null)
                {
                    var padMesh = Instantiate(landingPadModel, go.transform, false);
                    if (palette != null) palette.ApplyToHierarchy(padMesh);
                }
                else
                {
                    var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(cyl.GetComponent<Collider>());
                    cyl.transform.SetParent(go.transform, false);
                    cyl.transform.localScale = new Vector3(9f, 0.3f, 9f);
                }

                if (stopShelterModel != null)
                {
                    var shelter = Instantiate(stopShelterModel, go.transform, false);
                    shelter.transform.localPosition = new Vector3(5.6f, 0f, 0f);
                    shelter.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    if (palette != null) palette.ApplyToHierarchy(shelter);
                }

                // Passenger figure
                GameObject pax;
                if (passengerModel != null)
                {
                    pax = Instantiate(passengerModel, go.transform, false);
                    pax.transform.localScale = Vector3.one * 1.45f;
                    if (palette != null) palette.ApplyToHierarchy(pax);
                }
                else
                {
                    pax = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    Destroy(pax.GetComponent<Collider>());
                    pax.transform.SetParent(go.transform, false);
                }
                pax.transform.localPosition = new Vector3(2.8f, 0.5f, 0f);
                pax.SetActive(false);

                // Tall glowing cyan pillar (visible across city for waiting passengers)
                GameObject cyanCol = CreateBeaconColumn(go.transform, "CyanBeacon", palette != null ? palette.neonCyan : null, 3.2f, 90f);
                cyanCol.SetActive(false);

                // Tall glowing golden pillar (visible across city for active dropoff)
                GameObject goldCol = CreateBeaconColumn(go.transform, "GoldBeacon", palette != null ? palette.neonYellow : null, 5.2f, 110f);
                goldCol.SetActive(false);

                _pads.Add(new PadVisual
                {
                    stop = s,
                    root = go,
                    passengerGo = pax,
                    cyanBeacon = cyanCol,
                    goldBeacon = goldCol,
                    hasWaitingPassenger = false,
                    isDropoffTarget = false
                });
            }
        }

        private static GameObject CreateBeaconColumn(Transform parent, string name, Material mat, float width, float height)
        {
            var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = name;
            Destroy(col.GetComponent<Collider>());
            col.transform.SetParent(parent, false);
            col.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            col.transform.localScale = new Vector3(width, height * 0.5f, width);
            var mr = col.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) mr.sharedMaterial = mat;
            return col;
        }

        private void SetPadState(int idx, bool waiting, bool dropoff)
        {
            PadVisual p = _pads[idx];
            p.hasWaitingPassenger = waiting;
            p.isDropoffTarget = dropoff;
            if (p.passengerGo != null) p.passengerGo.SetActive(waiting);
            if (p.cyanBeacon != null) p.cyanBeacon.SetActive(waiting);
            if (p.goldBeacon != null) p.goldBeacon.SetActive(dropoff);
            _pads[idx] = p;
        }

        private void Build3DFloatingArrow()
        {
            var root = new GameObject("CrazyTaxi_3DArrow");
            _arrowRoot = root.transform;

            // Stylized arrow built from 2 low-poly boxes (shaft + arrowhead)
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(_arrowRoot, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.45f);
            shaft.transform.localScale = new Vector3(0.45f, 0.25f, 1.3f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(_arrowRoot, false);
            head.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            head.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            head.transform.localScale = new Vector3(0.95f, 0.28f, 0.95f);

            Material mat = palette != null ? palette.neonYellow : null;
            if (mat != null)
            {
                shaft.GetComponent<MeshRenderer>().sharedMaterial = mat;
                head.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            _arrowRoot.gameObject.SetActive(false);
        }

        private void Update3DArrow(Vector3 playerPos, float dt)
        {
            if (_arrowRoot == null) return;
            _arrowRoot.gameObject.SetActive(ShiftActive);
            if (!ShiftActive) return;

            Vector3 anchor = playerPos + Vector3.up * 3.1f + player.transform.forward * 1.4f;
            _arrowRoot.position = anchor;

            Vector3 dir = CurrentObjectivePosition - anchor;
            if (dir.sqrMagnitude > 1f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                _arrowRoot.rotation = Quaternion.Slerp(_arrowRoot.rotation, targetRot, 1f - Mathf.Exp(-12f * dt));
            }
        }
    }
}
