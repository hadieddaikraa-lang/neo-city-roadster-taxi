using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonKouba
{
    public sealed partial class NeonKoubaCityGenerator
    {
        private void PopulatePropulsionObstacles(System.Random rng, Vector3 diagStart, Vector3 diagEnd)
        {
            PopulateJumpHurdles(rng, diagStart, diagEnd);
            PopulateMovingBeams();
            PopulateRoadBarriers(rng, diagStart, diagEnd);
        }

        private void PopulateJumpHurdles(System.Random rng, Vector3 diagStart, Vector3 diagEnd)
        {
            for (int i = 0; i < 64; i++)
                TryAddJumpHurdle(rng, i, diagStart, diagEnd);
        }

        private void TryAddJumpHurdle(System.Random rng, int i, Vector3 diagStart, Vector3 diagEnd)
        {
            int tierRoll = i % 3;
            bool ns = (i % 2 == 0);
            if (tierRoll != 0)
            {
                float y = (tierRoll == 1) ? SecondFloorHeight : ThirdFloorHeight;
                float roadCoord = ns ? XRoads[i % XRoads.Length] : ZRoads[i % ZRoads.Length];
                float along = -740f + ((i * 137f) % 1680f);
                if (ns && IsNearAnyZRoad(along, 25f)) along += 40f;
                if (!ns && IsNearAnyXRoad(along, 25f)) along += 40f;
                Vector3 pos = ns ? new Vector3(roadCoord, y + 0.1f, along) : new Vector3(along, y + 0.1f, roadCoord);
                jumpHurdles.Add(new JumpHurdleInfo { position = pos, rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f) });
                return;
            }

            float rc = ns ? XRoads[rng.Next(0, XRoads.Length)] : ZRoads[rng.Next(0, ZRoads.Length)];
            float a = -680f + (float)rng.NextDouble() * 1580f;
            if (Mathf.Abs(rc) < 12f && Mathf.Abs(a) < 120f) return;
            Vector3 p = ns ? new Vector3(rc, 0.05f, a) : new Vector3(a, 0.05f, rc);
            if (IsInsidePark(p.x, p.z) || IsInsideSpaceport(p.x, p.z) || DistancePointToSegmentXZ(p, diagStart, diagEnd) < 20f) return;
            jumpHurdles.Add(new JumpHurdleInfo { position = p, rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f) });
        }

        private void PopulateMovingBeams()
        {
            Vector3[] beamSpots =
            {
                new Vector3(   0f, 0f,  150f), new Vector3(   0f, 0f, -260f), new Vector3(-450f, 0f,  240f),
                new Vector3( 510f, 0f, -110f), new Vector3(-290f, 0f,  410f), new Vector3( 180f, 0f, -420f),
                new Vector3(-660f, 0f, -310f), new Vector3( 730f, 0f,  210f),
                new Vector3(   0f, SecondFloorHeight, 360f), new Vector3(-290f, SecondFloorHeight, 340f),
                new Vector3( 180f, SecondFloorHeight, 470f), new Vector3( 350f, SecondFloorHeight, 105f),
                new Vector3( 510f, SecondFloorHeight, 310f), new Vector3(-660f, SecondFloorHeight,-150f),
                new Vector3( 730f, SecondFloorHeight, 560f),
                new Vector3(   0f, ThirdFloorHeight,  360f), new Vector3(-290f, ThirdFloorHeight,  340f),
                new Vector3( 180f, ThirdFloorHeight,  470f), new Vector3( 510f, ThirdFloorHeight,  310f),
                new Vector3(-830f, ThirdFloorHeight, -230f), new Vector3( 950f, ThirdFloorHeight,  360f),
                new Vector3( 120f, 0.8f, -860f),
            };
            bool[] beamRot90 = { false, false, false, false, false, true, false, false, false, false, true, true, false, false, false, false, false, true, false, false, false, false };
            for (int i = 0; i < beamSpots.Length; i++)
                movingBeams.Add(new MovingBeamInfo { position = beamSpots[i], rotation = beamRot90[i] ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity, width = 14.5f, phaseOffset = i * 0.75f });
        }

        private void PopulateRoadBarriers(System.Random rng, Vector3 diagStart, Vector3 diagEnd)
        {
            for (int i = 0; i < 40; i++)
            {
                bool ns = (i % 2 == 0);
                float rc = ns ? XRoads[rng.Next(0, XRoads.Length)] : ZRoads[rng.Next(0, ZRoads.Length)];
                float along = -700f + (float)rng.NextDouble() * 1650f;
                if (Mathf.Abs(rc) < 10f && Mathf.Abs(along) < 110f) continue;

                float off = rng.Next(0, 2) == 0 ? 4.5f : -4.5f;
                Vector3 p = ns ? new Vector3(rc + off, 0.05f, along) : new Vector3(along, 0.05f, rc + off);
                if (IsInsidePark(p.x, p.z) || IsInsideSpaceport(p.x, p.z) || DistancePointToSegmentXZ(p, diagStart, diagEnd) < 18f) continue;
                roadBarriers.Add(new RoadBarrierInfo { position = p, rotation = ns ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f) });
            }
        }

        private void PopulateTrafficLanes(System.Random rng)
        {
            for (int i = 0; i < XRoads.Length; i += 2)
            {
                float dir = (i % 4 == 0) ? 1f : -1f;
                trafficLanes.Add(new TrafficLaneInfo { startPos = new Vector3(XRoads[i] + dir * 4.5f, 0.12f, -dir * 780f), direction = new Vector3(0f, 0f, dir), length = 1780f, speed = 20f + (float)rng.NextDouble() * 14f, carsInLane = 6 });
            }
            for (int i = 0; i < ZRoads.Length; i += 2)
            {
                float dir = (i % 4 == 0) ? 1f : -1f;
                trafficLanes.Add(new TrafficLaneInfo { startPos = new Vector3(-dir * 780f, 0.12f, ZRoads[i] + dir * 4.5f), direction = new Vector3(dir, 0f, 0f), length = 1780f, speed = 20f + (float)rng.NextDouble() * 14f, carsInLane = 6 });
            }
            float[] elevTrafficX = { -660f, -290f, 180f, 730f };
            for (int i = 0; i < elevTrafficX.Length; i++)
            {
                trafficLanes.Add(new TrafficLaneInfo { startPos = new Vector3(elevTrafficX[i] + 3.5f, SecondFloorHeight + 0.15f, -740f), direction = Vector3.forward, length = 1660f, speed = 28f + i * 2f, carsInLane = 5 });
                trafficLanes.Add(new TrafficLaneInfo { startPos = new Vector3(elevTrafficX[i] - 3.5f, ThirdFloorHeight + 0.15f, 920f), direction = Vector3.back, length = 1660f, speed = 32f + i * 2f, carsInLane = 5 });
            }
        }

        private void PopulateDroneOrbits(System.Random rng)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i * (Mathf.PI * 2f / 24f);
                float radiusFromCity = 180f + (i % 5) * 165f;
                droneOrbits.Add(new DroneOrbitInfo
                {
                    center = new Vector3(Mathf.Cos(angle) * radiusFromCity, 12f + (i % 3) * 14f, Mathf.Sin(angle) * radiusFromCity),
                    radius = 20f + (float)rng.NextDouble() * 18f,
                    angularSpeed = (i % 2 == 0 ? 1f : -1f) * (0.7f + (float)rng.NextDouble() * 0.6f),
                    phase = (float)rng.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private static float DistancePointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 pv = new Vector2(p.x, p.z), av = new Vector2(a.x, a.z), bv = new Vector2(b.x, b.z);
            Vector2 ab = bv - av;
            float t = Mathf.Clamp01(Vector2.Dot(pv - av, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(pv, av + ab * t);
        }

        private static int PickBuildingModelIndex(System.Random rng, float distFromCenter, int count)
        {
            double roll = rng.NextDouble();
            if (distFromCenter < 380f)
            {
                if (roll < 0.16 && count > 5) return 5;
                if (roll < 0.34 && count > 3) return 3;
                if (roll < 0.56 && count > 0) return 0;
                if (roll < 0.78 && count > 4) return 4;
                return roll < 0.90 && count > 2 ? 2 : Mathf.Min(1, count - 1);
            }
            if (roll < 0.35 && count > 1) return 1;
            if (roll < 0.55 && count > 4) return 4;
            if (roll < 0.72 && count > 0) return 0;
            if (roll < 0.86 && count > 2) return 2;
            return roll < 0.94 && count > 3 ? 3 : Mathf.Min(5, count - 1);
        }

        private void AddBuildingColliders(Transform root, string modelName, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (modelName.Contains("TwinSpire"))
            {
                AddColliderBox(root, "TwinL", pos + rot * new Vector3(-10.5f * scale.x, 44f * scale.y, 0f), new Vector3(11.5f * scale.x, 88f * scale.y, 15.5f * scale.z), rot);
                AddColliderBox(root, "TwinR", pos + rot * new Vector3( 10.5f * scale.x, 44f * scale.y, 0f), new Vector3(11.5f * scale.x, 88f * scale.y, 15.5f * scale.z), rot);
                AddColliderBox(root, "TwinBridge", pos + rot * new Vector3(0f, 48f * scale.y, 0f), new Vector3(14f * scale.x, 5.5f * scale.y, 11f * scale.z), rot);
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
            Transform collidersRoot, Mesh cubeMesh, Material mat, Vector3 center, Vector3 size, bool addCollider, Quaternion? rot = null)
        {
            Quaternion r = rot ?? Quaternion.identity;
            AddMeshToChunk(chunkBuckets, center, mat, cubeMesh, Matrix4x4.TRS(center, r, size));
            if (addCollider) AddColliderBox(collidersRoot, "BoxCol", center, size, r);
        }

        private static void AddColliderBox(Transform parent, string name, Vector3 center, Vector3 size, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot ?? Quaternion.identity;
            go.AddComponent<BoxCollider>().size = size;
        }

        private void AddModelToChunks(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            GameObject modelRoot, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            Matrix4x4 parentM = Matrix4x4.TRS(pos, rot, scale);
            var filters = modelRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
                EmitFilterSubmeshes(chunkBuckets, modelRoot.transform, filters[i], pos, parentM);
        }

        private void EmitFilterSubmeshes(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform modelRootTf, MeshFilter mf, Vector3 worldPos, Matrix4x4 parentM)
        {
            var mr = mf.GetComponent<MeshRenderer>();
            Mesh srcMesh = mf.sharedMesh;
            if (srcMesh == null || mr == null) return;

            Matrix4x4 worldM = parentM * (modelRootTf.worldToLocalMatrix * mf.transform.localToWorldMatrix);
            var mats = mr.sharedMaterials;
            int subCount = Mathf.Min(srcMesh.subMeshCount, mats.Length);
            for (int s = 0; s < subCount; s++)
            {
                Material mapped = palette.ResolveMaterialName(mats[s] != null ? mats[s].name : "");
                AddMeshToChunk(chunkBuckets, worldPos, mapped, ExtractSubMesh(srcMesh, s), worldM);
            }
        }

        private static Mesh ExtractSubMesh(Mesh src, int subIndex)
        {
            if (src.subMeshCount == 1) return src;
            var m = new Mesh { indexFormat = IndexFormat.UInt32, vertices = src.vertices, normals = src.normals, uv = src.uv };
            m.SetTriangles(src.GetTriangles(subIndex), 0);
            m.RecalculateBounds();
            return m;
        }

        private static void AddMeshToChunk(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Vector3 worldPos, Material mat, Mesh mesh, Matrix4x4 matrix)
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
                combines[i] = new CombineInstance { mesh = items[i].mesh, transform = items[i].matrix, subMeshIndex = 0 };
            var combined = new Mesh { name = meshName, indexFormat = IndexFormat.UInt32 };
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
    }
}
