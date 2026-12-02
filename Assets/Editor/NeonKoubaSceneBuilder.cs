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
    /// <summary>
    /// Automatically builds the complete playable Neon Kouba Flying Tesla Roadster Taxi scene,
    /// saves all batched city meshes as persistent assets, wires all prefabs/components,
    /// and sets NeonKoubaCity.unity + SampleScene.unity ready for immediate Play mode.
    /// </summary>
    [InitializeOnLoad]
    public static class NeonKoubaSceneBuilder
    {
        private const string CityScenePath = "Assets/Scenes/NeonKoubaCity.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string MeshesAssetPath = "Assets/Generated/NeonKoubaCityMeshes.asset";
        private const int SceneBuildVersion = 8;
        private const string SceneBuildVersionKey = "TaxiRunner_SceneBuildVersion";

        static NeonKoubaSceneBuilder()
        {
            if (EditorPrefs.GetInt(SceneBuildVersionKey, 0) >= SceneBuildVersion && File.Exists(CityScenePath))
                return;

            EditorApplication.delayCall += TryAutoBuildOnce;
        }

        private static void TryAutoBuildOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
                return;

            if (EditorPrefs.GetInt(SceneBuildVersionKey, 0) >= SceneBuildVersion && File.Exists(CityScenePath))
                return;

            // Wait until FBX models are imported
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/TeslaRoadsterTaxi.fbx") == null)
                return;

            EditorPrefs.SetInt(SceneBuildVersionKey, SceneBuildVersion);
            BuildSceneInternal(openCityScene: true);
        }

        private sealed class ModelsReadyPostprocessor : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
            {
                if (EditorPrefs.GetInt(SceneBuildVersionKey, 0) >= SceneBuildVersion && File.Exists(CityScenePath))
                    return;

                for (int i = 0; i < importedAssets.Length; i++)
                {
                    if (importedAssets[i].EndsWith("TeslaRoadsterTaxi.fbx"))
                    {
                        EditorApplication.delayCall += TryAutoBuildOnce;
                        break;
                    }
                }
            }
        }

        [MenuItem("Taxi Runner/Build City Scene")]
        public static void BuildFromMenu()
        {
            EditorPrefs.SetInt(SceneBuildVersionKey, SceneBuildVersion);
            BuildSceneInternal(openCityScene: true);
        }

        [MenuItem("Taxi Runner/Force Rebuild Scene")]
        public static void ForceRebuildFromMenu()
        {
            EditorPrefs.SetInt(SceneBuildVersionKey, SceneBuildVersion);
            BuildSceneInternal(openCityScene: true);
        }

        public static void BuildSceneInternal(bool openCityScene)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
                AssetDatabase.CreateFolder("Assets", "Generated");

            // 1. Create / Refresh URP Material Palette
            CityMaterialsPalette palette = CityMaterialsPalette.CreateOrLoadEditorPalette();

            // 2. Load Blender-exported FBX models
            GameObject teslaModel      = LoadModel("TeslaRoadsterTaxi.fbx");
            GameObject passengerModel  = LoadModel("PassengerLowPoly.fbx");
            GameObject landingPadModel = LoadModel("LandingPad.fbx");
            GameObject trafficCarModel = LoadModel("TrafficCar.fbx");
            GameObject patrolDroneModel= LoadModel("PatrolDrone.fbx");
            GameObject boostRingModel  = LoadModel("BoostRing.fbx");
            GameObject skyBridgeModel  = LoadModel("SkyBridgeArch.fbx");
            GameObject holoGateModel   = LoadModel("HoloGateObstacle.fbx");
            GameObject roadBarrierModel= LoadModel("RoadBarrier.fbx");
            GameObject stopShelterModel= LoadModel("TaxiStopShelter.fbx");
            GameObject palmTreeModel   = LoadModel("PalmTreeLowPoly.fbx");
            GameObject parkTreeModel   = LoadModel("ParkTreeLowPoly.fbx");
            GameObject stuntRampModel  = LoadModel("StuntRamp.fbx");
            GameObject starshipModel   = LoadModel("StarshipMonument.fbx");
            GameObject archBridgeModel = LoadModel("CyberArchBridge.fbx");
            GameObject billboardModel  = LoadModel("BillboardSign.fbx");
            GameObject cabanaModel     = LoadModel("BeachCabana.fbx");
            GameObject jumpWallModel   = LoadModel("JumpWallObstacle.fbx");
            GameObject beamGantryModel = LoadModel("OverheadBeamObstacle.fbx");

            GameObject[] buildings =
            {
                LoadModel("Building_NeoTower.fbx"),
                LoadModel("Building_TerraceBlock.fbx"),
                LoadModel("Building_CyberDome.fbx"),
                LoadModel("Building_TwinSpire.fbx"),
                LoadModel("Building_HoloBillboardTower.fbx"),
                LoadModel("Building_MegaArcology.fbx"),
            };

            // 3. New Clean Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Lighting, Cyber Twilight Skybox, Fog & URP Post-Processing Volume
            SetupLightingAndEnvironment(palette);

            // 5. Generate Neon Kouba City & Persist Combined Chunk Meshes
            var cityGo = new GameObject("NeonKouba_City");
            var cityGen = cityGo.AddComponent<NeonKoubaCityGenerator>();
            cityGen.palette = palette;
            cityGen.buildingModels = buildings;
            cityGen.skyBridgeModel = skyBridgeModel;
            cityGen.holoGateModel = holoGateModel;
            cityGen.palmTreeModel = palmTreeModel;
            cityGen.parkTreeModel = parkTreeModel;
            cityGen.stuntRampModel = stuntRampModel;
            cityGen.starshipMonumentModel = starshipModel;
            cityGen.cyberArchBridgeModel = archBridgeModel;
            cityGen.billboardSignModel = billboardModel;
            cityGen.beachCabanaModel = cabanaModel;
            cityGen.jumpWallModel = jumpWallModel;
            cityGen.overheadBeamModel = beamGantryModel;

            List<Mesh> chunkMeshes = cityGen.BuildCity(seed: 2099);
            SaveMeshesContainer(chunkMeshes);

            // 6. Build Flying Tesla Roadster Player Rig
            FlyingTeslaController playerCtrl = BuildPlayerRig(teslaModel, palette);

            // 7. Build Chase Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.4f;
            cam.farClipPlane = 1850f;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            var flightCam = camGo.AddComponent<DynamicFlightCamera>();
            flightCam.target = playerCtrl;
            camGo.transform.position = playerCtrl.transform.position + new Vector3(0f, 4f, -11f);
            camGo.transform.LookAt(playerCtrl.transform.position + Vector3.forward * 10f);

            // 8. Build Managers (Audio, HUD, Missions, Obstacles, GameManager)
            var systemsRoot = new GameObject("GameSystems");

            var audioMgr = systemsRoot.AddComponent<ProceduralAudioManager>();
            var hud      = systemsRoot.AddComponent<TaxiHUD>();
            flightCam.hud = hud;
            var missions = systemsRoot.AddComponent<TaxiMissionManager>();
            var obstacles= systemsRoot.AddComponent<WorldObstaclesManager>();
            var gm       = systemsRoot.AddComponent<GameManager>();

            missions.city = cityGen;
            missions.palette = palette;
            missions.player = playerCtrl;
            missions.audioMgr = audioMgr;
            missions.hud = hud;
            missions.landingPadModel = landingPadModel;
            missions.passengerModel = passengerModel;
            missions.stopShelterModel = stopShelterModel;

            obstacles.city = cityGen;
            obstacles.palette = palette;
            obstacles.player = playerCtrl;
            obstacles.missions = missions;
            obstacles.hud = hud;
            obstacles.trafficCarModel = trafficCarModel;
            obstacles.patrolDroneModel = patrolDroneModel;
            obstacles.boostRingModel = boostRingModel;
            obstacles.roadBarrierModel = roadBarrierModel;
            obstacles.jumpWallModel = jumpWallModel;
            obstacles.overheadBeamModel = beamGantryModel;

            hud.player = playerCtrl;
            hud.missions = missions;
            hud.gameManager = gm;
            hud.palette = palette;

            gm.player = playerCtrl;
            gm.missions = missions;
            gm.hud = hud;
            gm.flightCam = flightCam;
            gm.palette = palette;
            gm.spawnPosition = new Vector3(0f, 0.25f, -40f);

            // 9. Save Scenes & Configure Build Settings
            EditorSceneManager.SaveScene(scene, CityScenePath);
            EditorSceneManager.SaveScene(scene, SampleScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CityScenePath, true),
                new EditorBuildSettingsScene(SampleScenePath, true)
            };

            if (openCityScene)
                EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[NeonKouba] Scene built successfully! Stops: {cityGen.stops.Count}, Chunk Meshes saved: {chunkMeshes.Count}");
        }

        private static GameObject LoadModel(string fileName)
        {
            string path = "Assets/Models/" + fileName;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                Debug.LogWarning($"[NeonKouba] Model not found at {path}");
            return go;
        }

        private static void SaveMeshesContainer(List<Mesh> meshes)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(MeshesAssetPath) != null)
                AssetDatabase.DeleteAsset(MeshesAssetPath);

            var container = ScriptableObject.CreateInstance<CityMeshContainer>();
            container.meshes = meshes;
            AssetDatabase.CreateAsset(container, MeshesAssetPath);

            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i] != null)
                    AssetDatabase.AddObjectToAsset(meshes[i], container);
            }
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
        }

        private static FlyingTeslaController BuildPlayerRig(GameObject teslaModel, CityMaterialsPalette palette)
        {
            var playerGo = new GameObject("TeslaRoadster_Player");
            playerGo.transform.position = new Vector3(0f, 0.25f, -40f);

            var rb = playerGo.AddComponent<Rigidbody>();
            rb.useGravity = false;

            var col = playerGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.92f, 0f);
            col.size = new Vector3(2.05f, 0.85f, 4.30f);

            var ctrl = playerGo.AddComponent<FlyingTeslaController>();

            GameObject visual;
            if (teslaModel != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(teslaModel, playerGo.transform);
                visual.name = "VisualModel";
                palette.ApplyToHierarchy(visual);
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "VisualModel";
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(playerGo.transform, false);
                visual.transform.localScale = new Vector3(2f, 1f, 4.5f);
            }

            ctrl.visualModel = visual.transform;
            ctrl.wheels = new[]
            {
                FindChildRecursive(visual.transform, "Wheel_FL"),
                FindChildRecursive(visual.transform, "Wheel_FR"),
                FindChildRecursive(visual.transform, "Wheel_RL"),
                FindChildRecursive(visual.transform, "Wheel_RR"),
            };
            ctrl.hoverJets = new[]
            {
                FindChildRecursive(visual.transform, "HoverJet_FL"),
                FindChildRecursive(visual.transform, "HoverJet_FR"),
                FindChildRecursive(visual.transform, "HoverJet_RL"),
                FindChildRecursive(visual.transform, "HoverJet_RR"),
            };
            ctrl.boostFlames = new[]
            {
                FindChildRecursive(visual.transform, "BoostFlame_0"),
                FindChildRecursive(visual.transform, "BoostFlame_1"),
                FindChildRecursive(visual.transform, "BoostFlame_2"),
                FindChildRecursive(visual.transform, "BoostFlame_3"),
            };

            // Add cyan wingtip trails
            var trailL = CreateTrail(visual.transform, "WingTrail_L", new Vector3(-0.92f, 0.95f, -2.15f), palette.neonCyan);
            var trailR = CreateTrail(visual.transform, "WingTrail_R", new Vector3( 0.92f, 0.95f, -2.15f), palette.neonCyan);
            ctrl.wingTrails = new[] { trailL, trailR };

            return ctrl;
        }

        private static TrailRenderer CreateTrail(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.42f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.sharedMaterial = mat;
            tr.emitting = false;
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

        private static void SetupLightingAndEnvironment(CityMaterialsPalette palette)
        {
            // Bright sunny GTA-style daylight
            var lightGo = new GameObject("Sun_BrightDay");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.00f, 0.97f, 0.90f);
            light.intensity = 1.75f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Bright clear daylight ambient + airy sky-blue horizon fog
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.66f, 0.78f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.34f, 0.38f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.82f, 0.97f);
            RenderSettings.fogStartDistance = 420f;
            RenderSettings.fogEndDistance = 2100f;

            // Bright Clear Azure Procedural Skybox
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                const string skyPath = "Assets/Materials/Mat_NeonKoubaSky.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.045f);
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.65f);
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.38f, 0.68f, 0.98f));
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.56f, 0.72f, 0.86f));
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.38f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            // Global URP Post-Processing Volume
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile != null)
            {
                var volGo = new GameObject("Global Volume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = profile;
            }
        }
    }
}
#endif
