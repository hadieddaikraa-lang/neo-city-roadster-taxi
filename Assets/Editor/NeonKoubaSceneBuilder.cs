#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NeonKouba.Editor
{
    internal sealed class ModelsReadyPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (NeonKoubaSceneBuilder.IsUpToDate()) return;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                if (!importedAssets[i].EndsWith("TeslaRoadsterTaxi.fbx")) continue;
                EditorApplication.delayCall += NeonKoubaSceneBuilder.TryAutoBuildOnce;
                break;
            }
        }
    }

    /// <summary>
    /// Automatically builds the NEO CITY 2099 scene, persists batched city meshes,
    /// wires all prefabs/components, and configures NeonKoubaCity.unity for immediate Play mode.
    /// </summary>
    [InitializeOnLoad]
    public static class NeonKoubaSceneBuilder
    {
        private const string CityScenePath = "Assets/Scenes/NeonKoubaCity.unity";
        private const string MeshesAssetPath = "Assets/Generated/NeonKoubaCityMeshes.asset";
        private const int SceneBuildVersion = 9;
        private const string SceneBuildVersionKey = "TaxiRunner_SceneBuildVersion";

        private struct ScenePrefabs
        {
            public GameObject tesla, passenger, landingPad, trafficCar, patrolDrone, boostRing;
            public GameObject skyBridge, holoGate, roadBarrier, stopShelter, palmTree, parkTree;
            public GameObject stuntRamp, starship, archBridge, billboard, cabana, jumpWall, beamGantry;
            public GameObject[] buildings;
        }

        static NeonKoubaSceneBuilder()
        {
            if (!IsUpToDate()) EditorApplication.delayCall += TryAutoBuildOnce;
        }

        internal static bool IsUpToDate() =>
            EditorPrefs.GetInt(SceneBuildVersionKey, 0) >= SceneBuildVersion && File.Exists(CityScenePath);

        internal static void TryAutoBuildOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating || IsUpToDate()) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/TeslaRoadsterTaxi.fbx") == null) return;
            EditorPrefs.SetInt(SceneBuildVersionKey, SceneBuildVersion);
            BuildSceneInternal(openCityScene: true);
        }

        [MenuItem("Taxi Runner/Build City Scene")]
        public static void BuildFromMenu() => RebuildScene();

        [MenuItem("Taxi Runner/Force Rebuild Scene")]
        public static void ForceRebuildFromMenu() => RebuildScene();

        private static void RebuildScene()
        {
            EditorPrefs.SetInt(SceneBuildVersionKey, SceneBuildVersion);
            BuildSceneInternal(openCityScene: true);
        }

        public static void BuildSceneInternal(bool openCityScene)
        {
            EnsureFolders();
            CityMaterialsPalette palette = CityMaterialsPalette.CreateOrLoadEditorPalette();
            ScenePrefabs prefabs = LoadScenePrefabs();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndEnvironment();

            NeonKoubaCityGenerator cityGen = CreateCityObject(palette, prefabs);
            List<Mesh> chunkMeshes = cityGen.BuildCity(seed: 2099);
            SaveMeshesContainer(chunkMeshes);

            FlyingTeslaController playerCtrl = BuildPlayerRig(prefabs.tesla, palette);
            DynamicFlightCamera flightCam = CreateMainCamera(playerCtrl);
            WireGameSystems(cityGen, palette, playerCtrl, flightCam, prefabs);
            SaveCityScene(scene, openCityScene);

            Debug.Log($"[NeoCity] Scene built cleanly! Stops: {cityGen.stops.Count}, Chunk Meshes: {chunkMeshes.Count}");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        }

        private static ScenePrefabs LoadScenePrefabs() => new ScenePrefabs
        {
            tesla = LoadModel("TeslaRoadsterTaxi.fbx"),
            passenger = LoadModel("PassengerLowPoly.fbx"),
            landingPad = LoadModel("LandingPad.fbx"),
            trafficCar = LoadModel("TrafficCar.fbx"),
            patrolDrone = LoadModel("PatrolDrone.fbx"),
            boostRing = LoadModel("BoostRing.fbx"),
            skyBridge = LoadModel("SkyBridgeArch.fbx"),
            holoGate = LoadModel("HoloGateObstacle.fbx"),
            roadBarrier = LoadModel("RoadBarrier.fbx"),
            stopShelter = LoadModel("TaxiStopShelter.fbx"),
            palmTree = LoadModel("PalmTreeLowPoly.fbx"),
            parkTree = LoadModel("ParkTreeLowPoly.fbx"),
            stuntRamp = LoadModel("StuntRamp.fbx"),
            starship = LoadModel("StarshipMonument.fbx"),
            archBridge = LoadModel("CyberArchBridge.fbx"),
            billboard = LoadModel("BillboardSign.fbx"),
            cabana = LoadModel("BeachCabana.fbx"),
            jumpWall = LoadModel("JumpWallObstacle.fbx"),
            beamGantry = LoadModel("OverheadBeamObstacle.fbx"),
            buildings = new[]
            {
                LoadModel("Building_NeoTower.fbx"), LoadModel("Building_TerraceBlock.fbx"),
                LoadModel("Building_CyberDome.fbx"), LoadModel("Building_TwinSpire.fbx"),
                LoadModel("Building_HoloBillboardTower.fbx"), LoadModel("Building_MegaArcology.fbx")
            }
        };

        private static NeonKoubaCityGenerator CreateCityObject(CityMaterialsPalette palette, ScenePrefabs p)
        {
            var cityGo = new GameObject("NeonKouba_City");
            var cityGen = cityGo.AddComponent<NeonKoubaCityGenerator>();
            cityGen.palette = palette;
            cityGen.buildingModels = p.buildings;
            cityGen.skyBridgeModel = p.skyBridge;
            cityGen.holoGateModel = p.holoGate;
            cityGen.palmTreeModel = p.palmTree;
            cityGen.parkTreeModel = p.parkTree;
            cityGen.stuntRampModel = p.stuntRamp;
            cityGen.starshipMonumentModel = p.starship;
            cityGen.cyberArchBridgeModel = p.archBridge;
            cityGen.billboardSignModel = p.billboard;
            cityGen.beachCabanaModel = p.cabana;
            cityGen.jumpWallModel = p.jumpWall;
            cityGen.overheadBeamModel = p.beamGantry;
            return cityGen;
        }

        private static DynamicFlightCamera CreateMainCamera(FlyingTeslaController playerCtrl)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.4f;
            cam.farClipPlane = 1850f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var flightCam = camGo.AddComponent<DynamicFlightCamera>();
            flightCam.target = playerCtrl;
            camGo.transform.position = playerCtrl.transform.position + new Vector3(0f, 4f, -11f);
            camGo.transform.LookAt(playerCtrl.transform.position + Vector3.forward * 10f);
            return flightCam;
        }

        private static void WireGameSystems(NeonKoubaCityGenerator cityGen, CityMaterialsPalette palette, FlyingTeslaController playerCtrl, DynamicFlightCamera flightCam, ScenePrefabs p)
        {
            var root = new GameObject("GameSystems");
            var audioMgr = root.AddComponent<ProceduralAudioManager>();
            var hud = root.AddComponent<TaxiHUD>();
            flightCam.hud = hud;
            var missions = root.AddComponent<TaxiMissionManager>();
            var obstacles = root.AddComponent<WorldObstaclesManager>();
            var gm = root.AddComponent<GameManager>();

            missions.city = cityGen; missions.palette = palette; missions.player = playerCtrl;
            missions.audioMgr = audioMgr; missions.hud = hud;
            missions.landingPadModel = p.landingPad; missions.passengerModel = p.passenger; missions.stopShelterModel = p.stopShelter;

            obstacles.city = cityGen; obstacles.palette = palette; obstacles.player = playerCtrl;
            obstacles.missions = missions; obstacles.hud = hud;
            obstacles.trafficCarModel = p.trafficCar; obstacles.patrolDroneModel = p.patrolDrone;
            obstacles.boostRingModel = p.boostRing; obstacles.roadBarrierModel = p.roadBarrier;
            obstacles.jumpWallModel = p.jumpWall; obstacles.overheadBeamModel = p.beamGantry;

            hud.player = playerCtrl; hud.missions = missions; hud.gameManager = gm; hud.palette = palette;
            gm.player = playerCtrl; gm.missions = missions; gm.hud = hud; gm.flightCam = flightCam;
            gm.palette = palette; gm.spawnPosition = new Vector3(0f, 0.25f, -40f);
        }

        private static void SaveCityScene(Scene scene, bool openCityScene)
        {
            EditorSceneManager.SaveScene(scene, CityScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CityScenePath, true) };
            if (openCityScene) EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static GameObject LoadModel(string fileName)
        {
            string path = "Assets/Models/" + fileName;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning($"[NeoCity] Model not found at {path}");
            return go;
        }

        private static void SaveMeshesContainer(List<Mesh> meshes)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(MeshesAssetPath) != null) AssetDatabase.DeleteAsset(MeshesAssetPath);
            var container = ScriptableObject.CreateInstance<CityMeshContainer>();
            container.meshes = meshes;
            AssetDatabase.CreateAsset(container, MeshesAssetPath);
            for (int i = 0; i < meshes.Count; i++)
                if (meshes[i] != null) AssetDatabase.AddObjectToAsset(meshes[i], container);
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
        }

        private static FlyingTeslaController BuildPlayerRig(GameObject teslaModel, CityMaterialsPalette palette)
        {
            var playerGo = new GameObject("TeslaRoadster_Player");
            playerGo.transform.position = new Vector3(0f, 0.25f, -40f);
            playerGo.AddComponent<Rigidbody>().useGravity = false;
            var col = playerGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.92f, 0f);
            col.size = new Vector3(2.05f, 0.85f, 4.30f);

            var ctrl = playerGo.AddComponent<FlyingTeslaController>();
            GameObject visual = InstantiateCarVisual(teslaModel, playerGo.transform, palette);
            ctrl.visualModel = visual.transform;
            ctrl.wheels = new[] { FindChildRecursive(visual.transform, "Wheel_FL"), FindChildRecursive(visual.transform, "Wheel_FR"), FindChildRecursive(visual.transform, "Wheel_RL"), FindChildRecursive(visual.transform, "Wheel_RR") };
            ctrl.hoverJets = new[] { FindChildRecursive(visual.transform, "HoverJet_FL"), FindChildRecursive(visual.transform, "HoverJet_FR"), FindChildRecursive(visual.transform, "HoverJet_RL"), FindChildRecursive(visual.transform, "HoverJet_RR") };
            ctrl.boostFlames = new[] { FindChildRecursive(visual.transform, "BoostFlame_0"), FindChildRecursive(visual.transform, "BoostFlame_1"), FindChildRecursive(visual.transform, "BoostFlame_2"), FindChildRecursive(visual.transform, "BoostFlame_3") };
            ctrl.wingTrails = new[] { CreateTrail(visual.transform, "WingTrail_L", new Vector3(-0.92f, 0.95f, -2.15f), palette.neonCyan), CreateTrail(visual.transform, "WingTrail_R", new Vector3(0.92f, 0.95f, -2.15f), palette.neonCyan) };
            return ctrl;
        }

        private static GameObject InstantiateCarVisual(GameObject teslaModel, Transform parent, CityMaterialsPalette palette)
        {
            if (teslaModel != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(teslaModel, parent);
                visual.name = "VisualModel";
                palette.ApplyToHierarchy(visual);
                return visual;
            }
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.name = "VisualModel";
            Object.DestroyImmediate(fallback.GetComponent<Collider>());
            fallback.transform.SetParent(parent, false);
            fallback.transform.localScale = new Vector3(2f, 1f, 4.5f);
            return fallback;
        }

        private static TrailRenderer CreateTrail(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.42f; tr.startWidth = 0.22f; tr.endWidth = 0.02f; tr.sharedMaterial = mat; tr.emitting = false;
            return tr;
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        private static void SetupLightingAndEnvironment()
        {
            var light = new GameObject("Sun_BrightDay").AddComponent<Light>();
            light.type = LightType.Directional; light.color = new Color(1f, 0.97f, 0.90f); light.intensity = 1.75f; light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.66f, 0.78f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.34f, 0.38f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.82f, 0.97f);
            RenderSettings.fogStartDistance = 420f; RenderSettings.fogEndDistance = 2100f;

            ConfigureSkyAndPostProcessing();
        }

        private static void ConfigureSkyAndPostProcessing()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                const string skyPath = "Assets/Materials/Mat_NeonKoubaSky.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.045f);
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.65f);
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.38f, 0.68f, 0.98f));
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.56f, 0.72f, 0.86f));
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.38f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile == null) return;
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;
        }
    }
}
#endif
