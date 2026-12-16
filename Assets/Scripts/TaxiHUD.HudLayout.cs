using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NeonKouba
{
    public sealed partial class TaxiHUD
    {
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
            _radarTargetIcon.GetComponent<Image>().color = missions.Phase == MissionPhase.DeliveringPassenger ? AccentGold : AccentCyan;

            UpdateRadarTierIndicator(tPos.y - pPos.y);
            UpdateRadarWaitingDots(missions.AllStops, invCityHalf * radarHalfPx);
        }

        private void UpdateRadarTierIndicator(float dy)
        {
            if (_radarTierArrow == null) return;
            _radarTierArrow.gameObject.SetActive(missions.ShiftActive);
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

        private void UpdateRadarWaitingDots(IReadOnlyList<TaxiStopInfo> allStops, float radarScale)
        {
            if (allStops == null) return;
            EnsureRadarDots(allStops.Count);
            for (int i = 0; i < allStops.Count; i++)
            {
                bool waiting = missions.ShiftActive && missions.IsStopWaitingPassenger(allStops[i].id);
                _radarWaitingDots[i].gameObject.SetActive(waiting);
                if (!waiting) continue;
                Vector3 sp = allStops[i].position;
                _radarWaitingDots[i].anchoredPosition = new Vector2(sp.x * radarScale, sp.z * radarScale);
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
            RectTransform hudRt = CreateHudRoot(root);
            BuildTopHudCards(hudRt);
            BuildRadarCard(hudRt);
            BuildBottomHudCards(hudRt);

            _toastText = CreateText("Toast", root, "", 34, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter, new Vector2(0f, 185f), new Vector2(920f, 60f));
            _toastText.gameObject.SetActive(false);
            BuildOverlays(root);
        }

        private RectTransform CreateHudRoot(RectTransform root)
        {
            var hudRootGo = new GameObject("GameplayHUD_Root");
            hudRootGo.transform.SetParent(root, false);
            var hudRt = hudRootGo.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;
            _gameplayHudRoot = hudRootGo;
            return hudRt;
        }

        private void BuildTopHudCards(RectTransform hudRt)
        {
            var tl = CreateCard("TopLeft", hudRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -92f), new Vector2(400f, 148f), AccentGold);
            _shiftTimerText = CreateText("ShiftTimer", tl, "02:30", 42, FontStyle.Bold, AccentGold, TextAnchor.UpperLeft, new Vector2(-180f, 44f), new Vector2(180f, 48f), new Vector2(0f, 0.5f));
            _creditsText    = CreateText("Credits", tl, "0 CR", 32, FontStyle.Bold, new Color(0.28f, 1f, 0.55f), TextAnchor.UpperRight, new Vector2(180f, 42f), new Vector2(180f, 42f), new Vector2(1f, 0.5f));
            _tripsComboText = CreateText("Trips", tl, "COURSES : 0   •   COMBO x1", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, new Vector2(-180f, -6f), new Vector2(360f, 28f), new Vector2(0f, 0.5f));
            _prBadgeText    = CreateText("PRBadge", tl, "PR : 0 CR", 16, FontStyle.Bold, AccentGold, TextAnchor.LowerRight, new Vector2(180f, -48f), new Vector2(180f, 24f), new Vector2(1f, 0.5f));
            _fpsText        = CreateText("FPS", tl, "60 FPS", 16, FontStyle.Bold, AccentCyan, TextAnchor.LowerLeft, new Vector2(-180f, -48f), new Vector2(120f, 24f), new Vector2(0f, 0.5f));

            var tc = CreateCard("TopCenter", hudRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(740f, 100f), AccentCyan);
            _objectiveTitleText = CreateText("ObjTitle", tc, "NEO CITY TAXI", 24, FontStyle.Bold, AccentCyan, TextAnchor.MiddleCenter, new Vector2(0f, 20f), new Vector2(710f, 34f));
            _objectiveSubText   = CreateText("ObjSub", tc, "...", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -10f), new Vector2(710f, 28f));

            var fareBg = CreatePanel("FareBg", tc, new Color(0.15f, 0.20f, 0.28f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(680f, 10f));
            _fareBarFill = CreateFillBar("FareFill", fareBg, new Color(0.20f, 0.96f, 0.55f));
        }

        private void BuildRadarCard(RectTransform hudRt)
        {
            _radarRoot = CreateCard("Radar", hudRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 148f), new Vector2(228f, 238f), AccentCyan);
            CreatePanel("RadarOceanS", _radarRoot, new Color(0.06f, 0.45f, 0.72f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(204f, 30f));
            CreatePanel("RadarOceanW", _radarRoot, new Color(0.06f, 0.45f, 0.72f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-88f, 0f), new Vector2(26f, 198f));
            CreatePanel("RadarPark",   _radarRoot, new Color(0.14f, 0.60f, 0.28f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, -20f), new Vector2(24f, 20f));
            _radarTargetIcon = CreatePanel("TargetBlip", _radarRoot, AccentGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            _radarPlayerIcon = CreatePanel("PlayerBlip", _radarRoot, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 15f));
            CreateText("RadarLbl", _radarRoot, "RADAR NEO CITY", 13, FontStyle.Bold, AccentCyan, TextAnchor.UpperCenter, new Vector2(0f, 102f), new Vector2(200f, 20f));
            _radarTierArrow = CreateText("RadarTier", _radarRoot, "• MÊME ÉTAGE", 12, FontStyle.Bold, Color.white, TextAnchor.LowerCenter, new Vector2(0f, -104f), new Vector2(215f, 20f));
        }

        private void BuildBottomHudCards(RectTransform hudRt)
        {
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

            var hintBg = CreatePanel("ControlHintBar", hudRt, new Color(0.04f, 0.08f, 0.14f, 0.72f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(980f, 30f));
            _controlHintBar = CreateText("HintTxt", hintBg, "", 14, FontStyle.Bold, new Color(0.85f, 0.94f, 1f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(960f, 26f));
        }
    }
}
