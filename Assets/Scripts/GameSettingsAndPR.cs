using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// Persistent player settings (Paramètres) and Personal Records (PR) backed by PlayerPrefs
    /// for both Windows standalone (.exe) and WebGL builds.
    /// </summary>
    public static class GameSettingsAndPR
    {
        private const string KeyVolume       = "NK_MasterVolume";
        private const string KeyMouseSens    = "NK_MouseSens";
        private const string KeyGamepadSens  = "NK_GamepadSens";
        private const string KeyQuality      = "NK_QualityLevel";
        private const string KeyShowFps      = "NK_ShowFps";
        private const string KeyInvertY      = "NK_InvertCamY";
        private const string KeyCarColor     = "NK_CarColorIndex";

        private const string KeyBestCredits  = "NK_PR_BestCredits";
        private const string KeyBestTrips    = "NK_PR_BestTrips";
        private const string KeyBestCombo    = "NK_PR_BestCombo";
        private const string KeyTopSpeed     = "NK_PR_TopSpeed";
        private const string KeyTotalRolls   = "NK_PR_TotalRolls";
        private const string KeyTotalJumps   = "NK_PR_TotalJumps";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyVolume, 0.8f);
            set { PlayerPrefs.SetFloat(KeyVolume, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeyMouseSens, 0.22f);
            set { PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.05f, 0.80f)); PlayerPrefs.Save(); }
        }

        public static float GamepadSensitivity
        {
            get => PlayerPrefs.GetFloat(KeyGamepadSens, 135f);
            set { PlayerPrefs.SetFloat(KeyGamepadSens, Mathf.Clamp(value, 40f, 300f)); PlayerPrefs.Save(); }
        }

        public static int QualityLevel
        {
            get => PlayerPrefs.GetInt(KeyQuality, 2); // 0 = Bas, 1 = Moyen, 2 = Élevé
            set { PlayerPrefs.SetInt(KeyQuality, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        public static bool ShowFps
        {
            get => PlayerPrefs.GetInt(KeyShowFps, 1) == 1;
            set { PlayerPrefs.SetInt(KeyShowFps, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool InvertCameraY
        {
            get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
            set { PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static int CarColorIndex
        {
            get => PlayerPrefs.GetInt(KeyCarColor, 0);
            set { PlayerPrefs.SetInt(KeyCarColor, ((value % 5) + 5) % 5); PlayerPrefs.Save(); }
        }

        private static readonly string[] CarColorNames =
        {
            "BLANC NACRÉ",
            "JAUNE TAXI",
            "CYAN CYBER",
            "ROUGE SPORT",
            "NOIR OBSIDIENNE"
        };

        private static readonly Color[] CarColors =
        {
            new Color(0.96f, 0.97f, 0.99f),
            new Color(1.00f, 0.78f, 0.04f),
            new Color(0.10f, 0.88f, 0.98f),
            new Color(0.92f, 0.14f, 0.16f),
            new Color(0.11f, 0.12f, 0.15f),
        };

        public static string GetCarColorName() => CarColorNames[CarColorIndex];

        public static void ApplyCarColor(CityMaterialsPalette palette)
        {
            if (palette == null || palette.taxiWhite == null) return;
            Color col = CarColors[CarColorIndex];
            if (palette.taxiWhite.HasProperty("_BaseColor")) palette.taxiWhite.SetColor("_BaseColor", col);
            if (palette.taxiWhite.HasProperty("_Color")) palette.taxiWhite.SetColor("_Color", col);
        }

        public static int BestCredits   => PlayerPrefs.GetInt(KeyBestCredits, 0);
        public static int BestTrips     => PlayerPrefs.GetInt(KeyBestTrips, 0);
        public static int BestCombo     => PlayerPrefs.GetInt(KeyBestCombo, 0);
        public static float TopSpeedKmh => PlayerPrefs.GetFloat(KeyTopSpeed, 0f);
        public static int TotalBarrelRolls => PlayerPrefs.GetInt(KeyTotalRolls, 0);
        public static int TotalObstacleJumps => PlayerPrefs.GetInt(KeyTotalJumps, 0);

        public static void ApplySettings()
        {
            AudioListener.volume = MasterVolume;
            int q = QualityLevel;
            QualitySettings.shadowDistance = q == 0 ? 45f : (q == 1 ? 90f : 160f);

            var cam = Object.FindAnyObjectByType<DynamicFlightCamera>();
            if (cam != null)
                cam.ApplyQualityAndSensitivity();
        }

        public static void RecordShiftResults(int credits, int trips, int maxCombo)
        {
            bool dirty = false;
            if (credits > BestCredits) { PlayerPrefs.SetInt(KeyBestCredits, credits); dirty = true; }
            if (trips > BestTrips)     { PlayerPrefs.SetInt(KeyBestTrips, trips); dirty = true; }
            if (maxCombo > BestCombo)  { PlayerPrefs.SetInt(KeyBestCombo, maxCombo); dirty = true; }
            if (dirty) PlayerPrefs.Save();
        }

        public static void RecordTopSpeed(float kmh)
        {
            if (kmh > TopSpeedKmh)
            {
                PlayerPrefs.SetFloat(KeyTopSpeed, kmh);
                PlayerPrefs.Save();
            }
        }

        public static void IncrementBarrelRolls()
        {
            PlayerPrefs.SetInt(KeyTotalRolls, TotalBarrelRolls + 1);
            PlayerPrefs.Save();
        }

        public static void IncrementObstacleJumps()
        {
            PlayerPrefs.SetInt(KeyTotalJumps, TotalObstacleJumps + 1);
            PlayerPrefs.Save();
        }

        public static void ResetRecords()
        {
            PlayerPrefs.DeleteKey(KeyBestCredits);
            PlayerPrefs.DeleteKey(KeyBestTrips);
            PlayerPrefs.DeleteKey(KeyBestCombo);
            PlayerPrefs.DeleteKey(KeyTopSpeed);
            PlayerPrefs.DeleteKey(KeyTotalRolls);
            PlayerPrefs.DeleteKey(KeyTotalJumps);
            PlayerPrefs.Save();
        }
    }
}
