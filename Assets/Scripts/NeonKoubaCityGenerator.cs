using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonKouba
{
    /// <summary>
    /// Builds the 2,400m x 2,400m sunny GTA-style NEO CITY 2099 metropolis across 3 full playable levels EVERYWHERE:
    /// Étage 0 (Y=0m), Étage 1 (Y=18m), and Étage 2 (Y=36m) spanning all 11 N-S and 11 E-W avenues,
    /// connected by 32 bug-free exact side-lane ramps, 16 Sky-Plazas per tier, 18 stunt jump ramps,
    /// ~64 taxi stops across all 3 tiers, and propulsion obstacles on every floor.
    /// </summary>
    public sealed class NeonKoubaCityGenerator : MonoBehaviour
    {
        public const float CityHalfSize = 1200f;
        public const float ChunkSize = 200f;
        public const int GridChunks = 12; // 12 * 200 = 2400m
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

            if (palette != null)
                palette.BuildLookup();

            var rng = new System.Random(seed);
            var createdMeshes = new List<Mesh>();

            var collidersRoot = new GameObject("CityColliders");
            collidersRoot.transform.SetParent(transform, false);

            var chunksRoot = new GameObject("CityChunks");
            chunksRoot.transform.SetParent(transform, false);

            var chunkBuckets = new Dictionary<int, Dictionary<Material, List<MeshBatchItem>>>();
            Mesh cubeMesh = GetPrimitiveCubeMesh();

            Material roadMat = palette.roadDark;
            Material stripeWhite = palette.roadStripeWhite != null ? palette.roadStripeWhite : palette.taxiWhite;
            Material sidewalkMat = palette.sidewalkLight != null ? palette.sidewalkLight : palette.cityWhite;
            Material medianYellow = palette.taxiYellow;
            Material waterMat = palette.waterCyan != null ? palette.waterCyan : palette.neonCyan;
            Material sandMat = palette.sandWarm != null ? palette.sandWarm : palette.cityWhite;
            Material grassMat = palette.grassGreen != null ? palette.grassGreen : palette.cityAccentTeal;

            // 1. Base Urban Landmass
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot.transform, cubeMesh, roadMat,
                new Vector3(170f, -1.0f, 195f), new Vector3(2120f, 2.0f, 2060f), addCollider: true);

            // 2. Coastal Ocean, Beach Cabanas & Pier
            BuildCoastOceanAndPier(chunkBuckets, collidersRoot.transform, cubeMesh, waterMat, sandMat, roadMat, sidewalkMat);

            // 3. Central Cyber Park & Lake with Arch Bridge
            BuildCentralParkAndLake(chunkBuckets, collidersRoot.transform, cubeMesh, grassMat, waterMat, rng);

            // 4. Spaceport District & 460m Runway + 55m Starship Monument
            BuildSpaceportDistrict(chunkBuckets, collidersRoot.transform, cubeMesh, roadMat, stripeWhite);

            // 5. Sweeping Curved Orbital Beltway Freeway
            BuildCurvedOrbitalFreeway(chunkBuckets, collidersRoot.transform, cubeMesh, roadMat, stripeWhite);

            // 6. Asymmetric Diagonal Boulevard & Ground Streets
            Vector3 diagStart = new Vector3(-830f, 0f, -590f);
            Vector3 diagEnd   = new Vector3( 730f, 0f,  900f);
            BuildDiagonalBoulevard(chunkBuckets, cubeMesh, roadMat, medianYellow, stripeWhite, diagStart, diagEnd);
            BuildAsymmetricRoadMarkingsAndLights(chunkBuckets, collidersRoot.transform, cubeMesh, stripeWhite, medianYellow, sidewalkMat);

            // 7. 3 Full Playable Levels (Étage 1 Y=18m + Étage 2 Y=36m) + 22 Exact Road Ramps + 16 Exact Stunt Ramps
            BuildMultiLevelNetworkAndRamps(chunkBuckets, collidersRoot.transform, cubeMesh, roadMat, stripeWhite);

            // 8. Asymmetric City Blocks (Sidewalks, Palm Boulevards, Roadside Taxi Stops & Skyline)
            var roadsideStopCandidates = new List<TaxiStopInfo>();
            int stopCounter = 1;

            for (int ix = 0; ix < XRoads.Length - 1; ix++)
            {
                float x0 = XRoads[ix] + GetRoadWidth(XRoadTypes[ix]) * 0.5f;
                float x1 = XRoads[ix + 1] - GetRoadWidth(XRoadTypes[ix + 1]) * 0.5f;
                float blockW = x1 - x0;
                float cx = (x0 + x1) * 0.5f;
                if (blockW < 36f) continue;

                for (int iz = 0; iz < ZRoads.Length - 1; iz++)
                {
                    float z0 = ZRoads[iz] + GetRoadWidth(ZRoadTypes[iz]) * 0.5f;
                    float z1 = ZRoads[iz + 1] - GetRoadWidth(ZRoadTypes[iz + 1]) * 0.5f;
                    float blockD = z1 - z0;
                    float cz = (z0 + z1) * 0.5f;
                    if (blockD < 36f) continue;

                    if (IsInsidePark(cx, cz) || IsInsideSpaceport(cx, cz)) continue;
                    if (DistancePointToSegmentXZ(new Vector3(cx, 0f, cz), diagStart, diagEnd) < 52f) continue;
                    if (IsNearOrbitalFreeway(cx, cz, 42f)) continue;

                    AddBoxVisualAndCollider(chunkBuckets, collidersRoot.transform, cubeMesh, sidewalkMat,
                        new Vector3(cx, 0.16f, cz), new Vector3(blockW, 0.32f, blockD), addCollider: false);
                    AddBoxVisualAndCollider(chunkBuckets, collidersRoot.transform, cubeMesh, palette.citySlate,
                        new Vector3(cx, 0.10f, cz), new Vector3(blockW + 1.2f, 0.20f, blockD + 1.2f), addCollider: false);

                    if ((Mathf.Abs(cx) < 120f || cz < -500f) && palmTreeModel != null)
                    {
                        AddModelToChunks(chunkBuckets, palmTreeModel, new Vector3(x0 + 3.5f, 0.32f, z0 + 3.5f), Quaternion.Euler(0f, rng.Next(0, 360), 0f), Vector3.one);
                    }
                    else if ((ix + iz) % 2 == 0)
                    {
                        AddStreetlight(chunkBuckets, cubeMesh, new Vector3(x0 + 2.5f, 0.32f, z0 + 2.5f), new Vector3(-1.4f, 0f, -1.4f));
                    }

                    if ((ix * 5 + iz * 3) % 6 == 0 && roadsideStopCandidates.Count < 20)
                    {
                        float bayX = x0 - 4.0f;
                        Vector3 bayPos = new Vector3(bayX, 0.10f, cz);
                        AddMeshToChunk(chunkBuckets, bayPos, medianYellow, cubeMesh,
                            Matrix4x4.TRS(bayPos, Quaternion.identity, new Vector3(6.0f, 0.06f, 14.0f)));

                        string district = CityDistricts[(ix * 3 + iz * 7) % CityDistricts.Length];
                        roadsideStopCandidates.Add(new TaxiStopInfo
                        {
                            id = stopCounter++,
                            stopName = $"Arrêt {district} (Rue)",
                            district = district,
                            position = new Vector3(bayX, 0.18f, cz),
                            tier = 0
                        });
                    }

                    if (buildingModels == null || buildingModels.Length == 0)
                        continue;

                    if (IsNearSkyPlazaOrRamp(cx, cz))
                        continue;

                    float distFromCenter = Mathf.Sqrt(cx * cx + cz * cz);
                    int modelIdx = PickBuildingModelIndex(rng, distFromCenter, buildingModels.Length);
                    GameObject modelPrefab = buildingModels[modelIdx];
                    if (modelPrefab == null) continue;

                    float yaw = rng.Next(0, 4) * 90f;
                    float scaleXZ = Mathf.Clamp((Mathf.Min(blockW, blockD) - 10f) / 54f, 0.58f, 1.05f);
                    float scaleY = 0.72f + (float)rng.NextDouble() * 0.58f;

                    if (IsNearElevatedCorridor(cx, cz))
                        scaleY = Mathf.Min(scaleY, 0.48f);

                    Vector3 bPos = new Vector3(cx, 0.32f, cz);
                    Quaternion bRot = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 bScale = new Vector3(scaleXZ, scaleY, scaleXZ);

                    AddModelToChunks(chunkBuckets, modelPrefab, bPos, bRot, bScale);
                    AddBuildingColliders(collidersRoot.transform, modelPrefab.name, bPos, bRot, bScale);
                }
            }

            // 9. ~48 Taxi Stops across Étage 0, Étage 1 & Étage 2
            AddAllThreeTierStops(chunkBuckets, cubeMesh, medianYellow, roadsideStopCandidates);

            for (int i = 0; i < stops.Count; i++)
            {
                var s = stops[i];
                s.id = i;
                stops[i] = s;
            }

            // 10. Dynamic Obstacles & Traffic on All 3 Levels
            PopulatePropulsionObstacles(rng, diagStart, diagEnd);
            PopulateTrafficLanes(rng);
            PopulateDroneOrbits(rng);

            // 11. Bake all spatial chunks into static combined Mesh assets
            foreach (var chunkEntry in chunkBuckets)
            {
                int cx = chunkEntry.Key / 100 - 10;
                int cz = (chunkEntry.Key % 100) - 10;
                var chunkGo = new GameObject($"Chunk_{cx}_{cz}");
                chunkGo.transform.SetParent(chunksRoot.transform, false);

                foreach (var matEntry in chunkEntry.Value)
                {
                    Material mat = matEntry.Key;
                    List<MeshBatchItem> items = matEntry.Value;
                    if (mat == null || items.Count == 0) continue;

                    Mesh combined = CombineItems(items, $"Chunk_{cx}_{cz}_{mat.name}");
                    createdMeshes.Add(combined);

                    var partGo = new GameObject(mat.name);
                    partGo.transform.SetParent(chunkGo.transform, false);
                    partGo.isStatic = true;

                    var mf = partGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = combined;

                    var mr = partGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = (mat == palette.neonCyan || mat == palette.neonYellow || mat == palette.neonMagenta || mat == palette.windowGlow || mat == stripeWhite || mat == waterMat)
                        ? ShadowCastingMode.Off
                        : ShadowCastingMode.On;
                }
            }

            return createdMeshes;
        }

        /// <summary>
        /// Single source-of-truth ramp builder: creates visual deck + rails + exact matching BoxCollider
        /// from bottomCenter to topCenter so there is ZERO radian/degree mismatch and ZERO lip snag.
        /// </summary>
        private void BuildExactRamp(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material railMat,
            Material stripeMat,
            Vector3 bottomCenter,
            Vector3 topCenter,
            float width,
            bool isStunt)
        {
            // Tuck bottom slightly below surface so entry lip is completely flush with the road
            Vector3 p0 = bottomCenter + new Vector3(0f, -0.05f, 0f);
            Vector3 p1 = topCenter;
            Vector3 delta = p1 - p0;
            float len = delta.magnitude;
            if (len < 1f) return;

            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Vector3 midTop = (p0 + p1) * 0.5f;
            float thickness = 0.9f;
            Vector3 boxCenter = midTop - (rot * Vector3.up) * (thickness * 0.5f);

            // Roadway slab + exact aligned BoxCollider
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                boxCenter, new Vector3(width, thickness, len + 1.2f), addCollider: true, rot: rot);

            // Glowing side rails
            float railOffX = width * 0.5f - 0.35f;
            AddMeshToChunk(chunkBuckets, midTop, railMat, cubeMesh,
                Matrix4x4.TRS(midTop + rot * new Vector3( railOffX, 0.28f, 0f), rot, new Vector3(0.50f, 0.50f, len)));
            AddMeshToChunk(chunkBuckets, midTop, railMat, cubeMesh,
                Matrix4x4.TRS(midTop + rot * new Vector3(-railOffX, 0.28f, 0f), rot, new Vector3(0.50f, 0.50f, len)));

            if (isStunt)
            {
                // 5 glowing yellow launch chevrons along stunt deck
                for (int k = -2; k <= 2; k++)
                {
                    Vector3 cp = midTop + rot * new Vector3(0f, 0.08f, k * (len * 0.17f));
                    AddMeshToChunk(chunkBuckets, cp, palette.neonYellow, cubeMesh,
                        Matrix4x4.TRS(cp, rot, new Vector3(width * 0.42f, 0.10f, 1.2f)));
                }
            }
            else
            {
                // Center dashed road stripe along access ramp
                AddMeshToChunk(chunkBuckets, midTop, stripeMat, cubeMesh,
                    Matrix4x4.TRS(midTop + rot * new Vector3(0f, 0.06f, 0f), rot, new Vector3(0.45f, 0.06f, len * 0.85f)));
            }
        }

        private static readonly Vector2[] SkyPlazaNodes =
        {
            new Vector2(-830f, -590f),
            new Vector2(-660f,  105f),
            new Vector2(-660f,  690f),
            new Vector2(-450f, -420f),
            new Vector2(-450f,  470f),
            new Vector2(-290f,  105f),
            new Vector2(-290f,  900f),
            new Vector2(   0f, -590f),
            new Vector2(   0f,  105f),
            new Vector2(   0f,  690f),
            new Vector2( 180f, -420f),
            new Vector2( 180f,  285f),
            new Vector2( 350f, -230f),
            new Vector2( 350f,  900f),
            new Vector2( 510f,  105f),
            new Vector2( 510f,  470f),
            new Vector2( 730f,  105f),
            new Vector2( 730f,  690f),
            new Vector2( 950f,  105f),
            new Vector2( 950f,  900f),
        };

        private void BuildMultiLevelNetworkAndRamps(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material stripeWhite)
        {
            const float xMin = -830f;
            const float xMax =  950f;
            const float zMin = -810f;
            const float zMax = 1070f;

            // Intentional stunt jump gaps so high-altitude flight feels thrilling without breaking circulation
            var gapsNS1 = new (float x, float zGap)[] { (0f, 210f), (-450f, 360f) };
            var gapsEW1 = new (float z, float xGap)[] { (105f, 260f), (470f, -60f) };

            var gapsNS2 = new (float x, float zGap)[] { (180f, 380f), (-290f, 560f) };
            var gapsEW2 = new (float z, float xGap)[] { (285f, -190f), (-75f, 420f) };

            // 1. ÉTAGE 1 (Y = 18m) EVERYWHERE across ALL 11 N-S and ALL 11 E-W avenues
            for (int i = 0; i < XRoads.Length; i++)
            {
                float x = XRoads[i];
                float gapZ = float.NaN;
                for (int g = 0; g < gapsNS1.Length; g++)
                    if (Mathf.Abs(x - gapsNS1[g].x) < 5f) gapZ = gapsNS1[g].zGap;

                bool placeArches = Mathf.Abs(x + 450f) < 5f || Mathf.Abs(x) < 5f || Mathf.Abs(x - 510f) < 5f;
                BuildElevatedSegmentNS(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonCyan,
                    SecondFloorHeight, x, zMin, zMax, gapZ, addPillarsToGround: true, placeArches: placeArches);
            }

            for (int i = 0; i < ZRoads.Length; i++)
            {
                float z = ZRoads[i];
                float gapX = float.NaN;
                for (int g = 0; g < gapsEW1.Length; g++)
                    if (Mathf.Abs(z - gapsEW1[g].z) < 5f) gapX = gapsEW1[g].xGap;

                bool placeArches = Mathf.Abs(z + 420f) < 5f || Mathf.Abs(z - 105f) < 5f || Mathf.Abs(z - 690f) < 5f;
                BuildElevatedSegmentEW(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonCyan,
                    SecondFloorHeight, z, xMin, xMax, gapX, placeArches: placeArches);
            }

            // 2. ÉTAGE 2 (Y = 36m) EVERYWHERE across ALL 11 N-S and ALL 11 E-W avenues
            for (int i = 0; i < XRoads.Length; i++)
            {
                float x = XRoads[i];
                float gapZ = float.NaN;
                for (int g = 0; g < gapsNS2.Length; g++)
                    if (Mathf.Abs(x - gapsNS2[g].x) < 5f) gapZ = gapsNS2[g].zGap;

                bool placeArches = Mathf.Abs(x + 450f) < 5f || Mathf.Abs(x) < 5f || Mathf.Abs(x - 510f) < 5f;
                BuildElevatedSegmentNS(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonYellow,
                    ThirdFloorHeight, x, zMin, zMax, gapZ, addPillarsToGround: false, placeArches: placeArches);
            }

            for (int i = 0; i < ZRoads.Length; i++)
            {
                float z = ZRoads[i];
                float gapX = float.NaN;
                for (int g = 0; g < gapsEW2.Length; g++)
                    if (Mathf.Abs(z - gapsEW2[g].z) < 5f) gapX = gapsEW2[g].xGap;

                bool placeArches = Mathf.Abs(z + 420f) < 5f || Mathf.Abs(z - 105f) < 5f || Mathf.Abs(z - 690f) < 5f;
                BuildElevatedSegmentEW(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonYellow,
                    ThirdFloorHeight, z, xMin, xMax, gapX, placeArches: placeArches);
            }

            // 3. 20 Sky-Plazas on Étage 1 (Y=18m) & 20 Sky-Plazas on Étage 2 (Y=36m) across ALL quadrants
            var skyPlazas1 = new Vector3[SkyPlazaNodes.Length];
            var skyPlazas2 = new Vector3[SkyPlazaNodes.Length];
            for (int i = 0; i < SkyPlazaNodes.Length; i++)
            {
                skyPlazas1[i] = new Vector3(SkyPlazaNodes[i].x, SecondFloorHeight, SkyPlazaNodes[i].y);
                skyPlazas2[i] = new Vector3(SkyPlazaNodes[i].x, ThirdFloorHeight,  SkyPlazaNodes[i].y);
            }
            BuildSkyPlazas(chunkBuckets, collidersRoot, cubeMesh, roadMat, skyPlazas1, palette.neonCyan);
            BuildSkyPlazas(chunkBuckets, collidersRoot, cubeMesh, roadMat, skyPlazas2, palette.neonYellow);

            // 4. 16 Pairings of Non-Colliding Side-Lane Exact Ramps (Étage 0<->1 on East side +14.5m, Étage 1<->2 on West side -14.5m)
            for (int i = 0; i < 16 && i < SkyPlazaNodes.Length; i++)
            {
                float px = SkyPlazaNodes[i].x;
                float pz = SkyPlazaNodes[i].y;

                // Étage 0 -> Étage 1 (Side lane x = px + 14.5f connects ground directly to 52x52 Sky-Plaza)
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonCyan, stripeWhite,
                    new Vector3(px + 14.5f, 0f, pz - 102f),
                    new Vector3(px + 14.5f, SecondFloorHeight, pz - 24f),
                    12f, isStunt: false);

                // Entry apron joining Étage 1 main deck (x=px) smoothly to Étage 1->2 side ramp foot (x=px-14.5f)
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                    new Vector3(px - 9f, SecondFloorHeight - 0.7f, pz - 104f),
                    new Vector3(20f, 1.4f, 18f), addCollider: true);

                // Étage 1 -> Étage 2 (Side lane x = px - 14.5f connects Étage 1 apron directly to Étage 2 Sky-Plaza)
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonYellow, stripeWhite,
                    new Vector3(px - 14.5f, SecondFloorHeight, pz - 102f),
                    new Vector3(px - 14.5f, ThirdFloorHeight, pz - 24f),
                    12f, isStunt: false);
            }

            // 5. 18 EXACT BUG-FREE STUNT JUMP RAMPS across Étage 0, Étage 1 & Étage 2!
            var stuntSites = new (Vector3 pos, float yaw)[]
            {
                (new Vector3(   0f, 0f,   55f),   0f),
                (new Vector3(   0f, 0f,  340f),   0f),
                (new Vector3( 120f, 1.0f,-970f),180f),
                (new Vector3(-450f, 0f,  180f),   0f),
                (new Vector3(-450f, 0f, -420f),  90f),
                (new Vector3( 350f, 0f,  105f),  90f),
                (new Vector3( 445f, 0f,  105f),  90f),
                (new Vector3( 180f, 0f,  690f),  90f),
                (new Vector3(-180f, 0f,  690f), -90f),
                (new Vector3(-660f, 0f,  350f),   0f),
                (new Vector3( 730f, 0f,  420f), 180f),
                (new Vector3(-120f, 0f,  -75f),  90f),
                (new Vector3( 180f, 0f, -230f),   0f),
                (new Vector3(-290f, 0f,  580f),   0f),
                (new Vector3(   0f, SecondFloorHeight, 172f),   0f),
                (new Vector3( 222f, ThirdFloorHeight,  105f),  90f),
                (new Vector3(-660f, SecondFloorHeight, 380f),   0f),
                (new Vector3( 730f, ThirdFloorHeight,  360f),   0f),
            };
            for (int i = 0; i < stuntSites.Length; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, stuntSites[i].yaw, 0f);
                Vector3 bot = stuntSites[i].pos - rot * new Vector3(0f, 0f, 11f);
                Vector3 top = stuntSites[i].pos + rot * new Vector3(0f, 5.5f, 11f);
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonOrange, stripeWhite, bot, top, 14f, isStunt: true);

                boostRings.Add(new BoostRingInfo
                {
                    position = stuntSites[i].pos + rot * new Vector3(0f, 9.5f, 22f),
                    rotation = rot
                });
            }

            // Climb & High-Altitude Boost Rings (including all Étage 2 aerial jump gaps!)
            Vector3[] climbRings =
            {
                new Vector3(   0f, 11f, -350f),
                new Vector3(-290f, 11f,  320f),
                new Vector3( 510f, 11f,  260f),
                new Vector3( 180f, ThirdFloorHeight + 4.5f,  380f),
                new Vector3(-290f, ThirdFloorHeight + 4.5f,  560f),
                new Vector3(-190f, ThirdFloorHeight + 4.5f,  285f),
                new Vector3( 420f, ThirdFloorHeight + 4.5f,  -75f),
                new Vector3(   0f, 28f,  380f),
                new Vector3( 180f, 28f,  470f),
                new Vector3(-290f, 28f,  470f),
                new Vector3( 350f, 28f, -100f),
                new Vector3( 740f,  6f,    0f),
                new Vector3(-740f,  6f,    0f),
                new Vector3(   0f,  6f,  720f),
                new Vector3(   0f,  6f, -720f),
                new Vector3( 610f,  8f, -520f),
            };
            for (int i = 0; i < climbRings.Length; i++)
                boostRings.Add(new BoostRingInfo { position = climbRings[i], rotation = Quaternion.identity });

            // Laser Gates across all 3 levels
            Vector3[] gateSpots =
            {
                new Vector3(-290f, SecondFloorHeight,  260f),
                new Vector3( 140f, SecondFloorHeight,  470f),
                new Vector3( 730f, SecondFloorHeight,  285f),
                new Vector3(-660f, SecondFloorHeight, -230f),
                new Vector3(   0f, ThirdFloorHeight,   360f),
                new Vector3( 350f, ThirdFloorHeight,   285f),
                new Vector3(-450f, ThirdFloorHeight,  -150f),
                new Vector3( 730f, ThirdFloorHeight,   470f),
                new Vector3(   0f, 0f,  210f),
                new Vector3(   0f, 0f, -160f),
                new Vector3(-450f, 0f,  105f),
                new Vector3( 610f, 0f, -420f),
            };
            bool[] rot90 = { false, true, true, false, false, true, false, false, false, false, true, false };
            for (int i = 0; i < gateSpots.Length; i++)
            {
                Quaternion rot = rot90[i] ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                if (holoGateModel != null)
                    AddModelToChunks(chunkBuckets, holoGateModel, gateSpots[i], rot, Vector3.one);

                laserGates.Add(new LaserGateInfo
                {
                    position = gateSpots[i] + new Vector3(0f, 6.5f, 0f),
                    rotation = rot,
                    width = 18.5f,
                    height = 11f,
                    phaseOffset = i * 0.9f
                });
            }
        }

        private void BuildSkyPlazas(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Vector3[] plazas,
            Material rimMat)
        {
            for (int i = 0; i < plazas.Length; i++)
            {
                Vector3 dc = plazas[i];
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                    dc - new Vector3(0f, 0.9f, 0f), new Vector3(52f, 1.8f, 52f), addCollider: true);
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                    dc + new Vector3(0f, 0.05f, 0f), new Vector3(48f, 0.12f, 48f), addCollider: false);
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, rimMat,
                    dc - new Vector3(0f, 0.2f, 0f), new Vector3(53f, 0.35f, 53f), addCollider: false);

                if (palmTreeModel != null)
                {
                    AddModelToChunks(chunkBuckets, palmTreeModel, dc + new Vector3(-20f, 0.12f, -20f), Quaternion.identity, Vector3.one * 0.85f);
                    AddModelToChunks(chunkBuckets, palmTreeModel, dc + new Vector3( 20f, 0.12f,  20f), Quaternion.Euler(0f, 120f, 0f), Vector3.one * 0.85f);
                }
            }
        }

        private static bool IsNearAnyZRoad(float z, float margin)
        {
            for (int i = 0; i < ZRoads.Length; i++)
                if (Mathf.Abs(z - ZRoads[i]) < margin) return true;
            return false;
        }

        private static bool IsNearAnyXRoad(float x, float margin)
        {
            for (int i = 0; i < XRoads.Length; i++)
                if (Mathf.Abs(x - XRoads[i]) < margin) return true;
            return false;
        }

        private void BuildElevatedSegmentNS(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material stripeWhite,
            Material railMat,
            float deckY,
            float x,
            float zStart,
            float zEnd,
            float gapZ,
            bool addPillarsToGround,
            bool placeArches)
        {
            // Continuous BoxColliders per uninterrupted span (collider top strictly at deckY)
            if (float.IsNaN(gapZ) || gapZ <= zStart + 20f || gapZ >= zEnd - 20f)
            {
                float span = zEnd - zStart;
                AddColliderBox(collidersRoot, $"DeckNS_{deckY}_{x}_Full",
                    new Vector3(x, deckY - 0.7f, (zStart + zEnd) * 0.5f), new Vector3(16f, 1.4f, span));
            }
            else
            {
                float gapHalf = 19f;
                float s1End = gapZ - gapHalf;
                if (s1End > zStart + 1f)
                    AddColliderBox(collidersRoot, $"DeckNS_{deckY}_{x}_A",
                        new Vector3(x, deckY - 0.7f, (zStart + s1End) * 0.5f), new Vector3(16f, 1.4f, s1End - zStart));
                float s2Start = gapZ + gapHalf;
                if (zEnd > s2Start + 1f)
                    AddColliderBox(collidersRoot, $"DeckNS_{deckY}_{x}_B",
                        new Vector3(x, deckY - 0.7f, (s2Start + zEnd) * 0.5f), new Vector3(16f, 1.4f, zEnd - s2Start));
            }

            // Clean batched visual deck chunks (60m per batch item for spatial culling)
            for (float z = zStart + 30f; z <= zEnd - 15f; z += 60f)
            {
                if (!float.IsNaN(gapZ) && Mathf.Abs(z - gapZ) < 22f)
                    continue;

                float pieceLen = Mathf.Min(60f, (zEnd - (z - 30f)));
                float zMid = (z - 30f) + pieceLen * 0.5f;

                Vector3 roadPos = new Vector3(x, deckY - 0.42f, zMid);
                AddMeshToChunk(chunkBuckets, roadPos, roadMat, cubeMesh,
                    Matrix4x4.TRS(roadPos, Quaternion.identity, new Vector3(16f, 0.85f, pieceLen)));
                AddMeshToChunk(chunkBuckets, roadPos, palette.citySlate, cubeMesh,
                    Matrix4x4.TRS(new Vector3(x, deckY - 1.05f, zMid), Quaternion.identity, new Vector3(14.8f, 0.45f, pieceLen)));

                // Center dashed stripe
                AddMeshToChunk(chunkBuckets, roadPos, stripeWhite, cubeMesh,
                    Matrix4x4.TRS(new Vector3(x, deckY + 0.04f, zMid), Quaternion.identity, new Vector3(0.42f, 0.06f, pieceLen * 0.45f)));

                // Side neon rails (split around intersections so cross-streets stay 100% unobstructed)
                if (!IsNearAnyZRoad(zMid, 18f))
                {
                    float railLen = Mathf.Min(pieceLen, 36f);
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh,
                        Matrix4x4.TRS(new Vector3(x - 7.8f, deckY + 0.25f, zMid), Quaternion.identity, new Vector3(0.40f, 0.45f, railLen)));
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh,
                        Matrix4x4.TRS(new Vector3(x + 7.8f, deckY + 0.25f, zMid), Quaternion.identity, new Vector3(0.40f, 0.45f, railLen)));
                }

                // Decorative SkyBridge arches every 180m on expressways (no dense mesh bloat)
                if (placeArches && skyBridgeModel != null && Mathf.Abs(Mathf.RoundToInt(z - zStart)) % 180 < 60 && !IsNearAnyZRoad(zMid, 22f))
                    AddModelToChunks(chunkBuckets, skyBridgeModel, new Vector3(x, deckY - 0.8f, zMid), Quaternion.identity, Vector3.one);

                // Structural support pillars every 180m (skip Park lake & Spaceport runway)
                if (Mathf.Abs(Mathf.RoundToInt(z - zStart)) % 180 < 60)
                {
                    bool inParkLake = Mathf.Abs(x - (-280f)) < 72f && Mathf.Abs(zMid - (-240f)) < 52f;
                    bool inRunway   = Mathf.Abs(x - 610f) < 28f && zMid > -760f && zMid < -280f;
                    if (!inParkLake && !inRunway && !IsNearAnyZRoad(zMid, 16f))
                    {
                        float pillarHeight = addPillarsToGround ? deckY : SecondFloorHeight;
                        float pillarMidY = addPillarsToGround ? (deckY * 0.5f) : (SecondFloorHeight + SecondFloorHeight * 0.5f);
                        AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                            new Vector3(x - 6.8f, pillarMidY, zMid), new Vector3(1.5f, pillarHeight, 1.5f), addCollider: true);
                        AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                            new Vector3(x + 6.8f, pillarMidY, zMid), new Vector3(1.5f, pillarHeight, 1.5f), addCollider: true);
                    }
                }
            }
        }

        private void BuildElevatedSegmentEW(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material stripeWhite,
            Material railMat,
            float deckY,
            float z,
            float xStart,
            float xEnd,
            float gapX,
            bool placeArches)
        {
            if (float.IsNaN(gapX) || gapX <= xStart + 20f || gapX >= xEnd - 20f)
            {
                float span = xEnd - xStart;
                AddColliderBox(collidersRoot, $"DeckEW_{deckY}_{z}_Full",
                    new Vector3((xStart + xEnd) * 0.5f, deckY - 0.7f, z), new Vector3(span, 1.4f, 16f));
            }
            else
            {
                float gapHalf = 19f;
                float s1End = gapX - gapHalf;
                if (s1End > xStart + 1f)
                    AddColliderBox(collidersRoot, $"DeckEW_{deckY}_{z}_A",
                        new Vector3((xStart + s1End) * 0.5f, deckY - 0.7f, z), new Vector3(s1End - xStart, 1.4f, 16f));
                float s2Start = gapX + gapHalf;
                if (xEnd > s2Start + 1f)
                    AddColliderBox(collidersRoot, $"DeckEW_{deckY}_{z}_B",
                        new Vector3((s2Start + xEnd) * 0.5f, deckY - 0.7f, z), new Vector3(xEnd - s2Start, 1.4f, 16f));
            }

            for (float x = xStart + 30f; x <= xEnd - 15f; x += 60f)
            {
                if (!float.IsNaN(gapX) && Mathf.Abs(x - gapX) < 22f)
                    continue;

                float pieceLen = Mathf.Min(60f, (xEnd - (x - 30f)));
                float xMid = (x - 30f) + pieceLen * 0.5f;

                Vector3 roadPos = new Vector3(xMid, deckY - 0.42f, z);
                AddMeshToChunk(chunkBuckets, roadPos, roadMat, cubeMesh,
                    Matrix4x4.TRS(roadPos, Quaternion.identity, new Vector3(pieceLen, 0.85f, 16f)));
                AddMeshToChunk(chunkBuckets, roadPos, palette.citySlate, cubeMesh,
                    Matrix4x4.TRS(new Vector3(xMid, deckY - 1.05f, z), Quaternion.identity, new Vector3(pieceLen, 0.45f, 14.8f)));

                AddMeshToChunk(chunkBuckets, roadPos, stripeWhite, cubeMesh,
                    Matrix4x4.TRS(new Vector3(xMid, deckY + 0.04f, z), Quaternion.identity, new Vector3(pieceLen * 0.45f, 0.06f, 0.42f)));

                if (!IsNearAnyXRoad(xMid, 18f))
                {
                    float railLen = Mathf.Min(pieceLen, 36f);
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh,
                        Matrix4x4.TRS(new Vector3(xMid, deckY + 0.25f, z - 7.8f), Quaternion.identity, new Vector3(railLen, 0.45f, 0.40f)));
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh,
                        Matrix4x4.TRS(new Vector3(xMid, deckY + 0.25f, z + 7.8f), Quaternion.identity, new Vector3(railLen, 0.45f, 0.40f)));
                }

                if (placeArches && skyBridgeModel != null && Mathf.Abs(Mathf.RoundToInt(x - xStart)) % 180 < 60 && !IsNearAnyXRoad(xMid, 22f))
                    AddModelToChunks(chunkBuckets, skyBridgeModel, new Vector3(xMid, deckY - 0.8f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }
        }

        private void AddAllThreeTierStops(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Mesh cubeMesh,
            Material medianYellow,
            List<TaxiStopInfo> roadsideStopCandidates)
        {
            var iconicStops = new[]
            {
                // Étage 0 (Rue / Littoral / Parc / Spatioport / Périphérique)
                new TaxiStopInfo { stopName = "Arrêt Boulevard Central (Rue)",             district = "Centre Néon",        position = new Vector3( 11f,  0.18f,   32f), tier = 0 },
                new TaxiStopInfo { stopName = "Jetée de l'Océan (Bord de mer)",            district = "Corniche Océan",     position = new Vector3(120f,  1.15f,-1002f), tier = 0 },
                new TaxiStopInfo { stopName = "Corniche des Palmiers (Plage)",             district = "Corniche Océan",     position = new Vector3(-340f, 0.18f, -810f), tier = 0 },
                new TaxiStopInfo { stopName = "Parc Central Lac (Pont)",                   district = "Parc Central",       position = new Vector3(-290f, 0.18f, -335f), tier = 0 },
                new TaxiStopInfo { stopName = "Spatioport Starship (Piste)",               district = "Spatioport",         position = new Vector3( 660f, 0.28f, -520f), tier = 0 },
                new TaxiStopInfo { stopName = "Autoroute Orbitale Ouest (Anneau)",         district = "Autoroute Orbitale", position = new Vector3(-740f, 0.25f,    0f), tier = 0 },

                // Étage 1 (2ème Étage — 18m, réparti sur toute la carte)
                new TaxiStopInfo { stopName = "Sky-Plaza Centrale (2ème Étage)",           district = "Centre Néon",        position = new Vector3(   0f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
                new TaxiStopInfo { stopName = "Sky-Plaza Ouest (2ème Étage)",              district = "Quartier Solaire",   position = new Vector3(-290f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
                new TaxiStopInfo { stopName = "Sky-Plaza Étoile (2ème Étage)",             district = "Plaza Étoile",       position = new Vector3( 180f, SecondFloorHeight + 0.2f,  285f), tier = 1 },
                new TaxiStopInfo { stopName = "Terrasse Hyperion (2ème Étage)",            district = "Dôme Nova",          position = new Vector3( 510f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
                new TaxiStopInfo { stopName = "Sky-Plaza Nord (2ème Étage)",               district = "Tour Apex",          position = new Vector3(   0f, SecondFloorHeight + 0.2f,  690f), tier = 1 },
                new TaxiStopInfo { stopName = "Autoroute Orbitale NE (2ème Étage)",        district = "Autoroute Orbitale", position = new Vector3( 510f, SecondFloorHeight + 0.2f,  470f), tier = 1 },
                new TaxiStopInfo { stopName = "Viaduc Vektor Nord (2ème Étage)",           district = "Promenade Vektor",   position = new Vector3(-450f, SecondFloorHeight + 0.2f,  470f), tier = 1 },
                new TaxiStopInfo { stopName = "Viaduc Zénith Est (2ème Étage)",            district = "Cité Zénith",        position = new Vector3( 350f, SecondFloorHeight + 0.2f, -230f), tier = 1 },
                new TaxiStopInfo { stopName = "Plateforme Nord-Ouest (2ème Étage)",        district = "District Cyber",     position = new Vector3(-660f, SecondFloorHeight + 0.2f,  690f), tier = 1 },
                new TaxiStopInfo { stopName = "Passerelle Solaire Sud (2ème Étage)",       district = "Quartier Solaire",   position = new Vector3( 180f, SecondFloorHeight + 0.2f, -420f), tier = 1 },
                new TaxiStopInfo { stopName = "Corniche Océan Sud-Ouest (2ème Étage)",     district = "Corniche Océan",     position = new Vector3(-830f, SecondFloorHeight + 0.2f, -590f), tier = 1 },
                new TaxiStopInfo { stopName = "Spatioport Overlook (2ème Étage)",          district = "Spatioport",         position = new Vector3( 730f, SecondFloorHeight + 0.2f, -590f), tier = 1 },
                new TaxiStopInfo { stopName = "Extrême Nord-Est (2ème Étage)",             district = "Dôme Nova",          position = new Vector3( 950f, SecondFloorHeight + 0.2f,  900f), tier = 1 },
                new TaxiStopInfo { stopName = "Terrasse Cyber Ouest (2ème Étage)",         district = "District Cyber",     position = new Vector3(-660f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
                new TaxiStopInfo { stopName = "Belvédère Est Horizons (2ème Étage)",       district = "Cité Zénith",        position = new Vector3( 950f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
                new TaxiStopInfo { stopName = "Esplanade Apex Nord (2ème Étage)",          district = "Tour Apex",          position = new Vector3( 350f, SecondFloorHeight + 0.2f,  900f), tier = 1 },

                // Étage 2 (3ème Étage — 36m, réparti sur toute la carte)
                new TaxiStopInfo { stopName = "Sommet Tour Centrale (3ème Étage)",         district = "Centre Néon",        position = new Vector3(   0f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
                new TaxiStopInfo { stopName = "Sky-Deck Ouest (3ème Étage)",               district = "Quartier Solaire",   position = new Vector3(-290f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
                new TaxiStopInfo { stopName = "Sky-Deck Vektor (3ème Étage)",              district = "Promenade Vektor",   position = new Vector3(-450f, ThirdFloorHeight + 0.2f,  470f), tier = 2 },
                new TaxiStopInfo { stopName = "Sky-Deck Étoile (3ème Étage)",              district = "Plaza Étoile",       position = new Vector3( 180f, ThirdFloorHeight + 0.2f,  285f), tier = 2 },
                new TaxiStopInfo { stopName = "Belvédère Hyperion (3ème Étage)",           district = "Dôme Nova",          position = new Vector3( 510f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
                new TaxiStopInfo { stopName = "Observatoire Est (3ème Étage)",             district = "Cité Zénith",        position = new Vector3( 510f, ThirdFloorHeight + 0.2f,  470f), tier = 2 },
                new TaxiStopInfo { stopName = "Panoramique Nord (3ème Étage)",             district = "Tour Apex",          position = new Vector3(   0f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
                new TaxiStopInfo { stopName = "Terrasse Zénith Sud (3ème Étage)",          district = "Cité Zénith",        position = new Vector3( 350f, ThirdFloorHeight + 0.2f, -230f), tier = 2 },
                new TaxiStopInfo { stopName = "Station Express Ciel Ouest (3ème Étage)",   district = "District Cyber",     position = new Vector3(-660f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
                new TaxiStopInfo { stopName = "Station Express Ciel Nord (3ème Étage)",    district = "Tour Apex",          position = new Vector3( 180f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
                new TaxiStopInfo { stopName = "Sky-Deck Océan Sud-Ouest (3ème Étage)",     district = "Corniche Océan",     position = new Vector3(-830f, ThirdFloorHeight + 0.2f, -590f), tier = 2 },
                new TaxiStopInfo { stopName = "Belvédère Spatioport (3ème Étage)",         district = "Spatioport",         position = new Vector3( 730f, ThirdFloorHeight + 0.2f, -230f), tier = 2 },
                new TaxiStopInfo { stopName = "Sommet Horizon Nord-Est (3ème Étage)",      district = "Dôme Nova",          position = new Vector3( 950f, ThirdFloorHeight + 0.2f,  900f), tier = 2 },
                new TaxiStopInfo { stopName = "Sky-Deck Nord-Ouest (3ème Étage)",          district = "District Cyber",     position = new Vector3(-660f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
                new TaxiStopInfo { stopName = "Observatoire Extrême Est (3ème Étage)",     district = "Cité Zénith",        position = new Vector3( 950f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
                new TaxiStopInfo { stopName = "Apex Nord 36m (3ème Étage)",                district = "Tour Apex",          position = new Vector3(-290f, ThirdFloorHeight + 0.2f,  900f), tier = 2 },
            };

            for (int i = 0; i < iconicStops.Length; i++)
            {
                stops.Add(iconicStops[i]);
                if (iconicStops[i].tier == 0)
                {
                    Vector3 bp = iconicStops[i].position;
                    AddMeshToChunk(chunkBuckets, bp, medianYellow, cubeMesh,
                        Matrix4x4.TRS(bp - new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(7f, 0.06f, 14f)));
                }
            }

            AddSubsample(stops, roadsideStopCandidates, 26);
        }

        private void BuildCoastOceanAndPier(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material waterMat,
            Material sandMat,
            Material roadMat,
            Material sidewalkMat)
        {
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat,
                new Vector3(0f, -0.45f, -1090f), new Vector3(2600f, 0.5f, 480f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat,
                new Vector3(-1110f, -0.45f, 160f), new Vector3(400f, 0.5f, 2200f), addCollider: true);

            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sandMat,
                new Vector3(160f, 0.02f, -845f), new Vector3(2120f, 0.25f, 52f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sandMat,
                new Vector3(-890f, 0.02f, 190f), new Vector3(56f, 0.25f, 2060f), addCollider: true);

            if (palmTreeModel != null)
            {
                for (float x = -780f; x <= 900f; x += 75f)
                {
                    if (Mathf.Abs(x - 120f) < 28f) continue;
                    AddModelToChunks(chunkBuckets, palmTreeModel, new Vector3(x, 0.15f, -832f), Quaternion.Euler(0f, x, 0f), Vector3.one);
                }
                for (float z = -740f; z <= 980f; z += 95f)
                    AddModelToChunks(chunkBuckets, palmTreeModel, new Vector3(-875f, 0.15f, z), Quaternion.Euler(0f, z, 0f), Vector3.one);
            }

            if (beachCabanaModel != null)
            {
                for (float x = -720f; x <= 840f; x += 95f)
                {
                    if (Mathf.Abs(x - 120f) < 35f) continue;
                    AddModelToChunks(chunkBuckets, beachCabanaModel, new Vector3(x, 0.15f, -854f), Quaternion.Euler(0f, (x * 13f) % 360f, 0f), Vector3.one);
                }
                for (float z = -700f; z <= 900f; z += 130f)
                    AddModelToChunks(chunkBuckets, beachCabanaModel, new Vector3(-896f, 0.15f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }

            Vector3 pierCenter = new Vector3(120f, 0.55f, -920f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sidewalkMat,
                pierCenter, new Vector3(26f, 1.1f, 200f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                pierCenter + new Vector3(0f, 0.58f, 0f), new Vector3(18f, 0.12f, 194f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonCyan,
                pierCenter + new Vector3(12.6f, 0.7f, 0f), new Vector3(0.6f, 0.5f, 200f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonCyan,
                pierCenter + new Vector3(-12.6f, 0.7f, 0f), new Vector3(0.6f, 0.5f, 200f), addCollider: false);

            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                new Vector3(120f, 12f, -1018f), new Vector3(12f, 22f, 6f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonMagenta,
                new Vector3(120f, 21f, -1018f), new Vector3(14f, 4f, 6.5f), addCollider: false);
        }

        private void BuildCentralParkAndLake(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material grassMat,
            Material waterMat,
            System.Random rng)
        {
            Vector3 parkCenter = new Vector3(-280f, 0.08f, -240f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, grassMat,
                parkCenter, new Vector3(250f, 0.24f, 210f), addCollider: false);

            Vector3 lakeCenter = new Vector3(-280f, 0.22f, -240f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat,
                lakeCenter, new Vector3(130f, 0.12f, 88f), addCollider: false);

            if (cyberArchBridgeModel != null)
            {
                AddModelToChunks(chunkBuckets, cyberArchBridgeModel, new Vector3(-290f, 0.15f, -240f), Quaternion.identity, new Vector3(1.0f, 1.0f, 2.1f));
                AddColliderBox(collidersRoot, "ParkBridge_Col", new Vector3(-290f, 0.7f, -240f), new Vector3(18f, 1.2f, 94f));
            }

            if (parkTreeModel != null)
            {
                for (int i = 0; i < 65; i++)
                {
                    float tx = -280f + (float)(rng.NextDouble() * 230.0 - 115.0);
                    float tz = -240f + (float)(rng.NextDouble() * 190.0 - 95.0);
                    if (Mathf.Abs(tx - (-280f)) < 72f && Mathf.Abs(tz - (-240f)) < 50f) continue;
                    if (Mathf.Abs(tx - (-290f)) < 16f) continue;
                    float s = 0.85f + (float)rng.NextDouble() * 0.45f;
                    AddModelToChunks(chunkBuckets, parkTreeModel, new Vector3(tx, 0.20f, tz), Quaternion.Euler(0f, rng.Next(0, 360), 0f), Vector3.one * s);
                }
            }
        }

        private void BuildSpaceportDistrict(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material stripeWhite)
        {
            Vector3 spCenter = new Vector3(640f, 0.08f, -520f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                spCenter, new Vector3(310f, 0.22f, 490f), addCollider: false);

            Vector3 runwayPos = new Vector3(610f, 0.20f, -520f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                runwayPos, new Vector3(44f, 0.14f, 460f), addCollider: false);
            for (float z = -720f; z <= -320f; z += 28f)
            {
                AddMeshToChunk(chunkBuckets, new Vector3(610f, 0.28f, z), stripeWhite, cubeMesh,
                    Matrix4x4.TRS(new Vector3(610f, 0.28f, z), Quaternion.identity, new Vector3(1.2f, 0.06f, 14f)));
                AddMeshToChunk(chunkBuckets, new Vector3(588f, 0.28f, z), palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(new Vector3(588f, 0.28f, z), Quaternion.identity, new Vector3(0.8f, 0.18f, 4f)));
                AddMeshToChunk(chunkBuckets, new Vector3(632f, 0.28f, z), palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(new Vector3(632f, 0.28f, z), Quaternion.identity, new Vector3(0.8f, 0.18f, 4f)));
            }

            if (starshipMonumentModel != null)
            {
                Vector3 shipPos = new Vector3(772f, 0.20f, -520f);
                AddModelToChunks(chunkBuckets, starshipMonumentModel, shipPos, Quaternion.identity, Vector3.one);
                AddColliderBox(collidersRoot, "Starship_Col", shipPos + new Vector3(0f, 27f, 0f), new Vector3(12f, 54f, 12f));
            }

            if (buildingModels != null && buildingModels.Length > 2 && buildingModels[2] != null)
            {
                Vector3 termPos = new Vector3(775f, 0.20f, -380f);
                AddModelToChunks(chunkBuckets, buildingModels[2], termPos, Quaternion.identity, Vector3.one * 0.9f);
                AddColliderBox(collidersRoot, "SpaceportTerminal_Col", termPos + new Vector3(0f, 14f, 0f), new Vector3(30f, 28f, 30f));
            }

            BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonOrange, stripeWhite,
                new Vector3(610f, 0.22f, -321f), new Vector3(610f, 5.7f, -299f), 14f, isStunt: true);
        }

        private void BuildCurvedOrbitalFreeway(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material roadMat,
            Material stripeWhite)
        {
            const int segs = 48;
            const float rx = 740f;
            const float rz = 720f;

            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rx, GetOrbitalElevation(i, segs), Mathf.Sin(a0) * rz);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * rx, GetOrbitalElevation(i + 1, segs), Mathf.Sin(a1) * rz);

                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 dir = (p1 - p0);
                float segLen = dir.magnitude + 2.5f;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);

                bool elevated = mid.y > 0.5f;
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                    mid + new Vector3(0f, elevated ? -0.45f : 0.14f, 0f), new Vector3(24f, elevated ? 1.1f : 0.16f, segLen), addCollider: elevated, rot);

                AddMeshToChunk(chunkBuckets, mid, stripeWhite, cubeMesh,
                    Matrix4x4.TRS(mid + new Vector3(0f, 0.25f, 0f), rot, new Vector3(0.45f, 0.06f, segLen * 0.55f)));
                AddMeshToChunk(chunkBuckets, mid, palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(mid + rot * new Vector3(11.6f, 0.45f, 0f), rot, new Vector3(0.55f, 0.45f, segLen)));
                AddMeshToChunk(chunkBuckets, mid, palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(mid + rot * new Vector3(-11.6f, 0.45f, 0f), rot, new Vector3(0.55f, 0.45f, segLen)));

                if (elevated && i % 2 == 0)
                {
                    AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate,
                        new Vector3(mid.x, mid.y * 0.5f, mid.z), new Vector3(3.2f, mid.y, 3.2f), addCollider: true);
                }

                if (billboardSignModel != null && i % 6 == 0)
                {
                    Vector3 outDir = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)).normalized;
                    Vector3 bbPos = new Vector3(mid.x, elevated ? mid.y : 0.1f, mid.z) + outDir * 16f;
                    AddModelToChunks(chunkBuckets, billboardSignModel, bbPos, rot * Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                }

                if (i % 6 == 0)
                {
                    trafficLanes.Add(new TrafficLaneInfo
                    {
                        startPos = p0 + rot * new Vector3(5.5f, 0.3f, 0f),
                        direction = dir.normalized,
                        length = segLen * 3f,
                        speed = 34f,
                        carsInLane = 2
                    });
                }
            }
        }

        private static float GetOrbitalElevation(int index, int total)
        {
            int idx = ((index % total) + total) % total;
            if (idx >= 2 && idx <= 5)  return Mathf.Lerp(0f, SecondFloorHeight, (idx - 2) / 3f);
            if (idx >= 6 && idx <= 12) return SecondFloorHeight;
            if (idx >= 13 && idx <= 16)return Mathf.Lerp(SecondFloorHeight, 0f, (idx - 13) / 3f);
            return 0f;
        }

        private static bool IsInsidePark(float x, float z) => x > -415f && x < -145f && z > -355f && z < -125f;
        private static bool IsInsideSpaceport(float x, float z) => x > 475f && x < 810f && z > -775f && z < -265f;

        private static bool IsNearOrbitalFreeway(float x, float z, float margin)
        {
            float nx = x / 740f;
            float nz = z / 720f;
            float r = Mathf.Sqrt(nx * nx + nz * nz);
            return Mathf.Abs(r - 1.0f) * 730f < margin;
        }

        private static bool IsNearElevatedCorridor(float x, float z)
        {
            for (int i = 0; i < XRoads.Length; i++) if (Mathf.Abs(x - XRoads[i]) < 22f) return true;
            for (int i = 0; i < ZRoads.Length; i++) if (Mathf.Abs(z - ZRoads[i]) < 22f) return true;
            return false;
        }

        private static bool IsNearSkyPlazaOrRamp(float x, float z)
        {
            for (int i = 0; i < SkyPlazaNodes.Length; i++)
            {
                float px = SkyPlazaNodes[i].x;
                float pz = SkyPlazaNodes[i].y;
                if (Mathf.Abs(x - px) < 38f && Mathf.Abs(z - pz) < 38f) return true;
                if (i < 16 && Mathf.Abs(x - px) < 38f && z >= pz - 125f && z <= pz) return true;
            }
            return false;
        }

        private void BuildDiagonalBoulevard(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Mesh cubeMesh,
            Material roadMat,
            Material medianYellow,
            Material stripeWhite,
            Vector3 start,
            Vector3 end)
        {
            Vector3 delta = end - start;
            float len = delta.magnitude;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            int segs = Mathf.CeilToInt(len / 80f);
            float segLen = len / segs;

            for (int i = 0; i < segs; i++)
            {
                Vector3 pos = Vector3.Lerp(start, end, (i + 0.5f) / segs);
                AddMeshToChunk(chunkBuckets, pos, roadMat, cubeMesh,
                    Matrix4x4.TRS(pos + new Vector3(0f, 0.07f, 0f), rot, new Vector3(24f, 0.08f, segLen + 2f)));
                AddMeshToChunk(chunkBuckets, pos, medianYellow, cubeMesh,
                    Matrix4x4.TRS(pos + new Vector3(0f, 0.12f, 0f), rot, new Vector3(0.45f, 0.05f, segLen)));
                AddMeshToChunk(chunkBuckets, pos, palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(pos + rot * new Vector3(12.2f, 0.18f, 0f), rot, new Vector3(0.4f, 0.25f, segLen)));
                AddMeshToChunk(chunkBuckets, pos, palette.neonCyan, cubeMesh,
                    Matrix4x4.TRS(pos + rot * new Vector3(-12.2f, 0.18f, 0f), rot, new Vector3(0.4f, 0.25f, segLen)));

                for (int d = -1; d <= 1; d += 2)
                {
                    AddMeshToChunk(chunkBuckets, pos, stripeWhite, cubeMesh,
                        Matrix4x4.TRS(pos + rot * new Vector3(d * 6f, 0.13f, 0f), rot, new Vector3(0.28f, 0.04f, segLen * 0.45f)));
                }
            }
        }

        private void BuildAsymmetricRoadMarkingsAndLights(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material stripeWhite,
            Material medianYellow,
            Material sidewalkMat)
        {
            for (int i = 0; i < XRoads.Length; i++)
                AddRoadStrip(chunkBuckets, collidersRoot, cubeMesh, stripeWhite, medianYellow, sidewalkMat, XRoads[i], XRoadTypes[i], isNS: true);

            for (int i = 0; i < ZRoads.Length; i++)
                AddRoadStrip(chunkBuckets, collidersRoot, cubeMesh, stripeWhite, medianYellow, sidewalkMat, ZRoads[i], ZRoadTypes[i], isNS: false);

            for (int ix = 1; ix < XRoads.Length - 1; ix += 2)
            {
                for (int iz = 1; iz < ZRoads.Length - 1; iz += 2)
                {
                    if (XRoadTypes[ix] == RoadType.SideStreet && ZRoadTypes[iz] == RoadType.SideStreet) continue;
                    float cx = XRoads[ix];
                    float cz = ZRoads[iz];
                    if (IsInsidePark(cx, cz) || IsInsideSpaceport(cx, cz)) continue;
                    float rx = GetRoadWidth(XRoadTypes[ix]) * 0.5f + 1.5f;
                    float rz = GetRoadWidth(ZRoadTypes[iz]) * 0.5f + 1.5f;
                    AddTrafficLightGantry(chunkBuckets, cubeMesh, new Vector3(cx + rx, 0f, cz + rz), Quaternion.identity);
                }
            }
        }

        private void AddRoadStrip(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material stripeWhite,
            Material medianYellow,
            Material sidewalkMat,
            float coord,
            RoadType rt,
            bool isNS)
        {
            const float span = 1960f;
            float centerShift = isNS ? 160f : 120f;
            if (rt == RoadType.Expressway)
            {
                for (float s = -760f; s <= 1040f; s += 110f)
                {
                    Vector3 p = isNS ? new Vector3(coord, 0.28f, s) : new Vector3(s, 0.28f, coord);
                    if (IsInsidePark(p.x, p.z) || IsInsideSpaceport(p.x, p.z)) continue;
                    Vector3 sz = isNS ? new Vector3(1.4f, 0.56f, 62f) : new Vector3(62f, 0.56f, 1.4f);
                    AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sidewalkMat, p, sz, addCollider: true);
                    Vector3 np = p + new Vector3(0f, 0.30f, 0f);
                    Vector3 nsz = isNS ? new Vector3(0.45f, 0.12f, 62f) : new Vector3(62f, 0.12f, 0.45f);
                    AddMeshToChunk(chunkBuckets, np, palette.neonCyan, cubeMesh, Matrix4x4.TRS(np, Quaternion.identity, nsz));
                }

                for (float d = -800f; d <= 1060f; d += 18f)
                {
                    foreach (float laneOff in new[] { -10.5f, -5.5f, 5.5f, 10.5f })
                    {
                        Vector3 dp = isNS ? new Vector3(coord + laneOff, 0.05f, d) : new Vector3(d, 0.05f, coord + laneOff);
                        if (IsInsidePark(dp.x, dp.z) || IsInsideSpaceport(dp.x, dp.z)) continue;
                        Vector3 dsz = isNS ? new Vector3(0.28f, 0.04f, 7.5f) : new Vector3(7.5f, 0.04f, 0.28f);
                        AddMeshToChunk(chunkBuckets, dp, stripeWhite, cubeMesh, Matrix4x4.TRS(dp, Quaternion.identity, dsz));
                    }
                }
            }
            else if (rt == RoadType.MainAvenue)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float off = sign * 0.38f;
                    Vector3 mp = isNS ? new Vector3(coord + off, 0.05f, centerShift) : new Vector3(centerShift, 0.05f, coord + off);
                    Vector3 msz = isNS ? new Vector3(0.24f, 0.04f, span) : new Vector3(span, 0.04f, 0.24f);
                    AddMeshToChunk(chunkBuckets, mp, medianYellow, cubeMesh, Matrix4x4.TRS(mp, Quaternion.identity, msz));
                }
            }
            else
            {
                for (float d = -800f; d <= 1060f; d += 18f)
                {
                    Vector3 dp = isNS ? new Vector3(coord, 0.05f, d) : new Vector3(d, 0.05f, coord);
                    if (IsInsidePark(dp.x, dp.z) || IsInsideSpaceport(dp.x, dp.z)) continue;
                    Vector3 dsz = isNS ? new Vector3(0.24f, 0.04f, 6.0f) : new Vector3(6.0f, 0.04f, 0.24f);
                    AddMeshToChunk(chunkBuckets, dp, stripeWhite, cubeMesh, Matrix4x4.TRS(dp, Quaternion.identity, dsz));
                }
            }
        }

        private void AddTrafficLightGantry(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh, Vector3 basePos, Quaternion rot)
        {
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh,
                Matrix4x4.TRS(basePos + new Vector3(0f, 3.2f, 0f), rot, new Vector3(0.32f, 6.4f, 0.32f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh,
                Matrix4x4.TRS(basePos + new Vector3(-2.6f, 6.1f, 0f), rot, new Vector3(5.2f, 0.25f, 0.25f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.neonGreen, cubeMesh,
                Matrix4x4.TRS(basePos + new Vector3(-3.8f, 5.75f, 0f), rot, new Vector3(0.55f, 0.45f, 0.45f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.neonRed, cubeMesh,
                Matrix4x4.TRS(basePos + new Vector3(-2.4f, 5.75f, 0f), rot, new Vector3(0.55f, 0.45f, 0.45f)));
        }

        private void PopulatePropulsionObstacles(System.Random rng, Vector3 diagStart, Vector3 diagEnd)
        {
            // 1. 64 Jump Hurdle Energy Walls across Étage 0, Étage 1 & Étage 2 across the ENTIRE map!
            for (int i = 0; i < 64; i++)
            {
                int tierRoll = i % 3;
                if (tierRoll == 1 || tierRoll == 2)
                {
                    float y = (tierRoll == 1) ? SecondFloorHeight : ThirdFloorHeight;
                    bool ns = (i % 2 == 0);
                    float roadCoord = ns ? XRoads[i % XRoads.Length] : ZRoads[i % ZRoads.Length];
                    float along = -740f + ((i * 137f) % 1680f);
                    if (IsNearAnyZRoad(along, 25f) && ns) along += 40f;
                    if (IsNearAnyXRoad(along, 25f) && !ns) along += 40f;
                    Vector3 p = ns ? new Vector3(roadCoord, y + 0.1f, along) : new Vector3(along, y + 0.1f, roadCoord);
                    jumpHurdles.Add(new JumpHurdleInfo { position = p, rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f) });
                }
                else
                {
                    bool ns = (i % 2 == 0);
                    float roadCoord = ns ? XRoads[rng.Next(0, XRoads.Length)] : ZRoads[rng.Next(0, ZRoads.Length)];
                    float along = -680f + (float)rng.NextDouble() * 1580f;
                    if (Mathf.Abs(roadCoord) < 12f && Mathf.Abs(along) < 120f) continue;

                    Vector3 p = ns ? new Vector3(roadCoord, 0.05f, along) : new Vector3(along, 0.05f, roadCoord);
                    if (IsInsidePark(p.x, p.z) || IsInsideSpaceport(p.x, p.z)) continue;
                    if (DistancePointToSegmentXZ(p, diagStart, diagEnd) < 20f) continue;
                    jumpHurdles.Add(new JumpHurdleInfo { position = p, rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f) });
                }
            }

            // 2. 22 Oscillating Overhead Laser Beams across Étage 0, Étage 1 & Étage 2 across ALL quadrants
            Vector3[] beamSpots =
            {
                new Vector3(   0f, 0f,  150f),
                new Vector3(   0f, 0f, -260f),
                new Vector3(-450f, 0f,  240f),
                new Vector3( 510f, 0f, -110f),
                new Vector3(-290f, 0f,  410f),
                new Vector3( 180f, 0f, -420f),
                new Vector3(-660f, 0f, -310f),
                new Vector3( 730f, 0f,  210f),
                new Vector3(   0f, SecondFloorHeight, 360f),
                new Vector3(-290f, SecondFloorHeight, 340f),
                new Vector3( 180f, SecondFloorHeight, 470f),
                new Vector3( 350f, SecondFloorHeight, 105f),
                new Vector3( 510f, SecondFloorHeight, 310f),
                new Vector3(-660f, SecondFloorHeight, -150f),
                new Vector3( 730f, SecondFloorHeight, 560f),
                new Vector3(   0f, ThirdFloorHeight,  360f),
                new Vector3(-290f, ThirdFloorHeight,  340f),
                new Vector3( 180f, ThirdFloorHeight,  470f),
                new Vector3( 510f, ThirdFloorHeight,  310f),
                new Vector3(-830f, ThirdFloorHeight, -230f),
                new Vector3( 950f, ThirdFloorHeight,  360f),
                new Vector3( 120f, 0.8f, -860f),
            };
            bool[] beamRot90 = { false, false, false, false, false, true, false, false, false, false, true, true, false, false, false, false, false, true, false, false, false, false };
            for (int i = 0; i < beamSpots.Length; i++)
            {
                movingBeams.Add(new MovingBeamInfo
                {
                    position = beamSpots[i],
                    rotation = beamRot90[i] ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity,
                    width = 14.5f,
                    phaseOffset = i * 0.75f
                });
            }

            // 3. 40 Street Construction Barriers
            for (int i = 0; i < 40; i++)
            {
                bool ns = (i % 2 == 0);
                float roadCoord = ns ? XRoads[rng.Next(0, XRoads.Length)] : ZRoads[rng.Next(0, ZRoads.Length)];
                float along = -700f + (float)rng.NextDouble() * 1650f;
                if (Mathf.Abs(roadCoord) < 10f && Mathf.Abs(along) < 110f) continue;

                Vector3 p = ns
                    ? new Vector3(roadCoord + (rng.Next(0, 2) == 0 ? 4.5f : -4.5f), 0.05f, along)
                    : new Vector3(along, 0.05f, roadCoord + (rng.Next(0, 2) == 0 ? 4.5f : -4.5f));

                if (IsInsidePark(p.x, p.z) || IsInsideSpaceport(p.x, p.z)) continue;
                if (DistancePointToSegmentXZ(p, diagStart, diagEnd) < 18f) continue;

                roadBarriers.Add(new RoadBarrierInfo
                {
                    position = p,
                    rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f)
                });
            }
        }

        private void PopulateTrafficLanes(System.Random rng)
        {
            for (int i = 0; i < XRoads.Length; i += 2)
            {
                float x = XRoads[i];
                float dirSign = (i % 4 == 0) ? 1f : -1f;
                trafficLanes.Add(new TrafficLaneInfo
                {
                    startPos = new Vector3(x + dirSign * 4.5f, 0.12f, -dirSign * 780f),
                    direction = new Vector3(0f, 0f, dirSign),
                    length = 1780f,
                    speed = 20f + (float)rng.NextDouble() * 14f,
                    carsInLane = 6
                });
            }

            for (int i = 0; i < ZRoads.Length; i += 2)
            {
                float z = ZRoads[i];
                float dirSign = (i % 4 == 0) ? 1f : -1f;
                trafficLanes.Add(new TrafficLaneInfo
                {
                    startPos = new Vector3(-dirSign * 780f, 0.12f, z + dirSign * 4.5f),
                    direction = new Vector3(dirSign, 0f, 0f),
                    length = 1780f,
                    speed = 20f + (float)rng.NextDouble() * 14f,
                    carsInLane = 6
                });
            }

            // Étage 1 & Étage 2 Traffic across outer & central avenues
            float[] elevTrafficX = { -660f, -290f, 180f, 730f };
            for (int i = 0; i < elevTrafficX.Length; i++)
            {
                trafficLanes.Add(new TrafficLaneInfo
                {
                    startPos = new Vector3(elevTrafficX[i] + 3.5f, SecondFloorHeight + 0.15f, -740f),
                    direction = Vector3.forward,
                    length = 1660f,
                    speed = 28f + i * 2f,
                    carsInLane = 5
                });
                trafficLanes.Add(new TrafficLaneInfo
                {
                    startPos = new Vector3(elevTrafficX[i] - 3.5f, ThirdFloorHeight + 0.15f, 920f),
                    direction = Vector3.back,
                    length = 1660f,
                    speed = 32f + i * 2f,
                    carsInLane = 5
                });
            }
        }

        private void PopulateDroneOrbits(System.Random rng)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i * (Mathf.PI * 2f / 24f);
                float radiusFromCity = 180f + (i % 5) * 165f;
                Vector3 center = new Vector3(
                    Mathf.Cos(angle) * radiusFromCity,
                    12f + (i % 3) * 14f,
                    Mathf.Sin(angle) * radiusFromCity
                );
                droneOrbits.Add(new DroneOrbitInfo
                {
                    center = center,
                    radius = 20f + (float)rng.NextDouble() * 18f,
                    angularSpeed = (i % 2 == 0 ? 1f : -1f) * (0.7f + (float)rng.NextDouble() * 0.6f),
                    phase = (float)rng.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private static float DistancePointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 pv = new Vector2(p.x, p.z);
            Vector2 av = new Vector2(a.x, a.z);
            Vector2 bv = new Vector2(b.x, b.z);
            Vector2 ab = bv - av;
            float t = Mathf.Clamp01(Vector2.Dot(pv - av, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(pv, av + ab * t);
        }

        private void AddStreetlight(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh, Vector3 basePos, Vector3 armDir)
        {
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh,
                Matrix4x4.TRS(basePos + new Vector3(0f, 3.6f, 0f), Quaternion.identity, new Vector3(0.30f, 7.2f, 0.30f)));
            Vector3 headPos = basePos + new Vector3(armDir.x, 7.1f, armDir.z);
            AddMeshToChunk(chunkBuckets, headPos, palette.neonCyan, cubeMesh,
                Matrix4x4.TRS(headPos, Quaternion.identity, new Vector3(1.3f, 0.20f, 1.3f)));
        }

        private int PickBuildingModelIndex(System.Random rng, float distFromCenter, int count)
        {
            double roll = rng.NextDouble();
            if (distFromCenter < 380f)
            {
                if (roll < 0.16 && count > 5) return 5;
                if (roll < 0.34 && count > 3) return 3;
                if (roll < 0.56 && count > 0) return 0;
                if (roll < 0.78 && count > 4) return 4;
                if (roll < 0.90 && count > 2) return 2;
                return Mathf.Min(1, count - 1);
            }
            else
            {
                if (roll < 0.35 && count > 1) return 1;
                if (roll < 0.55 && count > 4) return 4;
                if (roll < 0.72 && count > 0) return 0;
                if (roll < 0.86 && count > 2) return 2;
                if (roll < 0.94 && count > 3) return 3;
                return Mathf.Min(5, count - 1);
            }
        }

        private void AddBuildingColliders(Transform root, string modelName, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (modelName.Contains("TwinSpire"))
            {
                Vector3 leftOffset = rot * new Vector3(-10.5f * scale.x, 44f * scale.y, 0f);
                Vector3 rightOffset = rot * new Vector3(10.5f * scale.x, 44f * scale.y, 0f);
                Vector3 bridgeOffset = rot * new Vector3(0f, 48f * scale.y, 0f);
                AddColliderBox(root, "TwinL", pos + leftOffset, new Vector3(11.5f * scale.x, 88f * scale.y, 15.5f * scale.z), rot);
                AddColliderBox(root, "TwinR", pos + rightOffset, new Vector3(11.5f * scale.x, 88f * scale.y, 15.5f * scale.z), rot);
                AddColliderBox(root, "TwinBridge", pos + bridgeOffset, new Vector3(14f * scale.x, 5.5f * scale.y, 11f * scale.z), rot);
                return;
            }

            Vector3 dims = modelName switch
            {
                var n when n.Contains("NeoTower")      => new Vector3(22f, 76f, 22f),
                var n when n.Contains("TerraceBlock")  => new Vector3(26f, 32f, 21f),
                var n when n.Contains("CyberDome")     => new Vector3(32f, 28f, 32f),
                var n when n.Contains("HoloBillboard") => new Vector3(20f, 46f, 20f),
                var n when n.Contains("MegaArcology")  => new Vector3(36f, 110f, 36f),
                _                                      => new Vector3(22f, 45f, 22f)
            };

            Vector3 scaled = Vector3.Scale(dims, scale);
            AddColliderBox(root, modelName + "_Col", pos + new Vector3(0f, scaled.y * 0.5f, 0f), scaled, rot);
        }

        private void AddBoxVisualAndCollider(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot,
            Mesh cubeMesh,
            Material mat,
            Vector3 center,
            Vector3 size,
            bool addCollider,
            Quaternion? rot = null)
        {
            Quaternion r = rot ?? Quaternion.identity;
            Matrix4x4 m = Matrix4x4.TRS(center, r, size);
            AddMeshToChunk(chunkBuckets, center, mat, cubeMesh, m);
            if (addCollider)
                AddColliderBox(collidersRoot, "BoxCol", center, size, r);
        }

        private static void AddColliderBox(Transform parent, string name, Vector3 center, Vector3 size, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot ?? Quaternion.identity;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private void AddModelToChunks(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            GameObject modelRoot,
            Vector3 pos,
            Quaternion rot,
            Vector3 scale)
        {
            Matrix4x4 parentM = Matrix4x4.TRS(pos, rot, scale);
            var filters = modelRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                var mr = mf.GetComponent<MeshRenderer>();
                Mesh srcMesh = mf.sharedMesh;
                if (srcMesh == null || mr == null) continue;

                Matrix4x4 localM = modelRoot.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                Matrix4x4 worldM = parentM * localM;

                var mats = mr.sharedMaterials;
                int subCount = Mathf.Min(srcMesh.subMeshCount, mats.Length);
                for (int s = 0; s < subCount; s++)
                {
                    Material mapped = palette.ResolveMaterialName(mats[s] != null ? mats[s].name : "");
                    Mesh subMesh = ExtractSubMesh(srcMesh, s);
                    AddMeshToChunk(chunkBuckets, pos, mapped, subMesh, worldM);
                }
            }
        }

        private static Mesh ExtractSubMesh(Mesh src, int subIndex)
        {
            if (src.subMeshCount == 1)
                return src;

            Mesh m = new Mesh();
            m.indexFormat = IndexFormat.UInt32;
            m.vertices = src.vertices;
            m.normals = src.normals;
            m.uv = src.uv;
            m.SetTriangles(src.GetTriangles(subIndex), 0);
            m.RecalculateBounds();
            return m;
        }

        private static void AddMeshToChunk(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Vector3 worldPos,
            Material mat,
            Mesh mesh,
            Matrix4x4 matrix)
        {
            if (mat == null || mesh == null) return;
            int cx = Mathf.Clamp(Mathf.FloorToInt((worldPos.x + CityHalfSize) / ChunkSize), 0, GridChunks - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((worldPos.z + CityHalfSize) / ChunkSize), 0, GridChunks - 1);
            int key = (cx + 10) * 100 + (cz + 10);

            if (!chunkBuckets.TryGetValue(key, out var matDict))
            {
                matDict = new Dictionary<Material, List<MeshBatchItem>>();
                chunkBuckets[key] = matDict;
            }
            if (!matDict.TryGetValue(mat, out var list))
            {
                list = new List<MeshBatchItem>();
                matDict[mat] = list;
            }
            list.Add(new MeshBatchItem { mesh = mesh, matrix = matrix });
        }

        private static Mesh CombineItems(List<MeshBatchItem> items, string meshName)
        {
            var combines = new CombineInstance[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                combines[i].mesh = items[i].mesh;
                combines[i].transform = items[i].matrix;
                combines[i].subMeshIndex = 0;
            }
            var combined = new Mesh();
            combined.name = meshName;
            combined.indexFormat = IndexFormat.UInt32;
            combined.CombineMeshes(combines, true, true);
            combined.RecalculateBounds();
            return combined;
        }

        private static Mesh GetPrimitiveCubeMesh()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh m = tmp.GetComponent<MeshFilter>().sharedMesh;
            DestroyImmediate(tmp);
            return m;
        }

        private static void AddSubsample(List<TaxiStopInfo> dst, List<TaxiStopInfo> src, int targetCount)
        {
            if (src.Count == 0) return;
            int step = Mathf.Max(1, src.Count / targetCount);
            int added = 0;
            for (int i = 0; i < src.Count && added < targetCount; i += step)
            {
                dst.Add(src[i]);
                added++;
            }
        }
    }
}
