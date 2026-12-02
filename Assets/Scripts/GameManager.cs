using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonKouba
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Coordinates Title (Live 3D Car Showroom) -> Playing -> Pause -> Shift Summary game loop,
    /// applies persistent settings & car paint, and handles Keyboard + Gamepad menu shortcuts.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public FlyingTeslaController player;
        public TaxiMissionManager missions;
        public TaxiHUD hud;
        public DynamicFlightCamera flightCam;
        public CityMaterialsPalette palette;
        public Vector3 spawnPosition = new Vector3(0f, 0.25f, -40f);

        public GameState State { get; private set; } = GameState.Title;

        private void Awake()
        {
            GameSettingsAndPR.ApplySettings();
            if (palette != null) GameSettingsAndPR.ApplyCarColor(palette);
        }

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<FlyingTeslaController>();
            if (missions == null) missions = FindAnyObjectByType<TaxiMissionManager>();
            if (hud == null) hud = FindAnyObjectByType<TaxiHUD>();
            if (flightCam == null) flightCam = FindAnyObjectByType<DynamicFlightCamera>();

            GameSettingsAndPR.ApplySettings();
            if (palette != null) GameSettingsAndPR.ApplyCarColor(palette);
            EnterTitleState();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;

            bool confirmPressed = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ||
                                  (gp != null && gp.buttonSouth.wasPressedThisFrame);
            bool pausePressed   = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                                  (gp != null && gp.startButton.wasPressedThisFrame);

            if (State == GameState.Title || State == GameState.GameOver)
            {
                if (confirmPressed && (hud == null || !hud.IsSubPanelOpen))
                    StartGame();
                else if (kb != null && kb.escapeKey.wasPressedThisFrame && hud != null && hud.IsSubPanelOpen)
                    hud.CloseSubPanel();
            }
            else if (State == GameState.Playing || State == GameState.Paused)
            {
                if (pausePressed)
                {
                    if (State == GameState.Paused && hud != null && hud.IsSubPanelOpen)
                        hud.CloseSubPanel();
                    else
                        TogglePause();
                }
            }
        }

        public void EnterTitleState()
        {
            State = GameState.Title;
            Time.timeScale = 1f;
            if (flightCam != null) flightCam.IsShowroomMode = true;
            if (player != null)
            {
                player.ResetForNewShift(spawnPosition, 0f);
                player.InputEnabled = false;
            }
            if (missions != null) missions.EndShift();
            if (hud != null) hud.SetOverlayState(GameState.Title);
        }

        public void StartGame()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            GameSettingsAndPR.ApplySettings();
            if (palette != null) GameSettingsAndPR.ApplyCarColor(palette);
            if (flightCam != null) flightCam.IsShowroomMode = false;
            if (player != null)
            {
                player.ResetForNewShift(spawnPosition, 0f);
                player.InputEnabled = true;
            }
            if (missions != null) missions.BeginNewShift();
            if (hud != null)
            {
                hud.SetOverlayState(GameState.Playing);
                hud.ShowToast("SERVICE LANCÉ ! TROUVEZ UN PASSAGER !", new Color(0.2f, 0.95f, 1f));
            }
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                if (player != null) player.InputEnabled = false;
                if (hud != null) hud.SetOverlayState(GameState.Paused);
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                if (player != null) player.InputEnabled = true;
                if (hud != null) hud.SetOverlayState(GameState.Playing);
            }
        }

        public void TriggerGameOver()
        {
            State = GameState.GameOver;
            Time.timeScale = 1f;
            if (player != null) player.InputEnabled = false;

            int credits = missions != null ? missions.TotalCredits : 0;
            int trips = missions != null ? missions.CompletedTrips : 0;
            int maxCombo = missions != null ? missions.MaxCombo : 0;
            bool isNewRecord = credits > GameSettingsAndPR.BestCredits && credits > 0;

            GameSettingsAndPR.RecordShiftResults(credits, trips, maxCombo);

            if (hud != null)
                hud.SetOverlayState(GameState.GameOver, credits, trips, maxCombo, isNewRecord);
        }
    }
}
