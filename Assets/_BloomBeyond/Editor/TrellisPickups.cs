using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.Core;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// TRELLIS pickups: drop &lt;key&gt;.glb (coin, star_shard, lantern, power_core, firefly_jar, lost_music_note,
    /// piece_of_star_coal) in Art/Trellis/Pickups and this makes Resources/Trellis/&lt;key&gt;.prefab: centred on its
    /// pivot (pickups bob around it), sized to the pickup it replaces, shadows off (cheap on integrated GPUs).
    /// TrellisArt.Dress swaps it in at runtime. Delete the prefab to go back to the built-in look.
    /// </summary>
    public class TrellisPickups : AssetPostprocessor
    {
        public const string SourceFolder = "Assets/_BloomBeyond/Art/Trellis/Pickups";
        public const string OutputFolder = "Assets/_BloomBeyond/Resources/" + TrellisArt.ResourceFolder;
        public const int TriangleBudget = 4000;   // Dozens of coins can be on screen at once.

        /// <summary>Largest dimension (m) for each pickup, matching the built-in shapes.</summary>
        private static readonly Dictionary<string, float> Sizes = new Dictionary<string, float>
        {
            { "coin", 0.55f }, { "star_shard", 1.0f }, { "lantern", 0.8f }, { "power_core", 0.8f },
            { "firefly_jar", 0.5f }, { "lost_music_note", 0.5f }, { "piece_of_star_coal", 0.45f },
        };

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            var todo = new List<string>();
            foreach (string p in imported)
            {
                string path = p.Replace('\\', '/');
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (path.StartsWith(SourceFolder + "/") && (ext == ".glb" || ext == ".gltf")) todo.Add(path);
            }
            if (todo.Count > 0) EditorApplication.delayCall += () => { foreach (string path in todo) Build(path); };
        }

        [MenuItem("Bloom Beyond/TRELLIS/Rebuild Pickup Models")]
        public static void RebuildAll()
        {
            if (!AssetDatabase.IsValidFolder(SourceFolder)) { Debug.Log($"[TRELLIS] No {SourceFolder} folder yet."); return; }
            foreach (string guid in AssetDatabase.FindAssets("", new[] { SourceFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".glb" || ext == ".gltf") Build(path);
            }
        }

        public static string Build(string glbPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (model == null) { Debug.LogError($"[TRELLIS] {glbPath} didn't import as a model. Is the glTFast package installed?"); return null; }
            string key = TrellisArt.Key(Path.GetFileNameWithoutExtension(glbPath));
            float size = Sizes.TryGetValue(key, out float s) ? s : 0.6f;

            var root = new GameObject(key);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;

            Bounds b = Measure(root);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (max > 1e-4f) inst.transform.localScale *= size / max;
            b = Measure(root);
            inst.transform.localPosition -= b.center;   // Centred: pickups spin and bob around their pivot.

            int tris = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (m != null) tris += (int)(m.GetIndexCount(0) / 3);
            }
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);   // Visual only.

            Directory.CreateDirectory(OutputFolder);
            string prefab = $"{OutputFolder}/{key}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            Object.DestroyImmediate(root);
            Debug.Log($"[TRELLIS] pickup '{key}' -> {prefab} ({size} m, {tris} triangles)" +
                      (tris > TriangleBudget ? $"  WARNING: over the {TriangleBudget} triangle budget; raise TRELLIS's mesh simplification." : "") +
                      (Sizes.ContainsKey(key) ? "" : $"  NOTE: '{key}' isn't a known pickup name, so no pickup will use it yet."));
            return prefab;
        }

        private static Bounds Measure(GameObject root)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
