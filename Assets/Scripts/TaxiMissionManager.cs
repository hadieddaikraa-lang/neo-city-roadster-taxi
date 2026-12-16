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
    /// Crazy-Taxi style pickup and dropoff loop across NEO CITY 2099's 3 vertical tiers.
    /// Maintains waiting passengers simultaneously and guides the player via a 3D floating arrow.
    /// </summary>
    public sealed partial class TaxiMissionManager : MonoBehaviour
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

            for (int i = 0; i < _pads.Count; i++) SetPadState(i, waiting: false, dropoff: false);
            RefillWaitingPassengers();
            UpdateNearestPickupObjective();
        }

        public void EndShift()
        {
            ShiftActive = false;
            if (_arrowRoot != null) _arrowRoot.gameObject.SetActive(false);
        }

        public void AwardBonusCredits(int amount) { if (ShiftActive) TotalCredits += amount; }
        public void NotifyPlayerImpact() { if (ComboCount > 0) ComboCount = Mathf.Max(0, ComboCount - 1); }

        public bool IsStopWaitingPassenger(int stopId)
        {
            for (int i = 0; i < _pads.Count; i++)
                if (_pads[i].stop.id == stopId) return _pads[i].hasWaitingPassenger;
            return false;
        }

        private void Update()
        {
            if (!ShiftActive || player == null || _pads.Count == 0) return;
            float dt = Time.deltaTime;
            if (!TickShiftClock(dt)) return;

            Vector3 playerPos = player.transform.position;
            float speed = player.GetComponent<Rigidbody>() != null ? player.GetComponent<Rigidbody>().linearVelocity.magnitude : 0f;
            AnimatePads(dt);

            if (Phase == MissionPhase.SearchingForPassenger)
                UpdateSearchingPhase(playerPos, speed);
            else
                UpdateDeliveringPhase(dt, playerPos, speed);

            Update3DArrow(playerPos, dt);
        }

        private bool TickShiftClock(float dt)
        {
            ShiftTimeRemaining -= dt;
            if (ShiftTimeRemaining <= 10f && ShiftTimeRemaining > 0f && Mathf.FloorToInt(ShiftTimeRemaining) != Mathf.FloorToInt(ShiftTimeRemaining + dt))
                if (audioMgr != null) audioMgr.PlayCountdownTick();

            if (ShiftTimeRemaining > 0f) return true;
            ShiftTimeRemaining = 0f;
            EndShift();
            var gm = FindAnyObjectByType<GameManager>();
            if (gm != null) gm.TriggerGameOver();
            return false;
        }

        private void UpdateSearchingPhase(Vector3 playerPos, float speed)
        {
            UpdateNearestPickupObjective();
            if (speed >= 30f) return;

            for (int i = 0; i < _pads.Count; i++)
            {
                if (!_pads[i].hasWaitingPassenger) continue;
                Vector3 padPos = _pads[i].stop.position;
                float flatDist = new Vector2(playerPos.x - padPos.x, playerPos.z - padPos.z).magnitude;
                if (flatDist < 13.0f && Mathf.Abs(playerPos.y - (padPos.y + 1.5f)) < 7.5f)
                {
                    PickupPassengerFromPad(i);
                    break;
                }
            }
        }

        private void UpdateDeliveringPhase(float dt, Vector3 playerPos, float speed)
        {
            FareTimeRemaining -= dt;
            CurrentObjectivePosition = ActiveDestination.position;
            CurrentObjectiveTier = ActiveDestination.tier;

            Vector3 dstPos = ActiveDestination.position;
            float flatDist = new Vector2(playerPos.x - dstPos.x, playerPos.z - dstPos.z).magnitude;
            if (flatDist < 13.5f && Mathf.Abs(playerPos.y - (dstPos.y + 1.5f)) < 8.0f && speed < 32f)
            {
                CompleteDropoff();
                return;
            }
            if (FareTimeRemaining > 0f) return;

            ComboCount = 0;
            if (hud != null) hud.ShowToast("TEMPS ÉCOULÉ ! PASSAGER PARTI...", new Color(1f, 0.3f, 0.25f));
            ResetToSearchingAfterDropoff();
        }

        private void PickupPassengerFromPad(int padIndex)
        {
            TaxiStopInfo origin = _pads[padIndex].stop;
            SetPadState(padIndex, waiting: false, dropoff: false);
            int bestIdx = ChooseRewardingDestination(padIndex, origin);

            for (int i = 0; i < _pads.Count; i++)
                if (_pads[i].hasWaitingPassenger) SetPadState(i, waiting: true, dropoff: false);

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

        private int ChooseRewardingDestination(int padIndex, TaxiStopInfo origin)
        {
            int bestIdx = -1;
            float bestScore = -1f;
            for (int i = 0; i < _pads.Count; i++)
            {
                if (i == padIndex) continue;
                float dist = Vector3.Distance(origin.position, _pads[i].stop.position);
                if (dist < 220f) continue;
                float score = dist + (_pads[i].stop.tier != origin.tier ? 350f : 0f) + Random.Range(0f, 450f);
                if (score <= bestScore) continue;
                bestScore = score;
                bestIdx = i;
            }
            return bestIdx >= 0 ? bestIdx : (padIndex + 1) % _pads.Count;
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
            int earned = (basePay + ActiveDestination.tier * 80) * Mathf.Clamp(ComboCount, 1, 5);
            float bonusSeconds = rank == "S" ? 22f : (rank == "A" ? 16f : 11f);

            TotalCredits += earned;
            ShiftTimeRemaining = Mathf.Min(initialShiftSeconds + 30f, ShiftTimeRemaining + bonusSeconds);
            if (audioMgr != null) audioMgr.PlayDropoff();
            if (hud != null) hud.ShowToast($"RANG {rank} ! +{earned} CR  +{Mathf.RoundToInt(bonusSeconds)}s", new Color(0.25f, 1f, 0.45f));
            ResetToSearchingAfterDropoff();
        }

        private void ResetToSearchingAfterDropoff()
        {
            for (int i = 0; i < _pads.Count; i++)
                if (_pads[i].isDropoffTarget) SetPadState(i, waiting: false, dropoff: false);
            Phase = MissionPhase.SearchingForPassenger;
            RefillWaitingPassengers();
            UpdateNearestPickupObjective();
        }

        private void RefillWaitingPassengers()
        {
            int currentWaiting = 0;
            for (int i = 0; i < _pads.Count; i++)
                if (_pads[i].hasWaitingPassenger) currentWaiting++;

            for (int safety = 0; currentWaiting < maxWaitingPassengers && currentWaiting < _pads.Count && safety < 100; safety++)
            {
                int idx = Random.Range(0, _pads.Count);
                if (_pads[idx].hasWaitingPassenger || _pads[idx].isDropoffTarget) continue;
                if (_pads[idx].stop.id == _lastDropoffStopId && _pads.Count > 4) continue;
                if (CompletedTrips == 0 && currentWaiting == 0 && _pads[idx].stop.id != 0) idx = 0;
                SetPadState(idx, waiting: true, dropoff: false);
                currentWaiting++;
            }
        }
    }
}
