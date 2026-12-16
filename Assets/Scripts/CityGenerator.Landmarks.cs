using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    public sealed partial class NeonKoubaCityGenerator
    {
        private void BuildCoastOceanAndPier(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material waterMat, Material sandMat, Material roadMat, Material sidewalkMat)
        {
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat, new Vector3(0f, -0.45f, -1090f), new Vector3(2600f, 0.5f, 480f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat, new Vector3(-1110f, -0.45f, 160f), new Vector3(400f, 0.5f, 2200f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sandMat, new Vector3(160f, 0.02f, -845f), new Vector3(2120f, 0.25f, 52f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sandMat, new Vector3(-890f, 0.02f, 190f), new Vector3(56f, 0.25f, 2060f), addCollider: true);

            BuildBeachProps(chunkBuckets);
            BuildOceanPier(chunkBuckets, collidersRoot, cubeMesh, roadMat, sidewalkMat);
        }

        private void BuildBeachProps(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets)
        {
            if (palmTreeModel != null)
            {
                for (float x = -780f; x <= 900f; x += 75f)
                    if (Mathf.Abs(x - 120f) >= 28f) AddModelToChunks(chunkBuckets, palmTreeModel, new Vector3(x, 0.15f, -832f), Quaternion.Euler(0f, x, 0f), Vector3.one);
                for (float z = -740f; z <= 980f; z += 95f)
                    AddModelToChunks(chunkBuckets, palmTreeModel, new Vector3(-875f, 0.15f, z), Quaternion.Euler(0f, z, 0f), Vector3.one);
            }
            if (beachCabanaModel == null) return;
            for (float x = -720f; x <= 840f; x += 95f)
                if (Mathf.Abs(x - 120f) >= 35f) AddModelToChunks(chunkBuckets, beachCabanaModel, new Vector3(x, 0.15f, -854f), Quaternion.Euler(0f, (x * 13f) % 360f, 0f), Vector3.one);
            for (float z = -700f; z <= 900f; z += 130f)
                AddModelToChunks(chunkBuckets, beachCabanaModel, new Vector3(-896f, 0.15f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        }

        private void BuildOceanPier(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material sidewalkMat)
        {
            Vector3 pierCenter = new Vector3(120f, 0.55f, -920f);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, sidewalkMat, pierCenter, new Vector3(26f, 1.1f, 200f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat, pierCenter + new Vector3(0f, 0.58f, 0f), new Vector3(18f, 0.12f, 194f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonCyan, pierCenter + new Vector3(12.6f, 0.7f, 0f), new Vector3(0.6f, 0.5f, 200f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonCyan, pierCenter + new Vector3(-12.6f, 0.7f, 0f), new Vector3(0.6f, 0.5f, 200f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, new Vector3(120f, 12f, -1018f), new Vector3(12f, 22f, 6f), addCollider: true);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.neonMagenta, new Vector3(120f, 21f, -1018f), new Vector3(14f, 4f, 6.5f), addCollider: false);
        }

        private void BuildCentralParkAndLake(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material grassMat, Material waterMat, System.Random rng)
        {
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, grassMat, new Vector3(-280f, 0.08f, -240f), new Vector3(250f, 0.24f, 210f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, waterMat, new Vector3(-280f, 0.22f, -240f), new Vector3(130f, 0.12f, 88f), addCollider: false);
            if (cyberArchBridgeModel != null)
            {
                AddModelToChunks(chunkBuckets, cyberArchBridgeModel, new Vector3(-290f, 0.15f, -240f), Quaternion.identity, new Vector3(1.0f, 1.0f, 2.1f));
                AddColliderBox(collidersRoot, "ParkBridge_Col", new Vector3(-290f, 0.7f, -240f), new Vector3(18f, 1.2f, 94f));
            }
            if (parkTreeModel == null) return;
            for (int i = 0; i < 65; i++)
            {
                float tx = -280f + (float)(rng.NextDouble() * 230.0 - 115.0);
                float tz = -240f + (float)(rng.NextDouble() * 190.0 - 95.0);
                if (Mathf.Abs(tx + 280f) < 72f && Mathf.Abs(tz + 240f) < 50f) continue;
                if (Mathf.Abs(tx + 290f) < 16f) continue;
                float s = 0.85f + (float)rng.NextDouble() * 0.45f;
                AddModelToChunks(chunkBuckets, parkTreeModel, new Vector3(tx, 0.20f, tz), Quaternion.Euler(0f, rng.Next(0, 360), 0f), Vector3.one * s);
            }
        }

        private void BuildSpaceportDistrict(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, new Vector3(640f, 0.08f, -520f), new Vector3(310f, 0.22f, 490f), addCollider: false);
            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat, new Vector3(610f, 0.20f, -520f), new Vector3(44f, 0.14f, 460f), addCollider: false);
            for (float z = -720f; z <= -320f; z += 28f)
            {
                AddMeshToChunk(chunkBuckets, new Vector3(610f, 0.28f, z), stripeWhite, cubeMesh, Matrix4x4.TRS(new Vector3(610f, 0.28f, z), Quaternion.identity, new Vector3(1.2f, 0.06f, 14f)));
                AddMeshToChunk(chunkBuckets, new Vector3(588f, 0.28f, z), palette.neonCyan, cubeMesh, Matrix4x4.TRS(new Vector3(588f, 0.28f, z), Quaternion.identity, new Vector3(0.8f, 0.18f, 4f)));
                AddMeshToChunk(chunkBuckets, new Vector3(632f, 0.28f, z), palette.neonCyan, cubeMesh, Matrix4x4.TRS(new Vector3(632f, 0.28f, z), Quaternion.identity, new Vector3(0.8f, 0.18f, 4f)));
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
            BuildExactRamp(chunkBuckets, collidersRoot, cubeMesh, roadMat, palette.neonOrange, stripeWhite, new Vector3(610f, 0.22f, -321f), new Vector3(610f, 5.7f, -299f), 14f, isStunt: true);
        }

        private void BuildCurvedOrbitalFreeway(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite)
        {
            const int segs = 48;
            const float rx = 740f, rz = 720f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rx, GetOrbitalElevation(i, segs), Mathf.Sin(a0) * rz);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * rx, GetOrbitalElevation(i + 1, segs), Mathf.Sin(a1) * rz);
                EmitOrbitalSegment(chunkBuckets, collidersRoot, cubeMesh, roadMat, stripeWhite, p0, p1, a0, i);
            }
        }

        private void EmitOrbitalSegment(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material roadMat, Material stripeWhite, Vector3 p0, Vector3 p1, float a0, int i)
        {
            Vector3 mid = (p0 + p1) * 0.5f;
            Vector3 dir = p1 - p0;
            float segLen = dir.magnitude + 2.5f;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            bool elevated = mid.y > 0.5f;

            AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, roadMat, mid + new Vector3(0f, elevated ? -0.45f : 0.14f, 0f), new Vector3(24f, elevated ? 1.1f : 0.16f, segLen), addCollider: elevated, rot);
            AddMeshToChunk(chunkBuckets, mid, stripeWhite, cubeMesh, Matrix4x4.TRS(mid + new Vector3(0f, 0.25f, 0f), rot, new Vector3(0.45f, 0.06f, segLen * 0.55f)));
            AddMeshToChunk(chunkBuckets, mid, palette.neonCyan, cubeMesh, Matrix4x4.TRS(mid + rot * new Vector3(11.6f, 0.45f, 0f), rot, new Vector3(0.55f, 0.45f, segLen)));
            AddMeshToChunk(chunkBuckets, mid, palette.neonCyan, cubeMesh, Matrix4x4.TRS(mid + rot * new Vector3(-11.6f, 0.45f, 0f), rot, new Vector3(0.55f, 0.45f, segLen)));

            if (elevated && i % 2 == 0)
                AddBoxVisualAndCollider(chunkBuckets, collidersRoot, cubeMesh, palette.citySlate, new Vector3(mid.x, mid.y * 0.5f, mid.z), new Vector3(3.2f, mid.y, 3.2f), addCollider: true);

            if (i % 6 != 0) return;
            if (billboardSignModel != null)
            {
                Vector3 outDir = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)).normalized;
                AddModelToChunks(chunkBuckets, billboardSignModel, new Vector3(mid.x, elevated ? mid.y : 0.1f, mid.z) + outDir * 16f, rot * Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }
            trafficLanes.Add(new TrafficLaneInfo { startPos = p0 + rot * new Vector3(5.5f, 0.3f, 0f), direction = dir.normalized, length = segLen * 3f, speed = 34f, carsInLane = 2 });
        }

        private static float GetOrbitalElevation(int index, int total)
        {
            int idx = ((index % total) + total) % total;
            if (idx >= 2 && idx <= 5) return Mathf.Lerp(0f, SecondFloorHeight, (idx - 2) / 3f);
            if (idx >= 6 && idx <= 12) return SecondFloorHeight;
            if (idx >= 13 && idx <= 16) return Mathf.Lerp(SecondFloorHeight, 0f, (idx - 13) / 3f);
            return 0f;
        }

        private static bool IsInsidePark(float x, float z) => x > -415f && x < -145f && z > -355f && z < -125f;
        private static bool IsInsideSpaceport(float x, float z) => x > 475f && x < 810f && z > -775f && z < -265f;

        private static bool IsNearOrbitalFreeway(float x, float z, float margin)
        {
            float nx = x / 740f, nz = z / 720f;
            return Mathf.Abs(Mathf.Sqrt(nx * nx + nz * nz) - 1.0f) * 730f < margin;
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
                float px = SkyPlazaNodes[i].x, pz = SkyPlazaNodes[i].y;
                if (Mathf.Abs(x - px) < 38f && Mathf.Abs(z - pz) < 38f) return true;
                if (i < 16 && Mathf.Abs(x - px) < 38f && z >= pz - 125f && z <= pz) return true;
            }
            return false;
        }
    }
}
