using UnityEngine;
using UnityEngine.UI;

namespace NeonKouba
{
    public sealed partial class TaxiHUD
    {
        private void BuildOverlays(RectTransform root)
        {
            BuildShowroomOverlay(root);
            BuildPauseOverlay(root);
            BuildSummaryOverlay(root);
            BuildPROverlay(root);
            BuildSettingsOverlay(root);
            BuildControlsOverlay(root);
        }

        private void BuildShowroomOverlay(RectTransform root)
        {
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

            CreateMenuButton(dock, "▶   JOUER  (ENTRÉE / A)", new Vector2(0f, 62f), new Vector2(380f, 62f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), OnStartClicked);
            _carColorBtnTxt = CreateMenuButton(dock, "PEINTURE : BLANC NACRÉ", new Vector2(0f, -18f), new Vector2(380f, 48f), new Color(0.15f, 0.22f, 0.34f, 1f), AccentGold, OnCycleCarColorClicked);

            CreateMenuButton(dock, "RECORDS PERSONNELS (PR)", new Vector2(0f, -82f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), Color.white, OpenPRPanel);
            CreateMenuButton(dock, "PARAMÈTRES", new Vector2(0f, -142f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), Color.white, OpenSettingsPanel);
            CreateMenuButton(dock, "CONTRÔLES (CLAVIER / MANETTE)", new Vector2(0f, -202f), new Vector2(380f, 46f), new Color(0.13f, 0.19f, 0.30f, 1f), AccentCyan, OpenControlsPanel);
#if !UNITY_WEBGL
            CreateMenuButton(dock, "QUITTER", new Vector2(0f, -280f), new Vector2(380f, 42f), new Color(0.45f, 0.14f, 0.18f, 1f), Color.white, Application.Quit);
#endif
            CreateText("ShowroomHint", titleRt, "Glissez avec la souris (ou Stick Droit) pour admirer la voiture à 360°", 16, FontStyle.Bold, Color.white, TextAnchor.LowerRight, new Vector2(440f, -490f), new Vector2(760f, 30f));
            var prShowroomCard = CreateCard("ShowroomPRCard", titleRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-240f, -64f), new Vector2(430f, 84f), AccentGold);
            _showroomPrText = CreateText("ShowroomPRTxt", prShowroomCard, "", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(400f, 68f));
        }

        private void BuildPauseOverlay(RectTransform root)
        {
            _pausePanel = CreateOverlayBase("PauseOverlay", root, new Vector2(640f, 470f), out RectTransform pauseCard);
            CreateText("Title", pauseCard, "PAUSE", 42, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 165f), new Vector2(560f, 64f));
            CreateMenuButton(pauseCard, "REPRENDRE (ÉCHAP / START)", new Vector2(0f, 70f), new Vector2(360f, 52f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), OnResumeClicked);
            CreateMenuButton(pauseCard, "RECORDS (PR)", new Vector2(0f, 4f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentGold, OpenPRPanel);
            CreateMenuButton(pauseCard, "PARAMÈTRES", new Vector2(0f, -54f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, OpenSettingsPanel);
            CreateMenuButton(pauseCard, "CONTRÔLES", new Vector2(0f, -112f), new Vector2(360f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentCyan, OpenControlsPanel);
            CreateMenuButton(pauseCard, "MENU ACCUEIL (SHOWROOM)", new Vector2(0f, -172f), new Vector2(360f, 44f), new Color(0.42f, 0.18f, 0.20f, 1f), Color.white, OnTitleClicked);
            _pausePanel.SetActive(false);
        }

        private void BuildSummaryOverlay(RectTransform root)
        {
            _summaryPanel = CreateOverlayBase("SummaryOverlay", root, new Vector2(780f, 460f), out RectTransform sumCard);
            CreateText("Title", sumCard, "FIN DE SERVICE — NEO CITY 2099", 34, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 160f), new Vector2(720f, 64f));
            _summaryStatsText = CreateText("Body", sumCard, "...", 22, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 20f), new Vector2(720f, 180f));
            CreateMenuButton(sumCard, "REJOUER (ENTRÉE / A)", new Vector2(-145f, -140f), new Vector2(270f, 56f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), OnStartClicked);
            CreateMenuButton(sumCard, "MENU ACCUEIL", new Vector2(155f, -140f), new Vector2(250f, 56f), new Color(0.16f, 0.24f, 0.36f, 1f), AccentGold, OnTitleClicked);
            _summaryPanel.SetActive(false);
        }

