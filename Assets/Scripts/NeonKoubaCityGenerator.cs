using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonKouba
{
    /// <summary>
    /// Builds the 2,400m x 2,400m sunny GTA-style NEO CITY 2099 metropolis across 3 full playable levels:
    /// Étage 0 (Y=0m), Étage 1 (Y=18m), and Étage 2 (Y=36m) spanning all 11 N-S and 11 E-W avenues,
    /// connected by 32 side-lane ramps, 20 Sky-Plazas per tier, 18 stunt ramps, ~64 stops, and propulsion obstacles.
    /// </summary>
    public sealed partial class NeonKoubaCityGenerator : MonoBehaviour
    {
        public const float CityHalfSize = 1200f;
        public const float ChunkSize = 200f;
        public const int GridChunks = 12;
        public const float SecondFloorHeight = 18f;
        public const float ThirdFloorHeight = 36f;

        [Header("Palette & Source Models")]
        public CityMaterialsPalette palette;
        public GameObject[] buildingModels;
        public GameObject skyBridgeModel;
        public GameObject holoGateModel;
        public GameObject palmTreeModel;
        public GameObject parkTreeModel;
        public GameObject stuntRampModel;
        public GameObject starshipMonumentModel;
        public GameObject cyberArchBridgeModel;
        public GameObject billboardSignModel;
        public GameObject beachCabanaModel;
        public GameObject jumpWallModel;
        public GameObject overheadBeamModel;

        [Header("Generated Gameplay Data")]
        public List<TaxiStopInfo> stops = new List<TaxiStopInfo>();
        public List<TrafficLaneInfo> trafficLanes = new List<TrafficLaneInfo>();
        public List<DroneOrbitInfo> droneOrbits = new List<DroneOrbitInfo>();
        public List<BoostRingInfo> boostRings = new List<BoostRingInfo>();
        public List<LaserGateInfo> laserGates = new List<LaserGateInfo>();
        public List<RoadBarrierInfo> roadBarriers = new List<RoadBarrierInfo>();
        public List<JumpHurdleInfo> jumpHurdles = new List<JumpHurdleInfo>();
        public List<MovingBeamInfo> movingBeams = new List<MovingBeamInfo>();

        private struct MeshBatchItem
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
        }

        private enum RoadType
        {
            SideStreet,
            MainAvenue,
            Expressway
        }

        private sealed class BuildContext
        {
            public Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> buckets;
            public Transform collidersRoot;
            public Mesh cubeMesh;
            public Material roadMat;
            public Material stripeWhite;
            public Material sidewalkMat;
            public Material medianYellow;
            public Material waterMat;
            public Material sandMat;
            public Material grassMat;
            public System.Random rng;
        }

        private static readonly float[] XRoads = { -830f, -660f, -450f, -290f, -120f, 0f, 180f, 350f, 510f, 730f, 950f };
        private static readonly float[] ZRoads = { -810f, -590f, -420f, -230f, -75f, 105f, 285f, 470f, 690f, 900f, 1070f };

        private static readonly RoadType[] XRoadTypes =
        {
            RoadType.MainAvenue, RoadType.SideStreet, RoadType.Expressway,
            RoadType.MainAvenue, RoadType.SideStreet, RoadType.Expressway, RoadType.MainAvenue,
            RoadType.SideStreet, RoadType.Expressway, RoadType.MainAvenue, RoadType.SideStreet
        };

        private static readonly RoadType[] ZRoadTypes =
        {
            RoadType.MainAvenue, RoadType.SideStreet, RoadType.Expressway,
            RoadType.MainAvenue, RoadType.SideStreet, RoadType.Expressway, RoadType.MainAvenue,
            RoadType.SideStreet, RoadType.Expressway, RoadType.MainAvenue, RoadType.SideStreet
        };

        private static readonly string[] CityDistricts =
        {
            "Centre Néon", "Corniche Océan", "Parc Central", "Spatioport",
            "Autoroute Orbitale", "Quartier Solaire", "Tour Apex", "District Cyber",
            "Plaza Étoile", "Promenade Vektor", "Dôme Nova", "Cité Zénith"
        };

        private static float GetRoadWidth(RoadType rt) => rt switch
        {
            RoadType.Expressway => 32f,
            RoadType.MainAvenue => 22f,
            _                   => 14f
        };

        public List<Mesh> BuildCity(int seed = 2099)
        {
            ResetPreviousCity();
            var collidersRoot = new GameObject("CityColliders").transform;
            collidersRoot.SetParent(transform, false);
            var chunksRoot = new GameObject("CityChunks").transform;
            chunksRoot.SetParent(transform, false);

            var ctx = CreateBuildContext(collidersRoot, seed);
            Vector3 diagStart = new Vector3(-830f, 0f, -590f);
            Vector3 diagEnd   = new Vector3( 730f, 0f,  900f);

            BuildLandmarksAndNetworks(ctx, diagStart, diagEnd);
            var roadsideCandidates = BuildAllCityBlocks(ctx, diagStart, diagEnd);
            AddAllThreeTierStops(ctx.buckets, ctx.cubeMesh, ctx.medianYellow, roadsideCandidates);
            FinalizeStopIds();

            PopulatePropulsionObstacles(ctx.rng, diagStart, diagEnd);
            PopulateTrafficLanes(ctx.rng);
            PopulateDroneOrbits(ctx.rng);

            return BakeSpatialChunks(ctx, chunksRoot);
        }

        private void ResetPreviousCity()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            stops.Clear();
            trafficLanes.Clear();
            droneOrbits.Clear();
            boostRings.Clear();
            laserGates.Clear();
            roadBarriers.Clear();
            jumpHurdles.Clear();
            movingBeams.Clear();
            if (palette != null) palette.BuildLookup();
        }

        private BuildContext CreateBuildContext(Transform collidersRoot, int seed)
        {
            return new BuildContext
            {
                buckets = new Dictionary<int, Dictionary<Material, List<MeshBatchItem>>>(),
                collidersRoot = collidersRoot,
                cubeMesh = GetPrimitiveCubeMesh(),
                roadMat = palette.roadDark,
                stripeWhite = palette.roadStripeWhite != null ? palette.roadStripeWhite : palette.taxiWhite,
                sidewalkMat = palette.sidewalkLight != null ? palette.sidewalkLight : palette.cityWhite,
                medianYellow = palette.taxiYellow,
                waterMat = palette.waterCyan != null ? palette.waterCyan : palette.neonCyan,
                sandMat = palette.sandWarm != null ? palette.sandWarm : palette.cityWhite,
                grassMat = palette.grassGreen != null ? palette.grassGreen : palette.cityAccentTeal,
                rng = new System.Random(seed)
            };
        }

        private void BuildLandmarksAndNetworks(BuildContext ctx, Vector3 diagStart, Vector3 diagEnd)
        {
            AddBoxVisualAndCollider(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.roadMat,
                new Vector3(170f, -1.0f, 195f), new Vector3(2120f, 2.0f, 2060f), addCollider: true);
            BuildCoastOceanAndPier(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.waterMat, ctx.sandMat, ctx.roadMat, ctx.sidewalkMat);
            BuildCentralParkAndLake(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.grassMat, ctx.waterMat, ctx.rng);
            BuildSpaceportDistrict(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.roadMat, ctx.stripeWhite);
            BuildCurvedOrbitalFreeway(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.roadMat, ctx.stripeWhite);
            BuildDiagonalBoulevard(ctx.buckets, ctx.cubeMesh, ctx.roadMat, ctx.medianYellow, ctx.stripeWhite, diagStart, diagEnd);
            BuildAsymmetricRoadMarkingsAndLights(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.stripeWhite, ctx.medianYellow, ctx.sidewalkMat);
            BuildMultiLevelNetworkAndRamps(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.roadMat, ctx.stripeWhite);
        }

        private List<TaxiStopInfo> BuildAllCityBlocks(BuildContext ctx, Vector3 diagStart, Vector3 diagEnd)
        {
            var candidates = new List<TaxiStopInfo>();
            for (int ix = 0; ix < XRoads.Length - 1; ix++)
            {
                for (int iz = 0; iz < ZRoads.Length - 1; iz++)
                    TryPopulateBlock(ctx, ix, iz, diagStart, diagEnd, candidates);
            }
            return candidates;
        }

        private void TryPopulateBlock(BuildContext ctx, int ix, int iz, Vector3 diagStart, Vector3 diagEnd, List<TaxiStopInfo> candidates)
        {
            float x0 = XRoads[ix] + GetRoadWidth(XRoadTypes[ix]) * 0.5f;
            float x1 = XRoads[ix + 1] - GetRoadWidth(XRoadTypes[ix + 1]) * 0.5f;
            float z0 = ZRoads[iz] + GetRoadWidth(ZRoadTypes[iz]) * 0.5f;
            float z1 = ZRoads[iz + 1] - GetRoadWidth(ZRoadTypes[iz + 1]) * 0.5f;
            float blockW = x1 - x0;
            float blockD = z1 - z0;
            if (blockW < 36f || blockD < 36f) return;

            float cx = (x0 + x1) * 0.5f;
            float cz = (z0 + z1) * 0.5f;
            if (IsInsidePark(cx, cz) || IsInsideSpaceport(cx, cz) || IsNearOrbitalFreeway(cx, cz, 42f)) return;
            if (DistancePointToSegmentXZ(new Vector3(cx, 0f, cz), diagStart, diagEnd) < 52f) return;

            AddBlockSidewalkAndProp(ctx, ix, iz, x0, z0, cx, cz, blockW, blockD, candidates);
            PlaceBlockBuilding(ctx, cx, cz, blockW, blockD);
        }

        private void AddBlockSidewalkAndProp(BuildContext ctx, int ix, int iz, float x0, float z0, float cx, float cz, float blockW, float blockD, List<TaxiStopInfo> candidates)
        {
            AddBoxVisualAndCollider(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, ctx.sidewalkMat,
                new Vector3(cx, 0.16f, cz), new Vector3(blockW, 0.32f, blockD), addCollider: false);
            AddBoxVisualAndCollider(ctx.buckets, ctx.collidersRoot, ctx.cubeMesh, palette.citySlate,
                new Vector3(cx, 0.10f, cz), new Vector3(blockW + 1.2f, 0.20f, blockD + 1.2f), addCollider: false);

            if ((Mathf.Abs(cx) < 120f || cz < -500f) && palmTreeModel != null)
                AddModelToChunks(ctx.buckets, palmTreeModel, new Vector3(x0 + 3.5f, 0.32f, z0 + 3.5f), Quaternion.Euler(0f, ctx.rng.Next(0, 360), 0f), Vector3.one);
            else if ((ix + iz) % 2 == 0)
                AddStreetlight(ctx.buckets, ctx.cubeMesh, new Vector3(x0 + 2.5f, 0.32f, z0 + 2.5f), new Vector3(-1.4f, 0f, -1.4f));

            if ((ix * 5 + iz * 3) % 6 != 0 || candidates.Count >= 20) return;

            float bayX = x0 - 4.0f;
            Vector3 bayPos = new Vector3(bayX, 0.10f, cz);
            AddMeshToChunk(ctx.buckets, bayPos, ctx.medianYellow, ctx.cubeMesh, Matrix4x4.TRS(bayPos, Quaternion.identity, new Vector3(6.0f, 0.06f, 14.0f)));
            string district = CityDistricts[(ix * 3 + iz * 7) % CityDistricts.Length];
            candidates.Add(new TaxiStopInfo { id = candidates.Count + 1, stopName = $"Arrêt {district} (Rue)", district = district, position = new Vector3(bayX, 0.18f, cz), tier = 0 });
        }

        private void PlaceBlockBuilding(BuildContext ctx, float cx, float cz, float blockW, float blockD)
        {
            if (buildingModels == null || buildingModels.Length == 0 || IsNearSkyPlazaOrRamp(cx, cz)) return;

            float distFromCenter = Mathf.Sqrt(cx * cx + cz * cz);
            int modelIdx = PickBuildingModelIndex(ctx.rng, distFromCenter, buildingModels.Length);
            GameObject modelPrefab = buildingModels[modelIdx];
            if (modelPrefab == null) return;

            float scaleXZ = Mathf.Clamp((Mathf.Min(blockW, blockD) - 10f) / 54f, 0.58f, 1.05f);
            float scaleY = 0.72f + (float)ctx.rng.NextDouble() * 0.58f;
            if (IsNearElevatedCorridor(cx, cz)) scaleY = Mathf.Min(scaleY, 0.48f);

            Vector3 bPos = new Vector3(cx, 0.32f, cz);
            Quaternion bRot = Quaternion.Euler(0f, ctx.rng.Next(0, 4) * 90f, 0f);
            Vector3 bScale = new Vector3(scaleXZ, scaleY, scaleXZ);
            AddModelToChunks(ctx.buckets, modelPrefab, bPos, bRot, bScale);
            AddBuildingColliders(ctx.collidersRoot, modelPrefab.name, bPos, bRot, bScale);
        }

        private void FinalizeStopIds()
        {
            for (int i = 0; i < stops.Count; i++)
            {
                TaxiStopInfo s = stops[i];
                s.id = i;
                stops[i] = s;
            }
        }

        private List<Mesh> BakeSpatialChunks(BuildContext ctx, Transform chunksRoot)
        {
            var createdMeshes = new List<Mesh>();
            foreach (var chunkEntry in ctx.buckets)
            {
                int cx = chunkEntry.Key / 100 - 10;
                int cz = (chunkEntry.Key % 100) - 10;
                var chunkGo = new GameObject($"Chunk_{cx}_{cz}");
                chunkGo.transform.SetParent(chunksRoot, false);
                BakeChunkMaterials(ctx, chunkEntry.Value, chunkGo.transform, cx, cz, createdMeshes);
            }
            return createdMeshes;
        }

        private void BakeChunkMaterials(BuildContext ctx, Dictionary<Material, List<MeshBatchItem>> mats, Transform chunkTf, int cx, int cz, List<Mesh> createdMeshes)
        {
            foreach (var matEntry in mats)
            {
                Material mat = matEntry.Key;
                List<MeshBatchItem> items = matEntry.Value;
                if (mat == null || items.Count == 0) continue;

                Mesh combined = CombineItems(items, $"Chunk_{cx}_{cz}_{mat.name}");
                createdMeshes.Add(combined);
                var partGo = new GameObject(mat.name) { isStatic = true };
                partGo.transform.SetParent(chunkTf, false);
                partGo.AddComponent<MeshFilter>().sharedMesh = combined;
                var mr = partGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = IsUnshadowedMat(ctx, mat) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
        }

        private bool IsUnshadowedMat(BuildContext ctx, Material mat) =>
            mat == palette.neonCyan || mat == palette.neonYellow || mat == palette.neonMagenta ||
            mat == palette.windowGlow || mat == ctx.stripeWhite || mat == ctx.waterMat;
    }
}
