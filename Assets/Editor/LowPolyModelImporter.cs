#if UNITY_EDITOR
using System;
using UnityEditor;

namespace NeonKouba.Editor
{
    /// <summary>
    /// Automatically configures low-poly FBX models imported under Assets/Models/
    /// so meshes remain readable for chunk batching while disabling unused animation/light/camera imports.
    /// </summary>
    public sealed class LowPolyModelImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Models/", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.globalScale = 1.0f;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.generateSecondaryUV = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
#endif