        private void BuildPROverlay(RectTransform root)
        {
            _prPanel = CreateOverlayBase("PROverlay", root, new Vector2(780f, 520f), out RectTransform prCard);
            CreateText("Title", prCard, "RECORDS PERSONNELS (PR)", 36, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 195f), new Vector2(700f, 58f));
            _prBodyText = CreateText("PRBody", prCard, "", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 15f), new Vector2(700f, 260f));
            CreateMenuButton(prCard, "RÉINITIALISER PR", new Vector2(-165f, -185f), new Vector2(260f, 48f), new Color(0.48f, 0.16f, 0.18f, 1f), Color.white, OnResetPRClicked);
            CreateMenuButton(prCard, "RETOUR", new Vector2(165f, -185f), new Vector2(240f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _prPanel.SetActive(false);
        }

        private void BuildSettingsOverlay(RectTransform root)
        {
            _settingsPanel = CreateOverlayBase("SettingsOverlay", root, new Vector2(780f, 540f), out RectTransform setCard);
            CreateText("Title", setCard, "PARAMÈTRES", 36, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 210f), new Vector2(700f, 54f));
            CreateSliderRow(setCard, "Volume Audio :", new Vector2(0f, 130f), 0f, 1f, GameSettingsAndPR.MasterVolume, OnVolumeChanged, out _volValTxt);
            CreateSliderRow(setCard, "Sensibilité Souris :", new Vector2(0f, 65f), 0.06f, 0.60f, GameSettingsAndPR.MouseSensitivity, OnMouseSensChanged, out _mouseValTxt);
            CreateSliderRow(setCard, "Sensibilité Manette :", new Vector2(0f, 0f), 50f, 260f, GameSettingsAndPR.GamepadSensitivity, OnGamepadSensChanged, out _gpValTxt);
            _qualityBtnTxt = CreateMenuButton(setCard, "QUALITÉ : ÉLEVÉ", new Vector2(-175f, -72f), new Vector2(320f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, OnQualityCycle);
            _fpsBtnTxt = CreateMenuButton(setCard, "AFFICHER FPS : OUI", new Vector2(175f, -72f), new Vector2(320f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, OnToggleFps);
            _invYBtnTxt = CreateMenuButton(setCard, "INVERSER AXE Y CAMÉRA : NON", new Vector2(0f, -132f), new Vector2(400f, 46f), new Color(0.16f, 0.24f, 0.36f, 1f), Color.white, OnToggleInvertY);
            CreateMenuButton(setCard, "RETOUR", new Vector2(0f, -202f), new Vector2(260f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _settingsPanel.SetActive(false);
        }

        private void BuildControlsOverlay(RectTransform root)
        {
            _controlsPanel = CreateOverlayBase("ControlsOverlay", root, new Vector2(920f, 540f), out RectTransform ctrlCard);
            CreateText("Title", ctrlCard, "CONTRÔLES — CLAVIER / SOURIS & MANETTE", 32, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 210f), new Vector2(860f, 54f));
            CreateText("KbCol", ctrlCard,
                "CLAVIER & SOURIS\n\n• ZQSD / WASD / Flèches : Conduire\n• ESPACE : Propulseurs verticaux\n• A / E : Barrel Roll (esquive 360°)\n• SHIFT : Turbo Boost\n• CTRL / C : Descendre plus vite\n• SOURIS : Caméra 360°  •  Molette : Zoom\n• V : 4 Vues  •  ALT : Curseur  •  R : Reset",
                19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(-210f, 10f), new Vector2(400f, 290f));
            CreateText("GpCol", ctrlCard,
                "MANETTE (XBOX / PLAYSTATION)\n\n• RT / LT (R2 / L2) : Gaz / Frein-Recul\n• Stick Gauche : Diriger\n• A / Croix : Propulseurs verticaux\n• LB / RB (L1 / R1) : Barrel Roll (360°)\n• X / Carré : Turbo Boost\n• B / Rond : Descendre  •  Stick Droit : Caméra\n• Y / Triangle : 4 Vues  •  Start : Pause",
                19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(220f, 10f), new Vector2(400f, 290f));
            CreateMenuButton(ctrlCard, "RETOUR", new Vector2(0f, -200f), new Vector2(260f, 48f), AccentCyan, new Color(0.04f, 0.07f, 0.12f), CloseSubPanel);
            _controlsPanel.SetActive(false);
        }

        private void OnStartClicked() => gameManager?.StartGame();
        private void OnResumeClicked() => gameManager?.TogglePause();
        private void OnTitleClicked() => gameManager?.EnterTitleState();
        private void OnCycleCarColorClicked() { GameSettingsAndPR.CarColorIndex++; if (palette != null) GameSettingsAndPR.ApplyCarColor(palette); RefreshShowroomInfo(); }
        private void OnResetPRClicked() { GameSettingsAndPR.ResetRecords(); RefreshPRText(); RefreshShowroomInfo(); }
        private void OnVolumeChanged(float v) { GameSettingsAndPR.MasterVolume = v; GameSettingsAndPR.ApplySettings(); RefreshSettingsLabels(); }
        private void OnMouseSensChanged(float v) { GameSettingsAndPR.MouseSensitivity = v; RefreshSettingsLabels(); }
        private void OnGamepadSensChanged(float v) { GameSettingsAndPR.GamepadSensitivity = v; RefreshSettingsLabels(); }
        private void OnQualityCycle() { GameSettingsAndPR.QualityLevel = (GameSettingsAndPR.QualityLevel + 1) % 3; GameSettingsAndPR.ApplySettings(); RefreshSettingsLabels(); }
        private void OnToggleFps() { GameSettingsAndPR.ShowFps = !GameSettingsAndPR.ShowFps; RefreshSettingsLabels(); }
        private void OnToggleInvertY() { GameSettingsAndPR.InvertCameraY = !GameSettingsAndPR.InvertCameraY; RefreshSettingsLabels(); }

        private GameObject CreateOverlayBase(string name, RectTransform root, Vector2 cardSize, out RectTransform cardOut)
        {
            var overlay = CreatePanel(name, root, new Color(0.02f, 0.04f, 0.09f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            cardOut = CreateCard("Card", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize, AccentCyan);
            return overlay.gameObject;
        }

        private Text CreateMenuButton(RectTransform parent, string label, Vector2 pos, Vector2 size, Color bgColor, Color txtColor, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreatePanel("Btn_" + label, parent, bgColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            rect.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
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

            CreatePanel("Bg", rt, new Color(0.18f, 0.24f, 0.34f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
            go.AddComponent<Image>().color = color;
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
