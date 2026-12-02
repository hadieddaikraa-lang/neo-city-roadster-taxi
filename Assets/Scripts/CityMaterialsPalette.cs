using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NeonKouba
{
    /// <summary>
    /// Shared stylized cartoon-cyber URP material palette for Neo City 2099.
    /// Reuses instanced materials across the entire 2.4 km city, Tesla Roadster, roads, and props.
    /// </summary>
    [CreateAssetMenu(fileName = "CityMaterialsPalette", menuName = "Neo City/Materials Palette")]
    public sealed class CityMaterialsPalette : ScriptableObject
    {
        public Material taxiYellow;
        public Material taxiBlack;
        public Material taxiWhite;
        public Material glassDark;
        public Material neonCyan;
        public Material neonYellow;
        public Material neonMagenta;
        public Material neonOrange;
        public Material neonRed;
        public Material cityWhite;
        public Material citySlate;
        public Material cityAccentTeal;
        public Material cityAccentCoral;
        public Material windowGlow;
        public Material roadDark;
        public Material neonGreen;
        public Material rimSilver;
        public Material tireDark;
        public Material plumeWhite;
        public Material roadStripeWhite;
        public Material sidewalkLight;
        public Material grassGreen;
        public Material waterCyan;
        public Material sandWarm;
        public Material foliageGreen;
        public Material trunkBrown;
        public Material chromeSilver;

        private Dictionary<string, Material> _lookup;

        public void BuildLookup()
        {
            _lookup = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_TaxiYellow",      taxiYellow },
                { "Mat_TaxiBlack",       taxiBlack },
                { "Mat_TaxiWhite",       taxiWhite },
                { "Mat_GlassDark",       glassDark },
                { "Mat_NeonCyan",        neonCyan },
                { "Mat_NeonYellow",      neonYellow },
                { "Mat_NeonMagenta",     neonMagenta },
                { "Mat_NeonOrange",      neonOrange },
                { "Mat_NeonRed",         neonRed },
                { "Mat_CityWhite",       cityWhite },
                { "Mat_CitySlate",       citySlate },
                { "Mat_CityAccentTeal",  cityAccentTeal },
                { "Mat_CityAccentCoral", cityAccentCoral },
                { "Mat_WindowGlow",      windowGlow },
                { "Mat_RoadDark",        roadDark },
                { "Mat_NeonGreen",       neonGreen },
                { "Mat_RimSilver",       rimSilver },
                { "Mat_TireDark",        tireDark },
                { "Mat_PlumeWhite",      plumeWhite },
                { "Mat_RoadStripeWhite", roadStripeWhite },
                { "Mat_SidewalkLight",   sidewalkLight },
                { "Mat_GrassGreen",      grassGreen },
                { "Mat_WaterCyan",       waterCyan },
                { "Mat_SandWarm",        sandWarm },
                { "Mat_FoliageGreen",    foliageGreen },
                { "Mat_TrunkBrown",      trunkBrown },
                { "Mat_ChromeSilver",    chromeSilver },
            };
        }

        public Material ResolveMaterialName(string rawName)
        {
            if (_lookup == null || _lookup.Count == 0)
                BuildLookup();

            if (string.IsNullOrEmpty(rawName))
                return citySlate;

            string clean = rawName.Replace(" (Instance)", "").Trim();
            if (_lookup.TryGetValue(clean, out var found) && found != null)
                return found;

            foreach (var kvp in _lookup)
            {
                if (clean.StartsWith(kvp.Key, System.StringComparison.OrdinalIgnoreCase) && kvp.Value != null)
                    return kvp.Value;
            }

            return citySlate;
        }

        public void ApplyToHierarchy(GameObject root)
        {
            if (root == null) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    string matName = mats[m] != null ? mats[m].name : string.Empty;
                    Material mapped = ResolveMaterialName(matName);
                    if (mapped != null && mats[m] != mapped)
                    {
                        mats[m] = mapped;
                        changed = true;
                    }
                }
                if (changed)
                    r.sharedMaterials = mats;
            }
        }

