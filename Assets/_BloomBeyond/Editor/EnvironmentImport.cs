using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Import settings for the Blender environment sets (Blender/env → Art/Environment/<Set>/<Set>_<Layer>.fbx):
    /// static scenery only. No rig, animation, cameras, lights or colliders; axis conversion baked so every
    /// object arrives with rotation 0 and scale 1 at its true arena position. Materials keep their Blender slot
    /// names (ENV_Rock, ENV_Cap_Cyan...) so EnvironmentKit can swap in the project's own materials by name.
    /// </summary>
    internal sealed class EnvironmentImport : AssetPostprocessor
    {
        public const string Root = "Assets/_BloomBeyond/Art/Environment/";

        public override uint GetVersion() => 2;   // 2: smoothed normals (re-imports every set)

        private void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.addCollider = false;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Low;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            // Smooth shading up to 55 degrees: rough rock, cliff and mushroom facets blend, real corners (steps, pillars,
            // frames) stay crisp.
            mi.importNormals = ModelImporterNormals.Calculate;
            mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
            mi.normalSmoothingSource = ModelImporterNormalSmoothingSource.FromAngle;
            mi.normalSmoothingAngle = 55f;
            mi.importTangents = ModelImporterTangents.None;    // No normal maps on this set.
            mi.generateSecondaryUV = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }
}
