using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    public sealed partial class NeonKoubaCityGenerator
    {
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

        private void BuildExactRamp(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material railMat, Material stripeMat,
            Vector3 bottomCenter, Vector3 topCenter, float width, bool isStunt)
        {
            Vector3 p0 = bottomCenter + new Vector3(0f, -0.05f, 0f);
            Vector3 delta = topCenter - p0;
            float len = delta.magnitude;
            if (len < 1f) return;

            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Vector3 midTop = (p0 + topCenter) * 0.5f;
            const float thickness = 0.9f;
            Vector3 boxCenter = midTop - (rot * Vector3.up) * (thickness * 0.5f);

            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat, boxCenter, new Vector3(width, thickness, len + 1.2f), addCollider: true, rot: rot);
            float railOffX = width * 0.5f - 0.35f;
            AddMeshToChunk(chunkBuckets, midTop, railMat, cubeMesh, Matrix4x4.TRS(midTop + rot * new Vector3( railOffX, 0.28f, 0f), rot, new Vector3(0.50f, 0.50f, len)));
            AddMeshToChunk(chunkBuckets, midTop, railMat, cubeMesh, Matrix4x4.TRS(midTop + rot * new Vector3(-railOffX, 0.28f, 0f), rot, new Vector3(0.50f, 0.50f, len)));

            if (!isStunt)
            {
                AddMeshToChunk(chunkBuckets, midTop, stripeMat, cubeMesh, Matrix4x4.TRS(midTop + rot * new Vector3(0f, 0.06f, 0f), rot, new Vector3(0.45f, 0.06f, len * 0.85f)));
                return;
            }
            for (int k = -2; k <= 2; k++)
            {
                Vector3 cp = midTop + rot * new Vector3(0f, 0.08f, k * (len * 0.17f));
                AddMeshToChunk(chunkBuckets, cp, palette.neonYellow, cubeMesh, Matrix4x4.TRS(cp, rot, new Vector3(width * 0.42f, 0.10f, 1.2f)));
            }
        }

        private void BuildMultiLevelNetworkAndRamps(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            BuildTierNetworks(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite);
            BuildSkyPlazasAndSideRamps(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite);
            BuildStuntRampsAndBoostRings(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite);
            BuildLaserGates(chunkBuckets);
        }

        private void BuildTierNetworks(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            BuildSingleTierGrid(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonCyan, SecondFloorHeight, true,
                new (float, float)[] { (0f, 210f), (-450f, 360f) }, new (float, float)[] { (105f, 260f), (470f, -60f) });
            BuildSingleTierGrid(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, palette.neonYellow, ThirdFloorHeight, false,
                new (float, float)[] { (180f, 380f), (-290f, 560f) }, new (float, float)[] { (285f, -190f), (-75f, 420f) });
        }

        private void BuildSingleTierGrid(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite, Material railMat,
            float height, bool pillarsToGround, (float x, float zGap)[] gapsNS, (float z, float xGap)[] gapsEW)
        {
            const float xMin = -830f, xMax = 950f, zMin = -810f, zMax = 1070f;
            for (int i = 0; i < XRoads.Length; i++)
            {
                float x = XRoads[i];
                float gapZ = FindGapCoord(x, gapsNS);
                bool placeArches = Mathf.Abs(x + 450f) < 5f || Mathf.Abs(x) < 5f || Mathf.Abs(x - 510f) < 5f;
                BuildElevatedSegmentNS(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, railMat, height, x, zMin, zMax, gapZ, pillarsToGround, placeArches);
            }
            for (int i = 0; i < ZRoads.Length; i++)
            {
                float z = ZRoads[i];
                float gapX = FindGapCoord(z, gapsEW);
                bool placeArches = Mathf.Abs(z + 420f) < 5f || Mathf.Abs(z - 105f) < 5f || Mathf.Abs(z - 690f) < 5f;
                BuildElevatedSegmentEW(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, railMat, height, z, xMin, xMax, gapX, placeArches);
            }
        }

        private static float FindGapCoord(float coord, (float axis, float gap)[] list)
        {
            for (int i = 0; i < list.Length; i++)
                if (Mathf.Abs(coord - list[i].axis) < 5f) return list[i].gap;
            return float.NaN;
        }

        private void BuildSkyPlazasAndSideRamps(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            var skyPlazas1 = new Vector3[SkyPlazaNodes.Length];
            var skyPlazas2 = new Vector3[SkyPlazaNodes.Length];
            for (int i = 0; i < SkyPlazaNodes.Length; i++)
            {
                skyPlazas1[i] = new Vector3(SkyPlazaNodes[i].x, SecondFloorHeight, SkyPlazaNodes[i].y);
                skyPlazas2[i] = new Vector3(SkyPlazaNodes[i].x, ThirdFloorHeight,  SkyPlazaNodes[i].y);
            }
            BuildSkyPlazas(chunkBuckets, collidersRoot, cubeMesh, roadMat, skyPlazas1, palette.neonCyan);
            BuildSkyPlazas(chunkBuckets, collidersRoot, cubeMesh, roadMat, skyPlazas2, palette.neonYellow);

            for (int i = 0; i < 16 && i < SkyPlazaNodes.Length; i++)
            {
                float px = SkyPlazaNodes[i].x;
                float pz = SkyPlazaNodes[i].y;
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonCyan, stripeWhite,
                    new Vector3(px + 14.5f, 0f, pz - 102f), new Vector3(px + 14.5f, SecondFloorHeight, pz - 24f), 12f, isStunt: false);
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat,
                    new Vector3(px - 9f, SecondFloorHeight - 0.7f, pz - 104f), new Vector3(20f, 1.4f, 18f), addCollider: true);
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonYellow, stripeWhite,
                    new Vector3(px - 14.5f, SecondFloorHeight, pz - 102f), new Vector3(px - 14.5f, ThirdFloorHeight, pz - 24f), 12f, isStunt: false);
            }
        }

        private void BuildStuntRampsAndBoostRings(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            var stuntSites = new (Vector3 pos, float yaw)[]
            {
                (new Vector3(   0f, 0f,   55f),   0f), (new Vector3(   0f, 0f,  340f),   0f),
                (new Vector3( 120f, 1.0f,-970f),180f), (new Vector3(-450f, 0f,  180f),   0f),
                (new Vector3(-450f, 0f, -420f),  90f), (new Vector3( 350f, 0f,  105f),  90f),
                (new Vector3( 445f, 0f,  105f),  90f), (new Vector3( 180f, 0f,  690f),  90f),
                (new Vector3(-180f, 0f,  690f), -90f), (new Vector3(-660f, 0f,  350f),   0f),
                (new Vector3( 730f, 0f,  420f), 180f), (new Vector3(-120f, 0f,  -75f),  90f),
                (new Vector3( 180f, 0f, -230f),   0f), (new Vector3(-290f, 0f,  580f),   0f),
                (new Vector3(   0f, SecondFloorHeight, 172f),   0f), (new Vector3( 222f, ThirdFloorHeight,  105f),  90f),
                (new Vector3(-660f, SecondFloorHeight, 380f),   0f), (new Vector3( 730f, ThirdFloorHeight,  360f),   0f),
            };
            for (int i = 0; i < stuntSites.Length; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, stuntSites[i].yaw, 0f);
                Vector3 bot = stuntSites[i].pos - rot * new Vector3(0f, 0f, 11f);
                Vector3 top = stuntSites[i].pos + rot * new Vector3(0f, 5.5f, 11f);
                BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonOrange, stripeWhite, bot, top, 14f, isStunt: true);
                boostRings.Add(new BoostRingInfo { position = stuntSites[i].pos + rot * new Vector3(0f, 9.5f, 22f), rotation = rot });
            }

            Vector3[] climbRings =
            {
                new Vector3(   0f, 11f, -350f), new Vector3(-290f, 11f,  320f), new Vector3( 510f, 11f,  260f),
                new Vector3( 180f, ThirdFloorHeight + 4.5f, 380f), new Vector3(-290f, ThirdFloorHeight + 4.5f, 560f),
                new Vector3(-190f, ThirdFloorHeight + 4.5f, 285f), new Vector3( 420f, ThirdFloorHeight + 4.5f, -75f),
                new Vector3(   0f, 28f,  380f), new Vector3( 180f, 28f,  470f), new Vector3(-290f, 28f,  470f),
                new Vector3( 350f, 28f, -100f), new Vector3( 740f,  6f,    0f), new Vector3(-740f,  6f,    0f),
                new Vector3(   0f,  6f,  720f), new Vector3(   0f,  6f, -720f), new Vector3( 610f,  8f, -520f),
            };
            for (int i = 0; i < climbRings.Length; i++)
                boostRings.Add(new BoostRingInfo { position = climbRings[i], rotation = Quaternion.identity });
        }

        private void BuildLaserGates(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets)
        {
            Vector3[] gateSpots =
            {
                new Vector3(-290f, SecondFloorHeight,  260f), new Vector3( 140f, SecondFloorHeight,  470f),
                new Vector3( 730f, SecondFloorHeight,  285f), new Vector3(-660f, SecondFloorHeight, -230f),
                new Vector3(   0f, ThirdFloorHeight,   360f), new Vector3( 350f, ThirdFloorHeight,   285f),
                new Vector3(-450f, ThirdFloorHeight,  -150f), new Vector3( 730f, ThirdFloorHeight,   470f),
                new Vector3(   0f, 0f,  210f), new Vector3(   0f, 0f, -160f),
                new Vector3(-450f, 0f,  105f), new Vector3( 610f, 0f, -420f),
            };
            bool[] rot90 = { false, true, true, false, false, true, false, false, false, false, true, false };
            for (int i = 0; i < gateSpots.Length; i++)
            {
                Quaternion rot = rot90[i] ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                if (holoGateModel != null) AddModelToChunks(chunkBuckets, holoGateModel, gateSpots[i], rot, Vector3.one);
                laserGates.Add(new LaserGateInfo { position = gateSpots[i] + new Vector3(0f, 6.5f, 0f), rotation = rot, width = 18.5f, height = 11f, phaseOffset = i * 0.9f });
            }
        }

        private void BuildSkyPlazas(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Transform collidersRoot, Mesh cubeMesh, Material roadMat, Vector3[] plazas, Material rimMat)
        {
            for (int i = 0; i < plazas.Length; i++)
            {
                Vector3 dc = plazas[i];
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, dc - new Vector3(0f, 0.9f, 0f), new Vector3(52f, 1.8f, 52f), addCollider: true);
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat, dc + new Vector3(0f, 0.05f, 0f), new Vector3(48f, 0.12f, 48f), addCollider: false);
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, rimMat, dc - new Vector3(0f, 0.2f, 0f), new Vector3(53f, 0.35f, 53f), addCollider: false);
                if (palmTreeModel == null) continue;
                AddModelToChunks(chunkBuckets, palmTreeModel, dc + new Vector3(-20f, 0.12f, -20f), Quaternion.identity, Vector3.one * 0.85f);
                AddModelToChunks(chunkBuckets, palmTreeModel, dc + new Vector3( 20f, 0.12f,  20f), Quaternion.Euler(0f, 120f, 0f), Vector3.one * 0.85f);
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
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Transform collidersRoot, Mesh cubeMesh,
            Material roadMat, Material stripeWhite, Material railMat, float deckY, float x, float zStart, float zEnd, float gapZ, bool addPillarsToGround, bool placeArches)
        {
            AddAxisSpanColliders(collidersRoot, $"DeckNS_{deckY}_{x}", isNS: true, x, deckY, zStart, zEnd, gapZ);
            for (float z = zStart + 30f; z <= zEnd - 15f; z += 60f)
            {
                if (!float.IsNaN(gapZ) && Mathf.Abs(z - gapZ) < 22f) continue;
                float pieceLen = Mathf.Min(60f, (zEnd - (z - 30f)));
                float zMid = (z - 30f) + pieceLen * 0.5f;
                EmitDeckChunkNS(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, railMat, deckY, x, zStart, z, zMid, pieceLen, addPillarsToGround, placeArches);
            }
        }

        private void EmitDeckChunkNS(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Transform collidersRoot, Mesh cubeMesh,
            Material roadMat, Material stripeWhite, Material railMat, float deckY, float x, float zStart, float z, float zMid, float pieceLen, bool addPillarsToGround, bool placeArches)
        {
            Vector3 roadPos = new Vector3(x, deckY - 0.42f, zMid);
            AddMeshToChunk(chunkBuckets, roadPos, roadMat, cubeMesh, Matrix4x4.TRS(roadPos, Quaternion.identity, new Vector3(16f, 0.85f, pieceLen)));
            AddMeshToChunk(chunkBuckets, roadPos, palette.citySlate, cubeMesh, Matrix4x4.TRS(new Vector3(x, deckY - 1.05f, zMid), Quaternion.identity, new Vector3(14.8f, 0.45f, pieceLen)));
            AddMeshToChunk(chunkBuckets, roadPos, stripeWhite, cubeMesh, Matrix4x4.TRS(new Vector3(x, deckY + 0.04f, zMid), Quaternion.identity, new Vector3(0.42f, 0.06f, pieceLen * 0.45f)));

            if (!IsNearAnyZRoad(zMid, 18f))
            {
                float railLen = Mathf.Min(pieceLen, 36f);
                AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh, Matrix4x4.TRS(new Vector3(x - 7.8f, deckY + 0.25f, zMid), Quaternion.identity, new Vector3(0.40f, 0.45f, railLen)));
                AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh, Matrix4x4.TRS(new Vector3(x + 7.8f, deckY + 0.25f, zMid), Quaternion.identity, new Vector3(0.40f, 0.45f, railLen)));
            }
            if (Mathf.Abs(Mathf.RoundToInt(z - zStart)) % 180 >= 60) return;

            if (placeArches && skyBridgeModel != null && !IsNearAnyZRoad(zMid, 22f))
                AddModelToChunks(chunkBuckets, skyBridgeModel, new Vector3(x, deckY - 0.8f, zMid), Quaternion.identity, Vector3.one);

            bool inParkOrRunway = (Mathf.Abs(x + 280f) < 72f && Mathf.Abs(zMid + 240f) < 52f) || (Mathf.Abs(x - 610f) < 28f && zMid > -760f && zMid < -280f);
            if (inParkOrRunway || IsNearAnyZRoad(zMid, 16f)) return;

            float pillarHeight = addPillarsToGround ? deckY : SecondFloorHeight;
            float pillarMidY = addPillarsToGround ? (deckY * 0.5f) : (SecondFloorHeight + SecondFloorHeight * 0.5f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, new Vector3(x - 6.8f, pillarMidY, zMid), new Vector3(1.5f, pillarHeight, 1.5f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, new Vector3(x + 6.8f, pillarMidY, zMid), new Vector3(1.5f, pillarHeight, 1.5f), addCollider: true);
        }

        private void BuildElevatedSegmentEW(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Transform collidersRoot, Mesh cubeMesh,
            Material roadMat, Material stripeWhite, Material railMat, float deckY, float z, float xStart, float xEnd, float gapX, bool placeArches)
        {
            AddAxisSpanColliders(collidersRoot, $"DeckEW_{deckY}_{z}", isNS: false, z, deckY, xStart, xEnd, gapX);
            for (float x = xStart + 30f; x <= xEnd - 15f; x += 60f)
            {
                if (!float.IsNaN(gapX) && Mathf.Abs(x - gapX) < 22f) continue;
                float pieceLen = Mathf.Min(60f, (xEnd - (x - 30f)));
                float xMid = (x - 30f) + pieceLen * 0.5f;
                Vector3 roadPos = new Vector3(xMid, deckY - 0.42f, z);
                AddMeshToChunk(chunkBuckets, roadPos, roadMat, cubeMesh, Matrix4x4.TRS(roadPos, Quaternion.identity, new Vector3(pieceLen, 0.85f, 16f)));
                AddMeshToChunk(chunkBuckets, roadPos, palette.citySlate, cubeMesh, Matrix4x4.TRS(new Vector3(xMid, deckY - 1.05f, z), Quaternion.identity, new Vector3(pieceLen, 0.45f, 14.8f)));
                AddMeshToChunk(chunkBuckets, roadPos, stripeWhite, cubeMesh, Matrix4x4.TRS(new Vector3(xMid, deckY + 0.04f, z), Quaternion.identity, new Vector3(pieceLen * 0.45f, 0.06f, 0.42f)));

                if (!IsNearAnyXRoad(xMid, 18f))
                {
                    float railLen = Mathf.Min(pieceLen, 36f);
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh, Matrix4x4.TRS(new Vector3(xMid, deckY + 0.25f, z - 7.8f), Quaternion.identity, new Vector3(railLen, 0.45f, 0.40f)));
                    AddMeshToChunk(chunkBuckets, roadPos, railMat, cubeMesh, Matrix4x4.TRS(new Vector3(xMid, deckY + 0.25f, z + 7.8f), Quaternion.identity, new Vector3(railLen, 0.45f, 0.40f)));
                }
                if (placeArches && skyBridgeModel != null && Mathf.Abs(Mathf.RoundToInt(x - xStart)) % 180 < 60 && !IsNearAnyXRoad(xMid, 22f))
                    AddModelToChunks(chunkBuckets, skyBridgeModel, new Vector3(xMid, deckY - 0.8f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }
        }

        private static void AddAxisSpanColliders(Transform collidersRoot, string prefix, bool isNS, float axisCoord, float deckY, float start, float end, float gap)
        {
            if (float.IsNaN(gap) || gap <= start + 20f || gap >= end - 20f)
            {
                Vector3 c = isNS ? new Vector3(axisCoord, deckY - 0.7f, (start + end) * 0.5f) : new Vector3((start + end) * 0.5f, deckY - 0.7f, axisCoord);
                Vector3 sz = isNS ? new Vector3(16f, 1.4f, end - start) : new Vector3(end - start, 1.4f, 16f);
                AddColliderBox(collidersRoot, prefix + "_Full", c, sz);
                return;
            }
            const float gapHalf = 19f;
            if (gap - gapHalf > start + 1f)
            {
                float s1End = gap - gapHalf;
                Vector3 c = isNS ? new Vector3(axisCoord, deckY - 0.7f, (start + s1End) * 0.5f) : new Vector3((start + s1End) * 0.5f, deckY - 0.7f, axisCoord);
                Vector3 sz = isNS ? new Vector3(16f, 1.4f, s1End - start) : new Vector3(s1End - start, 1.4f, 16f);
                AddColliderBox(collidersRoot, prefix + "_A", c, sz);
            }
            if (end > gap + gapHalf + 1f)
            {
                float s2Start = gap + gapHalf;
                Vector3 c = isNS ? new Vector3(axisCoord, deckY - 0.7f, (s2Start + end) * 0.5f) : new Vector3((s2Start + end) * 0.5f, deckY - 0.7f, axisCoord);
                Vector3 sz = isNS ? new Vector3(16f, 1.4f, end - s2Start) : new Vector3(end - s2Start, 1.4f, 16f);
                AddColliderBox(collidersRoot, prefix + "_B", c, sz);
            }
        }
    }
}
