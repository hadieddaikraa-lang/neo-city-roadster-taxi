using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace NeonKouba
{
    /// <summary>
    /// Live 3D Car Showroom Main Menu (left glassmorphic dock + live car paint switcher + PR badge),
    /// crisp 3-floor gameplay HUD, 2D radar, and Pause/PR/Settings/Controls overlays.
    /// </summary>
    public sealed class TaxiHUD : MonoBehaviour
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
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f)
                _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.1f);

            if (_fpsText != null)
            {
                _fpsText.gameObject.SetActive(GameSettingsAndPR.ShowFps);
                if (GameSettingsAndPR.ShowFps)
                    _fpsText.text = $"{Mathf.RoundToInt(_fpsSmooth)} FPS";
            }

            if (_toastTimer > 0f && _toastText != null)
            {
                _toastTimer -= dt;
                Color c = _toastText.color;
                c.a = Mathf.Clamp01(_toastTimer * 1.5f);
                _toastText.color = c;
                if (_toastTimer <= 0f) _toastText.gameObject.SetActive(false);
            }

            if (_gameplayHudRoot != null && !_gameplayHudRoot.activeSelf)
                return;

            if (missions != null)
            {
                int totalSec = Mathf.CeilToInt(missions.ShiftTimeRemaining);
                int min = totalSec / 60;
                int sec = totalSec % 60;
                _shiftTimerText.text = $"{min:00}:{sec:00}";
                _shiftTimerText.color = totalSec <= 15 ? new Color(1f, 0.30f, 0.25f) : AccentGold;

                _creditsText.text = $"{missions.TotalCredits} CR";
                _tripsComboText.text = $"COURSES : {missions.CompletedTrips}   •   COMBO x{Mathf.Max(1, missions.ComboCount)}";
                if (_prBadgeText != null)
                    _prBadgeText.text = $"PR : {Mathf.Max(GameSettingsAndPR.BestCredits, missions.TotalCredits)} CR";

                if (missions.Phase == MissionPhase.DeliveringPassenger && player != null)
                {
                    float dist = Vector3.Distance(player.transform.position, missions.ActiveDestination.position);
                    string tierTag = TierLabel(missions.CurrentObjectiveTier);
                    _objectiveTitleText.text = $"DESTINATION : {missions.ActiveDestination.stopName.ToUpper()}";
                    _objectiveTitleText.color = AccentGold;
                    _objectiveSubText.text = $"{tierTag}   •   {Mathf.RoundToInt(dist)} m   •   CHRONO {Mathf.CeilToInt(missions.FareTimeRemaining)}s";
                    float ratio = missions.FareTimeMax > 0.01f ? Mathf.Clamp01(missions.FareTimeRemaining / missions.FareTimeMax) : 0f;
                    _fareBarFill.fillAmount = ratio;
                    _fareBarFill.color = ratio > 0.35f ? new Color(0.18f, 0.96f, 0.52f) : new Color(1f, 0.30f, 0.20f);
                }
                else if (player != null)
                {
                    float dist = Vector3.Distance(player.transform.position, missions.CurrentObjectivePosition);
                    string tierTag = TierLabel(missions.CurrentObjectiveTier);
                    _objectiveTitleText.text = "CHERCHEZ UN PASSAGER (BALISES CYAN)";
                    _objectiveTitleText.color = AccentCyan;
                    _objectiveSubText.text = $"Plus proche : {tierTag}   •   {Mathf.RoundToInt(dist)} m   •   Arrêtez-vous près du quai";
                    _fareBarFill.fillAmount = 1f;
                    _fareBarFill.color = AccentCyan;
                }
            }

            if (player != null)
            {
                _speedText.text = $"{Mathf.RoundToInt(player.CurrentSpeedKmh)} km/h";
                float alt = player.transform.position.y;
                string modeTag = player.IsThrusting ? "PROPULSION SPACEX !" : (player.IsGrounded ? "AU SOL" : "EN SAUT");
                string tier = alt < 12f ? "ÉTAGE 0 (RUE)" : (alt < 28f ? "ÉTAGE 1 (2ÈME)" : "ÉTAGE 2 (3ÈME)");
                _altitudeText.text = $"{modeTag}  •  {Mathf.RoundToInt(alt)}m ({tier})";
                _altitudeText.color = player.IsThrusting
                    ? AccentCyan
                    : (player.IsGrounded ? new Color(0.35f, 1f, 0.55f) : AccentGold);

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

            UpdateRadarMinimap();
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

            if (_titlePanel != null)   _titlePanel.SetActive(state == GameState.Title);
            if (_pausePanel != null)   _pausePanel.SetActive(state == GameState.Paused);
            if (_summaryPanel != null) _summaryPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.Title)
                RefreshShowroomInfo();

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
            if (_carColorBtnTxt != null)
                _carColorBtnTxt.text = $"PEINTURE : {GameSettingsAndPR.GetCarColorName()}";
            if (_showroomPrText != null)
                _showroomPrText.text =
                    $"RECORD (PR) : {GameSettingsAndPR.BestCredits} CR\n" +
                    $"COURSES MAX : {GameSettingsAndPR.BestTrips}   •   VITESSE : {Mathf.RoundToInt(GameSettingsAndPR.TopSpeedKmh)} km/h";
        }

        public void OpenPRPanel()
        {
            CloseSubPanel();
            if (_titlePanel != null) _titlePanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_summaryPanel != null) _summaryPanel.SetActive(false);
            RefreshPRText();
            if (_prPanel != null) _prPanel.SetActive(true);
        }

        public void OpenSettingsPanel()
        {
            CloseSubPanel();
            if (_titlePanel != null) _titlePanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            RefreshSettingsLabels();
            if (_settingsPanel != null) _settingsPanel.SetActive(true);
        }

        public void OpenControlsPanel()
        {
            CloseSubPanel();
            if (_titlePanel != null) _titlePanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_controlsPanel != null) _controlsPanel.SetActive(true);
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

        private void UpdateRadarMinimap()
        {
            if (_radarRoot == null || player == null || missions == null) return;

            const float radarHalfPx = 98f;
            float invCityHalf = 1f / NeonKoubaCityGenerator.CityHalfSize;

            Vector3 pPos = player.transform.position;
            _radarPlayerIcon.anchoredPosition = new Vector2(
                Mathf.Clamp(pPos.x * invCityHalf, -0.96f, 0.96f) * radarHalfPx,
                Mathf.Clamp(pPos.z * invCityHalf, -0.96f, 0.96f) * radarHalfPx);
            _radarPlayerIcon.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);

            Vector3 tPos = missions.CurrentObjectivePosition;
            _radarTargetIcon.gameObject.SetActive(missions.ShiftActive);
            _radarTargetIcon.anchoredPosition = new Vector2(
                Mathf.Clamp(tPos.x * invCityHalf, -0.96f, 0.96f) * radarHalfPx,
                Mathf.Clamp(tPos.z * invCityHalf, -0.96f, 0.96f) * radarHalfPx);
            _radarTargetIcon.GetComponent<Image>().color = missions.Phase == MissionPhase.DeliveringPassenger
                ? AccentGold
                : AccentCyan;

            if (_radarTierArrow != null)
            {
                _radarTierArrow.gameObject.SetActive(missions.ShiftActive);
                float dy = tPos.y - pPos.y;
                string dstTier = TierLabel(missions.CurrentObjectiveTier);
                if (dy > 6f)
                {
                    _radarTierArrow.text = $"▲ MONTER ({dstTier})";
                    _radarTierArrow.color = AccentGold;
                }
                else if (dy < -6f)
                {
                    _radarTierArrow.text = $"▼ DESCENDRE ({dstTier})";
                    _radarTierArrow.color = AccentCyan;
                }
                else
                {
                    _radarTierArrow.text = "• MÊME ÉTAGE";
                    _radarTierArrow.color = new Color(0.55f, 1f, 0.65f);
                }
            }

            var allStops = missions.AllStops;
            if (allStops != null)
            {
                EnsureRadarDots(allStops.Count);
                for (int i = 0; i < allStops.Count; i++)
                {
                    bool waiting = missions.ShiftActive && missions.IsStopWaitingPassenger(allStops[i].id);
                    _radarWaitingDots[i].gameObject.SetActive(waiting);
                    if (waiting)
                    {
                        Vector3 sp = allStops[i].position;
                        _radarWaitingDots[i].anchoredPosition = new Vector2(sp.x * invCityHalf * radarHalfPx, sp.z * invCityHalf * radarHalfPx);
                    }
                }
            }
        }

        private void EnsureRadarDots(int count)
        {
            while (_radarWaitingDots.Count < count)
            {
                var dot = CreatePanel("WaitDot", _radarRoot, AccentCyan,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));
                dot.gameObject.SetActive(false);
                _radarWaitingDots.Add(dot);
            }
        }

        private static string TierLabel(int tier) => tier switch
        {
            0 => "ÉTAGE 0 (RUE)",
            1 => "ÉTAGE 1 (2ÈME)",
            _ => "ÉTAGE 2 (3ÈME)"
        };

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("TaxiHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // Dedicated container for Gameplay HUD (hidden during Live 3D Car Showroom Menu!)
            var hudRootGo = new GameObject("GameplayHUD_Root");
            hudRootGo.transform.SetParent(root, false);
            var hudRt = hudRootGo.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;
            _gameplayHudRoot = hudRootGo;

            var tl = CreateCard("TopLeft", hudRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -92f), new Vector2(400f, 148f), AccentGold);
            _shiftTimerText = CreateText("ShiftTimer", tl, "02:30", 42, FontStyle.Bold, AccentGold, TextAnchor.UpperLeft, new Vector2(-180f, 44f), new Vector2(180f, 48f), new Vector2(0f, 0.5f));
            _creditsText    = CreateText("Credits", tl, "0 CR", 32, FontStyle.Bold, new Color(0.28f, 1f, 0.55f), TextAnchor.UpperRight, new Vector2(180f, 42f), new Vector2(180f, 42f), new Vector2(1f, 0.5f));
            _tripsComboText = CreateText("Trips", tl, "COURSES : 0   •   COMBO x1", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, new Vector2(-180f, -6f), new Vector2(360f, 28f), new Vector2(0f, 0.5f));
            _prBadgeText    = CreateText("PRBadge", tl, "PR : 0 CR", 16, FontStyle.Bold, AccentGold, TextAnchor.LowerRight, new Vector2(180f, -48f), new Vector2(180f, 24f), new Vector2(1f, 0.5f));
            _fpsText        = CreateText("FPS", tl, "60 FPS", 16, FontStyle.Bold, AccentCyan, TextAnchor.LowerLeft, new Vector2(-180f, -48f), new Vector2(120f, 24f), new Vector2(0f, 0.5f));

            var tc = CreateCard("TopCenter", hudRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(740f, 100f), AccentCyan);
            _objectiveTitleText = CreateText("ObjTitle", tc, "NEO CITY TAXI", 24, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 20f), new Vector2(710f, 34f));
            _objectiveSubText   = CreateText("ObjSub", tc, "...", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -10f), new Vector2(710f, 28f));

            var fareBg = CreatePanel("FareBg", tc, new Color(0.15f, 0.20f, 0.28f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(680f, 10f));
            _fareBarFill = CreateFillBar("FareFill", fareBg, new Color(0.20f, 0.96f, 0.55f));

            _radarRoot = CreateCard("Radar", hudRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 148f), new Vector2(228f, 238f), AccentCyan);
            CreatePanel("RadarOceanS", _radarRoot, new Color(0.06f, 0.45f, 0.72f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(204f, 30f));
            CreatePanel("RadarOceanW", _radarRoot, new Color(0.06f, 0.45f, 0.72f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-88f, 0f), new Vector2(26f, 198f));
            CreatePanel("RadarPark",   _radarRoot, new Color(0.14f, 0.60f, 0.28f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, -20f), new Vector2(24f, 20f));
            _radarTargetIcon = CreatePanel("TargetBlip", _radarRoot, AccentGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            _radarPlayerIcon = CreatePanel("PlayerBlip", _radarRoot, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 15f));
            CreateText("RadarLbl", _radarRoot, "RADAR NEO CITY", 13, FontStyle.Bold, AccentCyan, TextAnchor.UpperCenter, new Vector2(0f, 102f), new Vector2(200f, 20f));
            _radarTierArrow = CreateText("RadarTier", _radarRoot, "• MÊME ÉTAGE", 12, FontStyle.Bold, Color.white, TextAnchor.LowerCenter, new Vector2(0f, -104f), new Vector2(215f, 20f));

            var br = CreateCard("BottomRight", hudRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-215f, 114f), new Vector2(390f, 188f), AccentCyan);
            _speedText    = CreateText("Speed", br, "0 km/h", 36, FontStyle.Bold, Color.white, TextAnchor.UpperRight, new Vector2(175f, 70f), new Vector2(340f, 44f), new Vector2(1f, 0.5f));
            _altitudeText = CreateText("Alt", br, "AU SOL", 15, FontStyle.Bold, new Color(0.35f, 1f, 0.55f), TextAnchor.MiddleRight, new Vector2(175f, 34f), new Vector2(355f, 24f), new Vector2(1f, 0.5f));

            var thrustBg = CreatePanel("ThrustBg", br, new Color(0.14f, 0.18f, 0.25f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(345f, 12f));
            _thrusterBarFill = CreateFillBar("ThrustFill", thrustBg, AccentCyan);
            CreateText("ThrustLbl", br, "PROPULSEURS (ESPACE / A)", 11, FontStyle.Bold, Color.white, TextAnchor.LowerLeft, new Vector2(-172f, -14f), new Vector2(260f, 15f), new Vector2(0f, 0.5f));

            var boostBg = CreatePanel("BoostBg", br, new Color(0.14f, 0.18f, 0.25f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(345f, 12f));
            _boostBarFill = CreateFillBar("BoostFill", boostBg, new Color(0.25f, 0.96f, 0.60f));
            CreateText("BoostLbl", br, "TURBO (SHIFT / X)", 11, FontStyle.Bold, Color.white, TextAnchor.LowerLeft, new Vector2(-172f, -42f), new Vector2(240f, 15f), new Vector2(0f, 0.5f));

            var rollBg = CreatePanel("RollBg", br, new Color(0.14f, 0.18f, 0.25f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 13f), new Vector2(345f, 10f));
            _rollBarFill = CreateFillBar("RollFill", rollBg, new Color(0.92f, 0.45f, 1f));
            CreateText("RollLbl", br, "BARREL ROLL (A-E / LB-RB)", 11, FontStyle.Bold, new Color(0.95f, 0.72f, 1f), TextAnchor.LowerLeft, new Vector2(-172f, -69f), new Vector2(260f, 15f), new Vector2(0f, 0.5f));

            var hintBg = CreatePanel("ControlHintBar", hudRt, new Color(0.04f, 0.08f, 0.14f, 0.72f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(980f, 30f));
            _controlHintBar = CreateText("HintTxt", hintBg, "", 14, FontStyle.Bold, new Color(0.85f, 0.94f, 1f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(960f, 26f));

            _toastText = CreateText("Toast", root, "", 34, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 185f), new Vector2(920f, 60f));
            _toastText.gameObject.SetActive(false);

            BuildOverlays(root);
        }

        private void BuildOverlays(RectTransform root)
        {
            // 1. REAL LIVE 3D CAR SHOWROOM MAIN MENU (Left Dock + Top-Right PR Badge — NO dark curtain!)
            var titleRoot = new GameObject("TitleShowroomOverlay");
            titleRoot.transform.SetParent(root, false);
            var titleRt = titleRoot.AddComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            _titlePanel = titleRoot;

            var dock = CreatePanel("LeftMenuDock", titleRt, new Color(0.04f, 0.07f, 0.13f, 0.90f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(230f, 0f), new Vector2(460f, 0f));
            CreatePanel("DockBorderR", dock, AccentCyan, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), new Vector2(4f, 0f));

            CreateText("BrandTag", dock, "GARAGE • NEO CITY 2099", 15, FontStyle.Bold, AccentCyan, TextAnchor.MiddleLeft, new Vector2(0f, 385f), new Vector2(380f, 26f));
            CreateText("MainTitle", dock, "TESLA\nROADSTER\nTAXI", 48, FontStyle.Bold, AccentGold, TextAnchor.UpperLeft, new Vector2(0f, 275f), new Vector2(380f, 180f));
            CreateText("Tagline", dock, "3 Étages  •  Propulseurs SpaceX  •  Open-World GTA", 16, FontStyle.Normal, new Color(0.86f, 0.93f, 1f), TextAnchor.MiddleLeft, new Vector2(0f, 145f), new Vector2(380f, 40f));

            CreateMenuButton(dock, "▶   JOUER  (ENTRÉE / A)", new Vector2(0f, 62f), new Vector2(380f, 62f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), () =>
            {
                if (gameManager != null) gameManager.StartGame();
            });

            _carColorBtnTxt = CreateMenuButton(dock, "PEINTURE : BLANC NACRÉ", new Vector2(0f, -18f), new Vector2(380f, 48f), new Color(0.15f, 0.22f, 0.34f, 1f), AccentGold, () =>
            {
                GameSettingsAndPR.CarColorIndex++;
                if (palette != null) GameSettingsAndPR.ApplyCarColor(palette);
                RefreshShowroomInfo();
            });

            CreateMenuButton(dock, "RECORDS PERSONNELS (PR)", new Vector2(0f, -82f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), Color.white, OpenPRPanel);
            CreateMenuButton(dock, "PARAMÈTRES", new Vector2(0f, -142f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), Color.white, OpenSettingsPanel);
            CreateMenuButton(dock, "CONTRÔLES (CLAVIER / MANETTE)", new Vector2(0f, -202f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), AccentCyan, OpenControlsPanel);

#if !UNITY_WEBGL
            CreateMenuButton(dock, "QUITTER", new Vector2(0f, -280f), new Vector2(380f, 42f), new Color(0.45f, 0.14f, 0.18f, 1f), Color.white, () => Application.Quit());
#endif

            CreateText("ShowroomHint", titleRt, "Glissez avec la souris (ou Stick Droit) pour admirer la voiture à 360°", 16, FontStyle.Bold, Color.white, TextAnchor.LowerRight, new Vector2(440f, -490f), new Vector2(760f, 30f));

            var prShowroomCard = CreateCard("ShowroomPRCard", titleRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-240f, -64f), new Vector2(430f, 84f), AccentGold);
            _showroomPrText = CreateText("ShowroomPRTxt", prShowroomCard, "", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(400f, 68f));

            // 2. Pause Overlay
            _pausePanel = CreateOverlayBase("PauseOverlay", root, new Vector2(640f, 470f), out RectTransform pauseCard);
            CreateText("Title", pauseCard, "PAUSE", 42, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 165f), new Vector2(560f, 64f));
            CreateMenuButton(pauseCard, "REPRENDRE (ÉCHAP / START)", new Vector2(0f, 70f), new Vector2(360f, 52f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), () =>
            {
                if (gameManager != null) gameManager.TogglePause();
            });
            CreateMenuButton(pauseCard, "RECORDS (PR)", new Vector2(0f, 4f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentGold, OpenPRPanel);
            CreateMenuButton(pauseCard, "PARAMÈTRES", new Vector2(0f, -54f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, OpenSettingsPanel);
            CreateMenuButton(pauseCard, "CONTRÔLES", new Vector2(0f, -112f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentCyan, OpenControlsPanel);
            CreateMenuButton(pauseCard, "MENU ACCUEIL (SHOWROOM)", new Vector2(0f, -172f), new Vector2(360f, 44f), new Color(0.42f, 0.18f, 0.20f, 1f), Color.white, () =>
            {
                if (gameManager != null) gameManager.EnterTitleState();
            });
            _pausePanel.SetActive(false);

            // 3. Summary / GameOver Overlay
            _summaryPanel = CreateOverlayBase("SummaryOverlay", root, new Vector2(780f, 460f), out RectTransform sumCard);
            CreateText("Title", sumCard, "FIN DE SERVICE — NEO CITY 2099", 34, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 160f), new Vector2(720f, 64f));
            _summaryStatsText = CreateText("Body", sumCard, "...", 22, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 20f), new Vector2(720f, 180f));
            CreateMenuButton(sumCard, "REJOUER (ENTRÉE / A)", new Vector2(-145f, -140f), new Vector2(270f, 56f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), () =>
            {
                if (gameManager != null) gameManager.StartGame();
            });
            CreateMenuButton(sumCard, "MENU ACCUEIL", new Vector2(155f, -140f), new Vector2(250f, 56f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentGold, () =>
            {
                if (gameManager != null) gameManager.EnterTitleState();
            });
            _summaryPanel.SetActive(false);

            // 4. Personal Records (PR) Panel
            _prPanel = CreateOverlayBase("PROverlay", root, new Vector2(780f, 520f), out RectTransform prCard);
            CreateText("Title", prCard, "RECORDS PERSONNELS (PR)", 36, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 195f), new Vector2(700f, 58f));
            _prBodyText = CreateText("PRBody", prCard, "", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 15f), new Vector2(700f, 260f));
            CreateMenuButton(prCard, "RÉINITIALISER PR", new Vector2(-165f, -185f), new Vector2(260f, 48f), new Color(0.48f, 0.16f, 0.18f, 1f), Color.white, () =>
            {
                GameSettingsAndPR.ResetRecords();
                RefreshPRText();
                RefreshShowroomInfo();
            });
            CreateMenuButton(prCard, "RETOUR", new Vector2(165f, -185f), new Vector2(240f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _prPanel.SetActive(false);

            // 5. Settings (Paramètres) Panel
            _settingsPanel = CreateOverlayBase("SettingsOverlay", root, new Vector2(780f, 540f), out RectTransform setCard);
            CreateText("Title", setCard, "PARAMÈTRES", 36, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 210f), new Vector2(700f, 54f));

            CreateSliderRow(setCard, "Volume Audio :", new Vector2(0f, 130f), 0f, 1f, GameSettingsAndPR.MasterVolume, v =>
            {
                GameSettingsAndPR.MasterVolume = v;
                GameSettingsAndPR.ApplySettings();
                RefreshSettingsLabels();
            }, out _volValTxt);

            CreateSliderRow(setCard, "Sensibilité Souris :", new Vector2(0f, 65f), 0.06f, 0.60f, GameSettingsAndPR.MouseSensitivity, v =>
            {
                GameSettingsAndPR.MouseSensitivity = v;
                RefreshSettingsLabels();
            }, out _mouseValTxt);

            CreateSliderRow(setCard, "Sensibilité Manette :", new Vector2(0f, 0f), 50f, 260f, GameSettingsAndPR.GamepadSensitivity, v =>
            {
                GameSettingsAndPR.GamepadSensitivity = v;
                RefreshSettingsLabels();
            }, out _gpValTxt);

            _qualityBtnTxt = CreateMenuButton(setCard, "QUALITÉ : ÉLEVÉ", new Vector2(-175f, -72f), new Vector2(320f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, () =>
            {
                GameSettingsAndPR.QualityLevel = (GameSettingsAndPR.QualityLevel + 1) % 3;
                GameSettingsAndPR.ApplySettings();
                RefreshSettingsLabels();
            });

            _fpsBtnTxt = CreateMenuButton(setCard, "AFFICHER FPS : OUI", new Vector2(175f, -72f), new Vector2(320f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, () =>
            {
                GameSettingsAndPR.ShowFps = !GameSettingsAndPR.ShowFps;
                RefreshSettingsLabels();
            });

            _invYBtnTxt = CreateMenuButton(setCard, "INVERSER AXE Y CAMÉRA : NON", new Vector2(0f, -132f), new Vector2(400f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, () =>
            {
                GameSettingsAndPR.InvertCameraY = !GameSettingsAndPR.InvertCameraY;
                RefreshSettingsLabels();
            });

            CreateMenuButton(setCard, "RETOUR", new Vector2(0f, -202f), new Vector2(260f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _settingsPanel.SetActive(false);

            // 6. Controls Panel
            _controlsPanel = CreateOverlayBase("ControlsOverlay", root, new Vector2(920f, 540f), out RectTransform ctrlCard);
            CreateText("Title", ctrlCard, "CONTRÔLES — CLAVIER / SOURIS & MANETTE", 32, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 210f), new Vector2(860f, 54f));

            CreateText("KbCol", ctrlCard,
                "CLAVIER & SOURIS\n\n" +
                "• ZQSD / WASD / Flèches : Conduire\n" +
                "• ESPACE : Propulseurs verticaux\n" +
                "• A / E : Barrel Roll (esquive 360°)\n" +
                "• SHIFT : Turbo Boost\n" +
                "• CTRL / C : Descendre plus vite\n" +
                "• SOURIS : Caméra 360°  •  Molette : Zoom\n" +
                "• V : 4 Vues  •  ALT : Curseur  •  R : Reset",
                19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(-210f, 10f), new Vector2(400f, 290f));

            CreateText("GpCol", ctrlCard,
                "MANETTE (XBOX / PLAYSTATION)\n\n" +
                "• RT / LT (R2 / L2) : Gaz / Frein-Recul\n" +
                "• Stick Gauche : Diriger\n" +
                "• A / Croix : Propulseurs verticaux\n" +
                "• LB / RB (L1 / R1) : Barrel Roll (360°)\n" +
                "• X / Carré : Turbo Boost\n" +
                "• B / Rond : Descendre  •  Stick Droit : Caméra\n" +
                "• Y / Triangle : 4 Vues  •  Start : Pause",
                19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(220f, 10f), new Vector2(400f, 290f));

            CreateMenuButton(ctrlCard, "RETOUR", new Vector2(0f, -200f), new Vector2(260f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _controlsPanel.SetActive(false);
        }

        private GameObject CreateOverlayBase(string name, RectTransform root, Vector2 cardSize, out RectTransform cardOut)
        {
            var overlay = CreatePanel(name, root, new Color(0.02f, 0.04f, 0.09f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            cardOut = CreateCard("Card", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize, AccentCyan);
            return overlay.gameObject;
        }

        private Text CreateMenuButton(RectTransform parent, string label, Vector2 pos, Vector2 size, Color bgColor, Color txtColor, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreatePanel("Btn_" + label, parent, bgColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var btn = rect.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            return CreateText("Txt", rect, label, 19, FontStyle.Bold, txtColor, TextAnchor.MiddleCenter, Vector2.zero, size - new Vector2(12f, 6f));
        }

        private void CreateSliderRow(RectTransform parent, string label, Vector2 pos, float min, float max, float initial, UnityEngine.Events.UnityAction<float> onChanged, out Text valText)
        {
            CreateText("Lbl_" + label, parent, label, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, pos + new Vector2(-215f, 0f), new Vector2(240f, 34f));

            var sliderGo = new GameObject("Slider_" + label);
            sliderGo.transform.SetParent(parent, false);
            var rt = sliderGo.AddComponent<RectTransform>();
            rt.anchoredPosition = pos + new Vector2(65f, 0f);
            rt.sizeDelta = new Vector2(260f, 24f);

            var bg = CreatePanel("Bg", rt, new Color(0.18f, 0.24f, 0.34f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillArea = CreatePanel("FillArea", rt, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = CreatePanel("Fill", fillArea, AccentCyan, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleArea = CreatePanel("HandleArea", rt, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreatePanel("Handle", handleArea, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 28f));

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.onValueChanged.AddListener(onChanged);

            valText = CreateText("Val", parent, "", 20, FontStyle.Bold, AccentGold, TextAnchor.MiddleRight, pos + new Vector2(265f, 0f), new Vector2(100f, 34f));
            _ = bg;
        }

        private static RectTransform CreateCard(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color topAccentColor)
        {
            var card = CreatePanel(name, parent, PanelBg, anchorMin, anchorMax, pos, size);
            CreatePanel("AccentBar", card, topAccentColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f));
            return card;
        }

        private static RectTransform CreatePanel(string name, RectTransform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private Image CreateFillBar(string name, RectTransform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            return img;
        }

        private Text CreateText(string name, RectTransform parent, string content, int size, FontStyle style, Color color, TextAnchor align, Vector2 pos, Vector2 dims, Vector2? pivot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (pivot.HasValue)
            {
                rt.anchorMin = new Vector2(pivot.Value.x, 0.5f);
                rt.anchorMax = new Vector2(pivot.Value.x, 0.5f);
                rt.pivot = new Vector2(pivot.Value.x, 0.5f);
            }
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;

            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.72f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return txt;
        }
    }
}
