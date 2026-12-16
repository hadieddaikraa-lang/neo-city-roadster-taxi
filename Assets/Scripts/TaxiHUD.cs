using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonKouba
{
    /// <summary>
    /// Live 3D Car Showroom Main Menu, 3-floor gameplay HUD, 2D radar, and Pause/PR/Settings/Controls overlays.
    /// </summary>
    public sealed partial class TaxiHUD : MonoBehaviour
    {
        public FlyingTeslaController player;
        public TaxiMissionManager missions;
        public GameManager gameManager;
        public CityMaterialsPalette palette;

        public bool IsSubPanelOpen => (_prPanel != null && _prPanel.activeSelf) ||
                                      (_settingsPanel != null && _settingsPanel.activeSelf) ||
                                      (_controlsPanel != null && _controlsPanel.activeSelf);

        private Font _font;
        private GameObject _gameplayHudRoot;
        private Text _shiftTimerText;
        private Text _creditsText;
        private Text _tripsComboText;
        private Text _prBadgeText;
        private Text _fpsText;
        private Text _objectiveTitleText;
        private Text _objectiveSubText;
        private Image _fareBarFill;
        private Text _speedText;
        private Text _altitudeText;
        private Image _thrusterBarFill;
        private Image _boostBarFill;
        private Image _rollBarFill;
        private Text _controlHintBar;
        private Text _toastText;
        private float _toastTimer;

        private GameObject _titlePanel;
        private GameObject _pausePanel;
        private GameObject _summaryPanel;
        private GameObject _prPanel;
        private GameObject _settingsPanel;
        private GameObject _controlsPanel;
        private GameState _menuOwnerState = GameState.Title;

        private Text _showroomPrText;
        private Text _carColorBtnTxt;
        private Text _summaryStatsText;
        private Text _prBodyText;
        private Text _volValTxt;
        private Text _mouseValTxt;
        private Text _gpValTxt;
        private Text _qualityBtnTxt;
        private Text _fpsBtnTxt;
        private Text _invYBtnTxt;

        private RectTransform _radarRoot;
        private RectTransform _radarPlayerIcon;
        private RectTransform _radarTargetIcon;
        private Text _radarTierArrow;
        private readonly List<RectTransform> _radarWaitingDots = new List<RectTransform>();
        private float _fpsSmooth = 60f;

        private static readonly Color PanelBg = new Color(0.05f, 0.09f, 0.16f, 0.86f);
        private static readonly Color AccentCyan = new Color(0.10f, 0.90f, 1.00f, 1f);
        private static readonly Color AccentGold = new Color(1.00f, 0.84f, 0.14f, 1f);

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
        }

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<FlyingTeslaController>();
            if (missions == null) missions = FindAnyObjectByType<TaxiMissionManager>();
            if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
            RefreshShowroomInfo();
        }

        private void Update()
        {
            UpdateFpsAndToast(Time.unscaledDeltaTime);
            if (_gameplayHudRoot != null && !_gameplayHudRoot.activeSelf) return;

            UpdateMissionHud();
            UpdateVehicleHud();
            UpdateRadarMinimap();
        }

        private void UpdateFpsAndToast(float dt)
        {
            if (dt > 0.0001f) _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.1f);
            if (_fpsText != null)
            {
                _fpsText.gameObject.SetActive(GameSettingsAndPR.ShowFps);
                if (GameSettingsAndPR.ShowFps) _fpsText.text = $"{Mathf.RoundToInt(_fpsSmooth)} FPS";
            }
            if (_toastTimer <= 0f || _toastText == null) return;

            _toastTimer -= dt;
            Color c = _toastText.color;
            c.a = Mathf.Clamp01(_toastTimer * 1.5f);
            _toastText.color = c;
            if (_toastTimer <= 0f) _toastText.gameObject.SetActive(false);
        }

        private void UpdateMissionHud()
        {
            if (missions == null) return;
            int totalSec = Mathf.CeilToInt(missions.ShiftTimeRemaining);
            _shiftTimerText.text = $"{totalSec / 60:00}:{totalSec % 60:00}";
            _shiftTimerText.color = totalSec <= 15 ? new Color(1f, 0.30f, 0.25f) : AccentGold;
            _creditsText.text = $"{missions.TotalCredits} CR";
            _tripsComboText.text = $"COURSES : {missions.CompletedTrips}   •   COMBO x{Mathf.Max(1, missions.ComboCount)}";
            if (_prBadgeText != null)
                _prBadgeText.text = $"PR : {Mathf.Max(GameSettingsAndPR.BestCredits, missions.TotalCredits)} CR";

            if (player == null) return;
            string tierTag = TierLabel(missions.CurrentObjectiveTier);
            if (missions.Phase == MissionPhase.DeliveringPassenger)
            {
                float dist = Vector3.Distance(player.transform.position, missions.ActiveDestination.position);
                _objectiveTitleText.text = $"DESTINATION : {missions.ActiveDestination.stopName.ToUpper()}";
                _objectiveTitleText.color = AccentGold;
                _objectiveSubText.text = $"{tierTag}   •   {Mathf.RoundToInt(dist)} m   •   CHRONO {Mathf.CeilToInt(missions.FareTimeRemaining)}s";
                float ratio = missions.FareTimeMax > 0.01f ? Mathf.Clamp01(missions.FareTimeRemaining / missions.FareTimeMax) : 0f;
                _fareBarFill.fillAmount = ratio;
                _fareBarFill.color = ratio > 0.35f ? new Color(0.18f, 0.96f, 0.52f) : new Color(1f, 0.30f, 0.20f);
                return;
            }
            float pDist = Vector3.Distance(player.transform.position, missions.CurrentObjectivePosition);
            _objectiveTitleText.text = "CHERCHEZ UN PASSAGER (BALISES CYAN)";
            _objectiveTitleText.color = AccentCyan;
            _objectiveSubText.text = $"Plus proche : {tierTag}   •   {Mathf.RoundToInt(pDist)} m   •   Arrêtez-vous près du quai";
            _fareBarFill.fillAmount = 1f;
            _fareBarFill.color = AccentCyan;
        }

        private void UpdateVehicleHud()
        {
            if (player == null) return;
            _speedText.text = $"{Mathf.RoundToInt(player.CurrentSpeedKmh)} km/h";
            float alt = player.transform.position.y;
            string modeTag = player.IsThrusting ? "PROPULSION SPACEX !" : (player.IsGrounded ? "AU SOL" : "EN SAUT");
            string tier = alt < 12f ? "ÉTAGE 0 (RUE)" : (alt < 28f ? "ÉTAGE 1 (2ÈME)" : "ÉTAGE 2 (3ÈME)");
            _altitudeText.text = $"{modeTag}  •  {Mathf.RoundToInt(alt)}m ({tier})";
            _altitudeText.color = player.IsThrusting ? AccentCyan : (player.IsGrounded ? new Color(0.35f, 1f, 0.55f) : AccentGold);

            if (_thrusterBarFill != null)
            {
                _thrusterBarFill.fillAmount = player.ThrusterFuelNormalized;
                _thrusterBarFill.color = player.IsThrusting ? new Color(1f, 0.98f, 0.70f) : AccentCyan;
            }
            _boostBarFill.fillAmount = player.BoostNormalized;
            _boostBarFill.color = player.IsBoosting ? new Color(1f, 0.55f, 0.08f) : new Color(0.25f, 0.96f, 0.60f);

            if (_rollBarFill != null)
            {
                _rollBarFill.fillAmount = player.BarrelRollCooldownNormalized;
                _rollBarFill.color = player.BarrelRollCooldownNormalized >= 0.99f ? new Color(0.92f, 0.45f, 1f) : new Color(0.45f, 0.35f, 0.60f);
            }
            if (_controlHintBar != null)
            {
                _controlHintBar.text = player.LastInputWasGamepad
                    ? "[MANETTE]  RT/LT: Gaz/Frein  •  Stick G: Diriger  •  A: Propulseurs  •  LB/RB: Barrel Roll  •  X: Turbo  •  Stick D: Caméra  •  Y: Vue"
                    : "[CLAVIER/SOURIS]  ZQSD: Conduire  •  ESPACE: Propulseurs  •  A/E: Barrel Roll  •  SHIFT: Turbo  •  SOURIS: Caméra 360°  •  V: Vue";
            }
        }

        public void ShowToast(string message, Color color)
        {
            if (_toastText == null) return;
            _toastText.gameObject.SetActive(true);
            _toastText.text = message;
            _toastText.color = color;
            _toastTimer = 2.4f;
        }

        public void SetOverlayState(GameState state, int credits = 0, int trips = 0, int maxCombo = 0, bool isNewRecord = false)
        {
            _menuOwnerState = state;
            CloseSubPanel();

            bool showHud = state == GameState.Playing || state == GameState.Paused;
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(showHud);
            if (_titlePanel != null) _titlePanel.SetActive(state == GameState.Title);
            if (_pausePanel != null) _pausePanel.SetActive(state == GameState.Paused);
            if (_summaryPanel != null) _summaryPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.Title) RefreshShowroomInfo();
            if (state == GameState.GameOver && _summaryStatsText != null)
            {
                string recordBanner = isNewRecord ? "★ NOUVEAU RECORD PERSONNEL ! ★\n\n" : "";
                _summaryStatsText.text =
                    $"{recordBanner}" +
                    $"CRÉDITS GAGNÉS : {credits} CR   (PR : {GameSettingsAndPR.BestCredits} CR)\n" +
                    $"COURSES RÉUSSIES : {trips}   •   COMBO MAX : x{Mathf.Max(1, maxCombo)}\n" +
                    $"VITESSE MAX RECORD : {Mathf.RoundToInt(GameSettingsAndPR.TopSpeedKmh)} km/h\n\n" +
                    "Appuyez sur ENTRÉE / Bouton A ou cliquez sur REJOUER";
            }
        }

        private void RefreshShowroomInfo()
        {
            if (_carColorBtnTxt != null) _carColorBtnTxt.text = $"PEINTURE : {GameSettingsAndPR.GetCarColorName()}";
            if (_showroomPrText != null)
                _showroomPrText.text = $"RECORD (PR) : {GameSettingsAndPR.BestCredits} CR\nCOURSES MAX : {GameSettingsAndPR.BestTrips}   •   VITESSE : {Mathf.RoundToInt(GameSettingsAndPR.TopSpeedKmh)} km/h";
        }

        public void OpenPRPanel() => ShowSubPanel(_prPanel, RefreshPRText);
        public void OpenSettingsPanel() => ShowSubPanel(_settingsPanel, RefreshSettingsLabels);
        public void OpenControlsPanel() => ShowSubPanel(_controlsPanel, null);

        private void ShowSubPanel(GameObject panel, System.Action beforeShow)
        {
            CloseSubPanel();
            if (_titlePanel != null) _titlePanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_summaryPanel != null) _summaryPanel.SetActive(false);
            beforeShow?.Invoke();
            if (panel != null) panel.SetActive(true);
        }

        public void CloseSubPanel()
        {
            if (_prPanel != null) _prPanel.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_controlsPanel != null) _controlsPanel.SetActive(false);
            if (_titlePanel != null) _titlePanel.SetActive(_menuOwnerState == GameState.Title);
            if (_pausePanel != null) _pausePanel.SetActive(_menuOwnerState == GameState.Paused);
            if (_summaryPanel != null) _summaryPanel.SetActive(_menuOwnerState == GameState.GameOver);
        }

        private void RefreshPRText()
        {
            if (_prBodyText == null) return;
            _prBodyText.text =
                $"MEILLEUR SCORE (1 SERVICE) :   {GameSettingsAndPR.BestCredits} CR\n\n" +
                $"PLUS GRAND NOMBRE DE COURSES :   {GameSettingsAndPR.BestTrips}\n\n" +
                $"MEILLEUR COMBO :   x{Mathf.Max(1, GameSettingsAndPR.BestCombo)}\n\n" +
                $"VITESSE MAX ATTEINTE :   {Mathf.RoundToInt(GameSettingsAndPR.TopSpeedKmh)} km/h\n\n" +
                $"BARREL ROLLS RÉUSSIS :   {GameSettingsAndPR.TotalBarrelRolls}\n\n" +
                $"OBSTACLES FRANCHIS EN SAUT :   {GameSettingsAndPR.TotalObstacleJumps}";
        }

        private void RefreshSettingsLabels()
        {
            if (_volValTxt != null) _volValTxt.text = $"{Mathf.RoundToInt(GameSettingsAndPR.MasterVolume * 100f)}%";
            if (_mouseValTxt != null) _mouseValTxt.text = $"{GameSettingsAndPR.MouseSensitivity:0.00}";
            if (_gpValTxt != null) _gpValTxt.text = $"{Mathf.RoundToInt(GameSettingsAndPR.GamepadSensitivity)}";
            if (_qualityBtnTxt != null)
            {
                string qName = GameSettingsAndPR.QualityLevel == 0 ? "BAS" : (GameSettingsAndPR.QualityLevel == 1 ? "MOYEN" : "ÉLEVÉ");
                _qualityBtnTxt.text = $"QUALITÉ : {qName}";
            }
            if (_fpsBtnTxt != null) _fpsBtnTxt.text = $"AFFICHER FPS : {(GameSettingsAndPR.ShowFps ? "OUI" : "NON")}";
            if (_invYBtnTxt != null) _invYBtnTxt.text = $"INVERSER AXE Y CAMÉRA : {(GameSettingsAndPR.InvertCameraY ? "OUI" : "NON")}";
        }
    }
}
