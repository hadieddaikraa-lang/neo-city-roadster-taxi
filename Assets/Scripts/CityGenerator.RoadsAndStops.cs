using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    public sealed partial class NeonKoubaCityGenerator
    {
        private void BuildDiagonalBoulevard(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Mesh cubeMesh, Material roadMat, Material medianYellow, Material stripeWhite, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            float len = delta.magnitude;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            int segs = Mathf.CeilToInt(len / 80f);
            float segLen = len / segs;

            for (int i = 0; i < segs; i++)
            {
                Vector3 pos = Vector3.Lerp(start, end, (i + 0.5f) / segs);
                AddMeshToChunk(chunkBuckets, pos, roadMat, cubeMesh, Matrix4x4.TRS(pos + new Vector3(0f, 0.07f, 0f), rot, new Vector3(24f, 0.08f, segLen + 2f)));
                AddMeshToChunk(chunkBuckets, pos, medianYellow, cubeMesh, Matrix4x4.TRS(pos + new Vector3(0f, 0.12f, 0f), rot, new Vector3(0.45f, 0.05f, segLen)));
                AddMeshToChunk(chunkBuckets, pos, palette.neonCyan, cubeMesh, Matrix4x4.TRS(pos + rot * new Vector3(12.2f, 0.18f, 0f), rot, new Vector3(0.4f, 0.25f, segLen)));
                AddMeshToChunk(chunkBuckets, pos, palette.neonCyan, cubeMesh, Matrix4x4.TRS(pos + rot * new Vector3(-12.2f, 0.18f, 0f), rot, new Vector3(0.4f, 0.25f, segLen)));
                AddMeshToChunk(chunkBuckets, pos, stripeWhite, cubeMesh, Matrix4x4.TRS(pos + rot * new Vector3(-6f, 0.13f, 0f), rot, new Vector3(0.28f, 0.04f, segLen * 0.45f)));
                AddMeshToChunk(chunkBuckets, pos, stripeWhite, cubeMesh, Matrix4x4.TRS(pos + rot * new Vector3( 6f, 0.13f, 0f), rot, new Vector3(0.28f, 0.04f, segLen * 0.45f)));
            }
        }

        private void BuildAsymmetricRoadMarkingsAndLights(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material stripeWhite, Material medianYellow, Material sidewalkMat)
        {
            for (int i = 0; i < XRoads.Length; i++)
                AddRoadStrip(chunkBuckets, collidersRoot, cubeMesh, stripeWhite, medianYellow, sidewalkMat, XRoads[i], XRoadTypes[i], isNS: true);
            for (int i = 0; i < ZRoads.Length; i++)
                AddRoadStrip(chunkBuckets, collidersRoot, cubeMesh, stripeWhite, medianYellow, sidewalkMat, ZRoads[i], ZRoadTypes[i], isNS: false);

            for (int ix = 1; ix < XRoads.Length - 1; ix += 2)
                for (int iz = 1; iz < ZRoads.Length - 1; iz += 2)
                    TryPlaceTrafficLight(chunkBuckets, cubeMesh, ix, iz);
        }

        private void TryPlaceTrafficLight(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh, int ix, int iz)
        {
            if (XRoadTypes[ix] == RoadType.SideStreet && ZRoadTypes[iz] == RoadType.SideStreet) return;
            float cx = XRoads[ix], cz = ZRoads[iz];
            if (IsInsidePark(cx, cz) || IsInsideSpaceport(cx, cz)) return;
            float rx = GetRoadWidth(XRoadTypes[ix]) * 0.5f + 1.5f;
            float rz = GetRoadWidth(ZRoadTypes[iz]) * 0.5f + 1.5f;
            AddTrafficLightGantry(chunkBuckets, cubeMesh, new Vector3(cx + rx, 0f, cz + rz), Quaternion.identity);
        }

        private void AddRoadStrip(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material stripeWhite, Material medianYellow, Material sidewalkMat,
            float coord, RoadType rt, bool isNS)
        {
            if (rt == RoadType.Expressway)
            {
                AddExpresswayMarkings(chunkBuckets, collidersRoot, cubeMesh, stripeWhite, sidewalkMat, coord, isNS);
                return;
            }
            if (rt == RoadType.MainAvenue)
            {
                float centerShift = isNS ? 160f : 120f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float off = sign * 0.38f;
                    Vector3 mp = isNS ? new Vector3(coord + off, 0.05f, centerShift) : new Vector3(centerShift, 0.05f, coord + off);
                    Vector3 msz = isNS ? new Vector3(0.24f, 0.04f, 1960f) : new Vector3(1960f, 0.04f, 0.24f);
                    AddMeshToChunk(chunkBuckets, mp, medianYellow, cubeMesh, Matrix4x4.TRS(mp, Quaternion.identity, msz));
                }
                return;
            }
            for (float d = -800f; d <= 1060f; d += 18f)
            {
                Vector3 dp = isNS ? new Vector3(coord, 0.05f, d) : new Vector3(d, 0.05f, coord);
                if (IsInsidePark(dp.x, dp.z) || IsInsideSpaceport(dp.x, dp.z)) continue;
                Vector3 dsz = isNS ? new Vector3(0.24f, 0.04f, 6.0f) : new Vector3(6.0f, 0.04f, 0.24f);
                AddMeshToChunk(chunkBuckets, dp, stripeWhite, cubeMesh, Matrix4x4.TRS(dp, Quaternion.identity, dsz));
            }
        }

        private void AddExpresswayMarkings(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Transform collidersRoot, Mesh cubeMesh, Material stripeWhite, Material sidewalkMat, float coord, bool isNS)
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

            float[] laneOffsets = { -10.5f, -5.5f, 5.5f, 10.5f };
            for (float d = -800f; d <= 1060f; d += 18f)
                EmitExpresswayDashes(chunkBuckets, cubeMesh, stripeWhite, coord, d, isNS, laneOffsets);
        }

        private static void EmitExpresswayDashes(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh,
            Material stripeWhite, float coord, float d, bool isNS, float[] laneOffsets)
        {
            for (int l = 0; l < laneOffsets.Length; l++)
            {
                Vector3 dp = isNS ? new Vector3(coord + laneOffsets[l], 0.05f, d) : new Vector3(d, 0.05f, coord + laneOffsets[l]);
                if (IsInsidePark(dp.x, dp.z) || IsInsideSpaceport(dp.x, dp.z)) continue;
                Vector3 dsz = isNS ? new Vector3(0.28f, 0.04f, 7.5f) : new Vector3(7.5f, 0.04f, 0.28f);
                AddMeshToChunk(chunkBuckets, dp, stripeWhite, cubeMesh, Matrix4x4.TRS(dp, Quaternion.identity, dsz));
            }
        }

        private void AddTrafficLightGantry(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh, Vector3 basePos, Quaternion rot)
        {
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh, Matrix4x4.TRS(basePos + new Vector3(0f, 3.2f, 0f), rot, new Vector3(0.32f, 6.4f, 0.32f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh, Matrix4x4.TRS(basePos + new Vector3(-2.6f, 6.1f, 0f), rot, new Vector3(5.2f, 0.25f, 0.25f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.neonGreen, cubeMesh, Matrix4x4.TRS(basePos + new Vector3(-3.8f, 5.75f, 0f), rot, new Vector3(0.55f, 0.45f, 0.45f)));
            AddMeshToChunk(chunkBuckets, basePos, palette.neonRed, cubeMesh, Matrix4x4.TRS(basePos + new Vector3(-2.4f, 5.75f, 0f), rot, new Vector3(0.55f, 0.45f, 0.45f)));
        }

        private void AddStreetlight(Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets, Mesh cubeMesh, Vector3 basePos, Vector3 armDir)
        {
            AddMeshToChunk(chunkBuckets, basePos, palette.citySlate, cubeMesh, Matrix4x4.TRS(basePos + new Vector3(0f, 3.6f, 0f), Quaternion.identity, new Vector3(0.30f, 7.2f, 0.30f)));
            Vector3 headPos = basePos + new Vector3(armDir.x, 7.1f, armDir.z);
            AddMeshToChunk(chunkBuckets, headPos, palette.neonCyan, cubeMesh, Matrix4x4.TRS(headPos, Quaternion.identity, new Vector3(1.3f, 0.20f, 1.3f)));
        }

        private void AddAllThreeTierStops(
            Dictionary<int, Dictionary<Material, List<MeshBatchItem>>> chunkBuckets,
            Mesh cubeMesh, Material medianYellow, List<TaxiStopInfo> roadsideStopCandidates)
        {
            var iconicStops = BuildIconicStopsList();
            for (int i = 0; i < iconicStops.Length; i++)
            {
                stops.Add(iconicStops[i]);
                if (iconicStops[i].tier != 0) continue;
                Vector3 bp = iconicStops[i].position;
                AddMeshToChunk(chunkBuckets, bp, medianYellow, cubeMesh, Matrix4x4.TRS(bp - new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(7f, 0.06f, 14f)));
            }
            AddSubsample(stops, roadsideStopCandidates, 26);
        }

        private static TaxiStopInfo[] BuildIconicStopsList() => new[]
        {
            new TaxiStopInfo { stopName = "Arrêt Boulevard Central (Rue)",           district = "Centre Néon",        position = new Vector3( 11f,  0.18f,   32f), tier = 0 },
            new TaxiStopInfo { stopName = "Jetée de l'Océan (Bord de mer)",          district = "Corniche Océan",     position = new Vector3(120f,  1.15f,-1002f), tier = 0 },
            new TaxiStopInfo { stopName = "Corniche des Palmiers (Plage)",           district = "Corniche Océan",     position = new Vector3(-340f, 0.18f, -810f), tier = 0 },
            new TaxiStopInfo { stopName = "Parc Central Lac (Pont)",                 district = "Parc Central",       position = new Vector3(-290f, 0.18f, -335f), tier = 0 },
            new TaxiStopInfo { stopName = "Spatioport Starship (Piste)",             district = "Spatioport",         position = new Vector3( 660f, 0.28f, -520f), tier = 0 },
            new TaxiStopInfo { stopName = "Autoroute Orbitale Ouest (Anneau)",       district = "Autoroute Orbitale", position = new Vector3(-740f, 0.25f,    0f), tier = 0 },

            new TaxiStopInfo { stopName = "Sky-Plaza Centrale (2ème Étage)",         district = "Centre Néon",        position = new Vector3(   0f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
            new TaxiStopInfo { stopName = "Sky-Plaza Ouest (2ème Étage)",            district = "Quartier Solaire",   position = new Vector3(-290f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
            new TaxiStopInfo { stopName = "Sky-Plaza Étoile (2ème Étage)",           district = "Plaza Étoile",       position = new Vector3( 180f, SecondFloorHeight + 0.2f,  285f), tier = 1 },
            new TaxiStopInfo { stopName = "Terrasse Hyperion (2ème Étage)",          district = "Dôme Nova",          position = new Vector3( 510f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
            new TaxiStopInfo { stopName = "Sky-Plaza Nord (2ème Étage)",             district = "Tour Apex",          position = new Vector3(   0f, SecondFloorHeight + 0.2f,  690f), tier = 1 },
            new TaxiStopInfo { stopName = "Autoroute Orbitale NE (2ème Étage)",      district = "Autoroute Orbitale", position = new Vector3( 510f, SecondFloorHeight + 0.2f,  470f), tier = 1 },
            new TaxiStopInfo { stopName = "Viaduc Vektor Nord (2ème Étage)",         district = "Promenade Vektor",   position = new Vector3(-450f, SecondFloorHeight + 0.2f,  470f), tier = 1 },
            new TaxiStopInfo { stopName = "Viaduc Zénith Est (2ème Étage)",          district = "Cité Zénith",        position = new Vector3( 350f, SecondFloorHeight + 0.2f, -230f), tier = 1 },
            new TaxiStopInfo { stopName = "Plateforme Nord-Ouest (2ème Étage)",      district = "District Cyber",     position = new Vector3(-660f, SecondFloorHeight + 0.2f,  690f), tier = 1 },
            new TaxiStopInfo { stopName = "Passerelle Solaire Sud (2ème Étage)",     district = "Quartier Solaire",   position = new Vector3( 180f, SecondFloorHeight + 0.2f, -420f), tier = 1 },
            new TaxiStopInfo { stopName = "Corniche Océan Sud-Ouest (2ème Étage)",   district = "Corniche Océan",     position = new Vector3(-830f, SecondFloorHeight + 0.2f, -590f), tier = 1 },
            new TaxiStopInfo { stopName = "Spatioport Overlook (2ème Étage)",        district = "Spatioport",         position = new Vector3( 730f, SecondFloorHeight + 0.2f, -590f), tier = 1 },
            new TaxiStopInfo { stopName = "Extrême Nord-Est (2ème Étage)",           district = "Dôme Nova",          position = new Vector3( 950f, SecondFloorHeight + 0.2f,  900f), tier = 1 },
            new TaxiStopInfo { stopName = "Terrasse Cyber Ouest (2ème Étage)",       district = "District Cyber",     position = new Vector3(-660f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
            new TaxiStopInfo { stopName = "Belvédère Est Horizons (2ème Étage)",     district = "Cité Zénith",        position = new Vector3( 950f, SecondFloorHeight + 0.2f,  105f), tier = 1 },
            new TaxiStopInfo { stopName = "Esplanade Apex Nord (2ème Étage)",        district = "Tour Apex",          position = new Vector3( 350f, SecondFloorHeight + 0.2f,  900f), tier = 1 },

            new TaxiStopInfo { stopName = "Sommet Tour Centrale (3ème Étage)",       district = "Centre Néon",        position = new Vector3(   0f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
            new TaxiStopInfo { stopName = "Sky-Deck Ouest (3ème Étage)",             district = "Quartier Solaire",   position = new Vector3(-290f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
            new TaxiStopInfo { stopName = "Sky-Deck Vektor (3ème Étage)",            district = "Promenade Vektor",   position = new Vector3(-450f, ThirdFloorHeight + 0.2f,  470f), tier = 2 },
            new TaxiStopInfo { stopName = "Sky-Deck Étoile (3ème Étage)",            district = "Plaza Étoile",       position = new Vector3( 180f, ThirdFloorHeight + 0.2f,  285f), tier = 2 },
            new TaxiStopInfo { stopName = "Belvédère Hyperion (3ème Étage)",         district = "Dôme Nova",          position = new Vector3( 510f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
            new TaxiStopInfo { stopName = "Observatoire Est (3ème Étage)",           district = "Cité Zénith",        position = new Vector3( 510f, ThirdFloorHeight + 0.2f,  470f), tier = 2 },
            new TaxiStopInfo { stopName = "Panoramique Nord (3ème Étage)",           district = "Tour Apex",          position = new Vector3(   0f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
            new TaxiStopInfo { stopName = "Terrasse Zénith Sud (3ème Étage)",        district = "Cité Zénith",        position = new Vector3( 350f, ThirdFloorHeight + 0.2f, -230f), tier = 2 },
            new TaxiStopInfo { stopName = "Station Express Ciel Ouest (3ème Étage)", district = "District Cyber",     position = new Vector3(-660f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
            new TaxiStopInfo { stopName = "Station Express Ciel Nord (3ème Étage)",  district = "Tour Apex",          position = new Vector3( 180f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
            new TaxiStopInfo { stopName = "Sky-Deck Océan Sud-Ouest (3ème Étage)",   district = "Corniche Océan",     position = new Vector3(-830f, ThirdFloorHeight + 0.2f, -590f), tier = 2 },
            new TaxiStopInfo { stopName = "Belvédère Spatioport (3ème Étage)",       district = "Spatioport",         position = new Vector3( 730f, ThirdFloorHeight + 0.2f, -230f), tier = 2 },
            new TaxiStopInfo { stopName = "Sommet Horizon Nord-Est (3ème Étage)",    district = "Dôme Nova",          position = new Vector3( 950f, ThirdFloorHeight + 0.2f,  900f), tier = 2 },
            new TaxiStopInfo { stopName = "Sky-Deck Nord-Ouest (3ème Étage)",        district = "District Cyber",     position = new Vector3(-660f, ThirdFloorHeight + 0.2f,  690f), tier = 2 },
            new TaxiStopInfo { stopName = "Observatoire Extrême Est (3ème Étage)",   district = "Cité Zénith",        position = new Vector3( 950f, ThirdFloorHeight + 0.2f,  105f), tier = 2 },
            new TaxiStopInfo { stopName = "Apex Nord 36m (3ème Étage)",              district = "Tour Apex",          position = new Vector3(-290f, ThirdFloorHeight + 0.2f,  900f), tier = 2 },
        };

        private static void AddSubsample(List<TaxiStopInfo> dst, List<TaxiStopInfo> src, int targetCount)
        {
            if (src.Count == 0) return;
            int step = Mathf.Max(1, src.Count / targetCount);
            for (int i = 0, added = 0; i < src.Count && added < targetCount; i += step, added++)
                dst.Add(src[i]);
        }
    }
}
