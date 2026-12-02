#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeonKouba.Editor
{
    /// <summary>
    /// One-click Exporter Window & menu items for Windows Standalone (.exe) and Web (WebGL).
    /// Configures WebGL decompression fallback & generates a local HTTP test script.
    /// </summary>
    public sealed class GameExporter : EditorWindow
    {
        private const string CityScenePath = "Assets/Scenes/NeonKoubaCity.unity";

        [MenuItem("Taxi Runner/Export/Fenêtre d'Export (Web & EXE)...")]
        public static void ShowWindow()
        {
            var win = GetWindow<GameExporter>("Export Neo City Taxi");
            win.minSize = new Vector2(440f, 290f);
            win.Show();
        }

        [MenuItem("Taxi Runner/Export/Build Windows (.exe)")]
        public static void BuildWindowsExe()
        {
            EnsureSceneReady();
            string outDir = Path.GetFullPath("Builds/Windows");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "NeoCityTaxi.exe");

            PlayerSettings.productName = "Neo City 2099 - Tesla Roadster Taxi";
            PlayerSettings.companyName = "TaxiRunner";
            PlayerSettings.defaultIsNativeResolution = true;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CityScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Export Windows (.exe) réussi !",
                    $"L'exécutable a été généré :\n{exePath}", "Ouvrir le dossier");
                EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                EditorUtility.DisplayDialog("Erreur Export Windows",
                    $"Le build a échoué ({report.summary.result}). Consultez la Console.", "OK");
            }
        }

        [MenuItem("Taxi Runner/Export/Build Web (WebGL)")]
        public static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Module WebGL manquant",
                    "Le module 'WebGL Build Support' n'est pas installé dans cette version de Unity.\n\n" +
                    "Pour l'installer :\n" +
                    "1. Ouvrez Unity Hub -> Installs\n" +
                    "2. Cliquez sur la roue crantée de Unity 6000.6.8f1 -> Add Modules\n" +
                    "3. Cochez 'WebGL Build Support' et installez-le,\n" +
                    "4. Relancez ensuite cet export Web !", "Compris");
                return;
            }

            EnsureSceneReady();
            string outDir = Path.GetFullPath("Builds/WebGL");
            Directory.CreateDirectory(outDir);

            PlayerSettings.productName = "Neo City 2099 - Tesla Roadster Taxi";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CityScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                string batPath = Path.Combine(outDir, "lancer_jeu_web.bat");
                File.WriteAllText(batPath,
                    "@echo off\r\n" +
                    "echo Lancement du serveur Web local sur http://localhost:8000 ...\r\n" +
                    "start http://localhost:8000\r\n" +
                    "python -m http.server 8000\r\n");

                EditorUtility.DisplayDialog("Export WebGL réussi !",
                    $"Le build Web a été généré dans :\n{outDir}\n\nDouble-cliquez sur 'lancer_jeu_web.bat' pour tester dans votre navigateur !", "Ouvrir le dossier");
                EditorUtility.RevealInFinder(outDir);
            }
            else
            {
                EditorUtility.DisplayDialog("Erreur Export WebGL",
                    $"Le build WebGL a échoué ({report.summary.result}). Consultez la Console.", "OK");
            }
        }

        private static void EnsureSceneReady()
        {
            if (!File.Exists(CityScenePath))
                NeonKoubaSceneBuilder.BuildSceneInternal(openCityScene: true);
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Neo City 2099 — Exportateur Web & Windows (.exe)", EditorStyles.boldLabel);
            GUILayout.Space(6);

            bool winSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            bool webSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            EditorGUILayout.HelpBox(
                $"• Windows 64-bit (.exe) : {(winSupported ? "Prêt" : "Module manquant")}\n" +
                $"• Web (WebGL) : {(webSupported ? "Prêt" : "Module WebGL à installer dans Unity Hub -> Add Modules")}",
                MessageType.Info);

            GUILayout.Space(10);
            if (GUILayout.Button("Exporter en Windows (.exe)  ->  Builds/Windows/NeoCityTaxi.exe", GUILayout.Height(38)))
                BuildWindowsExe();

            GUILayout.Space(6);
            if (GUILayout.Button("Exporter en Web (WebGL)  ->  Builds/WebGL/", GUILayout.Height(38)))
                BuildWebGL();

            GUILayout.Space(10);
            if (GUILayout.Button("Ouvrir le dossier Builds/", GUILayout.Height(28)))
            {
                string buildsDir = Path.GetFullPath("Builds");
                Directory.CreateDirectory(buildsDir);
                EditorUtility.RevealInFinder(buildsDir);
            }
        }
    }
}
#endif