#if UNITY_EDITOR
        public static CityMaterialsPalette CreateOrLoadEditorPalette()
        {
            const string assetDir = "Assets/Materials";
            const string palettePath = assetDir + "/CityMaterialsPalette.asset";
            if (!AssetDatabase.IsValidFolder(assetDir))
                AssetDatabase.CreateFolder("Assets", "Materials");

            var palette = AssetDatabase.LoadAssetAtPath<CityMaterialsPalette>(palettePath);
            if (palette == null)
            {
                palette = CreateInstance<CityMaterialsPalette>();
                AssetDatabase.CreateAsset(palette, palettePath);
            }

            palette.taxiYellow      = CreateOrUpdateLitMat(assetDir + "/Mat_TaxiYellow.mat",      new Color(1.00f, 0.78f, 0.04f), 0.25f, new Color(0.28f, 0.20f, 0.00f));
            palette.taxiBlack       = CreateOrUpdateLitMat(assetDir + "/Mat_TaxiBlack.mat",       new Color(0.08f, 0.09f, 0.11f), 0.35f, new Color(0.05f, 0.06f, 0.08f));
            palette.taxiWhite       = CreateOrUpdateLitMat(assetDir + "/Mat_TaxiWhite.mat",       new Color(0.96f, 0.97f, 0.99f), 0.52f, new Color(0.32f, 0.34f, 0.38f));
            palette.glassDark       = CreateOrUpdateLitMat(assetDir + "/Mat_GlassDark.mat",       new Color(0.06f, 0.14f, 0.24f), 0.88f, new Color(0.24f, 0.42f, 0.64f));
            palette.cityWhite       = CreateOrUpdateLitMat(assetDir + "/Mat_CityWhite.mat",       new Color(0.88f, 0.91f, 0.95f), 0.12f, new Color(0.10f, 0.12f, 0.16f));
            palette.citySlate       = CreateOrUpdateLitMat(assetDir + "/Mat_CitySlate.mat",       new Color(0.18f, 0.22f, 0.29f), 0.22f, new Color(0.06f, 0.08f, 0.12f));
            palette.cityAccentTeal  = CreateOrUpdateLitMat(assetDir + "/Mat_CityAccentTeal.mat",  new Color(0.08f, 0.64f, 0.70f), 0.30f, new Color(0.04f, 0.22f, 0.26f));
            palette.cityAccentCoral = CreateOrUpdateLitMat(assetDir + "/Mat_CityAccentCoral.mat", new Color(0.95f, 0.42f, 0.28f), 0.20f, new Color(0.20f, 0.08f, 0.04f));
            palette.roadDark        = CreateOrUpdateLitMat(assetDir + "/Mat_RoadDark.mat",        new Color(0.11f, 0.12f, 0.15f), 0.14f, new Color(0.03f, 0.04f, 0.06f));
            palette.rimSilver       = CreateOrUpdateLitMat(assetDir + "/Mat_RimSilver.mat",       new Color(0.84f, 0.88f, 0.92f), 0.85f, new Color(0.55f, 0.60f, 0.66f));
            palette.tireDark        = CreateOrUpdateLitMat(assetDir + "/Mat_TireDark.mat",        new Color(0.06f, 0.06f, 0.07f), 0.08f, new Color(0.02f, 0.02f, 0.02f));
            palette.roadStripeWhite = CreateOrUpdateLitMat(assetDir + "/Mat_RoadStripeWhite.mat", new Color(0.93f, 0.95f, 0.98f), 0.10f, new Color(0.10f, 0.10f, 0.12f));
            palette.sidewalkLight   = CreateOrUpdateLitMat(assetDir + "/Mat_SidewalkLight.mat",   new Color(0.68f, 0.72f, 0.78f), 0.10f, new Color(0.08f, 0.08f, 0.10f));
            palette.grassGreen      = CreateOrUpdateLitMat(assetDir + "/Mat_GrassGreen.mat",      new Color(0.18f, 0.66f, 0.30f), 0.06f, new Color(0.05f, 0.12f, 0.06f));
            palette.waterCyan       = CreateOrUpdateLitMat(assetDir + "/Mat_WaterCyan.mat",       new Color(0.06f, 0.64f, 0.84f), 0.85f, new Color(0.35f, 0.60f, 0.72f));
            palette.sandWarm        = CreateOrUpdateLitMat(assetDir + "/Mat_SandWarm.mat",        new Color(0.92f, 0.82f, 0.56f), 0.05f, new Color(0.10f, 0.09f, 0.06f));
            palette.foliageGreen    = CreateOrUpdateLitMat(assetDir + "/Mat_FoliageGreen.mat",    new Color(0.14f, 0.58f, 0.26f), 0.12f, new Color(0.06f, 0.14f, 0.07f));
            palette.trunkBrown      = CreateOrUpdateLitMat(assetDir + "/Mat_TrunkBrown.mat",      new Color(0.42f, 0.28f, 0.16f), 0.08f, new Color(0.08f, 0.05f, 0.03f));
            palette.chromeSilver    = CreateOrUpdateLitMat(assetDir + "/Mat_ChromeSilver.mat",    new Color(0.86f, 0.90f, 0.95f), 0.90f, new Color(0.65f, 0.72f, 0.80f));

            palette.neonCyan        = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonCyan.mat",        new Color(0.06f, 0.95f, 1.00f), 2.3f);
            palette.neonYellow      = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonYellow.mat",      new Color(1.00f, 0.88f, 0.14f), 2.2f);
            palette.neonMagenta     = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonMagenta.mat",     new Color(1.00f, 0.14f, 0.66f), 2.3f);
            palette.neonOrange      = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonOrange.mat",      new Color(1.00f, 0.45f, 0.05f), 2.4f);
            palette.neonRed         = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonRed.mat",         new Color(1.00f, 0.10f, 0.14f), 2.4f);
            palette.windowGlow      = CreateOrUpdateNeonMat(assetDir + "/Mat_WindowGlow.mat",      new Color(0.42f, 0.86f, 1.00f), 1.45f);
            palette.neonGreen       = CreateOrUpdateNeonMat(assetDir + "/Mat_NeonGreen.mat",       new Color(0.15f, 1.00f, 0.42f), 2.3f);
            palette.plumeWhite      = CreateOrUpdateNeonMat(assetDir + "/Mat_PlumeWhite.mat",      new Color(0.86f, 0.97f, 1.00f), 2.8f);

            palette.BuildLookup();
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            return palette;
        }

        private static Material CreateOrUpdateLitMat(string path, Color baseColor, float smoothness, Color specular)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", specular);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateNeonMat(string path, Color baseColor, float hdrIntensity)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color hdr = baseColor * hdrIntensity;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdr);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdr);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
#endif
    }
}
