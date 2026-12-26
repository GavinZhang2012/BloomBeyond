using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// TRELLIS characters, from an AI-made statue to a rigged, animated game character (no Blender needed).
    ///
    ///   1. TRELLIS demo -> download the .glb -> save it as Art/Trellis/Characters/&lt;Name&gt;.glb (Hero.glb for the hero).
    ///      (glTFast imports it.)
    ///   2. Bloom Beyond > TRELLIS > Export Characters for Mixamo: writes TrellisExport/&lt;Name&gt;_for_Mixamo.zip
    ///      (an OBJ standing on the floor, facing +Z, plus its material and texture) next to the Assets folder.
    ///   3. mixamo.com > Upload Character > that zip > place the markers > Download: FBX for Unity, With Skin, T-pose.
    ///   4. Save the download as Art/Trellis/Characters/Rigged/&lt;Name&gt;.fbx. This script then imports it as a
    ///      Humanoid, scales it to X Bot's height (so every Mixamo clip and every gear mount fits), gives it the
    ///      textured toon material and saves Resources/Characters/Trellis/&lt;Name&gt;.prefab.
    ///      The game picks that prefab up by name (ToonCharacter.CustomBody): "Hero" replaces the hero's X Bot body.
    /// </summary>
    public class TrellisCharacters : AssetPostprocessor
    {
        public const string SourceFolder = "Assets/_BloomBeyond/Art/Trellis/Characters";
        public const string RiggedFolder = SourceFolder + "/Rigged";
        public const string OutputFolder = "Assets/_BloomBeyond/Resources/Characters/Trellis";
        public const float TargetHeight = 1.78f;   // ToonCharacter.ModelHeight (X Bot standing).
        public const int TriangleBudget = 30000;    // Integrated GPUs: keep a hero under this.

        public static string ExportFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TrellisExport"));

        // ================================================================== 1-2: TRELLIS .glb -> Mixamo zip

        [MenuItem("Bloom Beyond/TRELLIS/Export Characters for Mixamo")]
        public static void ExportAllForMixamo()
        {
            var made = new List<string>();
            if (AssetDatabase.IsValidFolder(SourceFolder))
                foreach (string guid in AssetDatabase.FindAssets("", new[] { SourceFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetDirectoryName(path).Replace('\\', '/') != SourceFolder) continue;   // Not the Rigged folder.
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    if (ext != ".glb" && ext != ".gltf") continue;
                    string zip = ExportForMixamo(path);
                    if (zip != null) made.Add(zip);
                }
            string msg = made.Count == 0
                ? $"No TRELLIS .glb files in {SourceFolder} (or glTFast isn't installed)."
                : "Made:\n" + string.Join("\n", made) + "\n\nUpload each zip at mixamo.com (Upload Character), then save the rigged FBX download in " + RiggedFolder + ".";
            Debug.Log("[TRELLIS] " + msg);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("TRELLIS -> Mixamo", msg, "OK");
                if (made.Count > 0) EditorUtility.RevealInFinder(made[0]);
            }
        }

        /// <summary>Writes &lt;Name&gt;_for_Mixamo.zip for one imported .glb. Returns the zip path, or null.</summary>
        public static string ExportForMixamo(string glbPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (model == null) { Debug.LogError($"[TRELLIS] {glbPath} didn't import as a model. Is the glTFast package installed?"); return null; }
            string name = Path.GetFileNameWithoutExtension(glbPath);

            GameObject inst = Object.Instantiate(model);
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;

                // Every mesh in world space (skinned ones baked), so the OBJ is exactly what the .glb shows.
                var parts = new List<(Mesh mesh, Matrix4x4 m, Material[] mats, bool temp)>();
                foreach (MeshFilter f in inst.GetComponentsInChildren<MeshFilter>())
                    if (f.sharedMesh != null) parts.Add((f.sharedMesh, f.transform.localToWorldMatrix, f.GetComponent<Renderer>()?.sharedMaterials, false));
                foreach (SkinnedMeshRenderer s in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (s.sharedMesh == null) continue;
                    var baked = new Mesh();
                    s.BakeMesh(baked, true);
                    parts.Add((baked, BakedToWorld(s), s.sharedMaterials, true));
                }
                if (parts.Count == 0) { Debug.LogError($"[TRELLIS] {glbPath} has no meshes."); return null; }

                // Stand it on the floor, centered, about 1.8 m tall (Mixamo's autorigger likes a real-size person).
                var b = new Bounds();
                bool any = false;
                foreach (var p in parts)
                    foreach (Vector3 v in p.mesh.vertices)
                    {
                        Vector3 w = p.m.MultiplyPoint3x4(v);
                        if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                    }
                float scale = b.size.y > 1e-4f ? 1.8f / b.size.y : 1f;
                Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);

                Directory.CreateDirectory(ExportFolder);
                string work = Path.Combine(ExportFolder, name + "_for_Mixamo");
                if (Directory.Exists(work)) Directory.Delete(work, true);
                Directory.CreateDirectory(work);

                var obj = new StringBuilder();
                var mtl = new StringBuilder();
                var ci = CultureInfo.InvariantCulture;
                obj.AppendLine($"# {name}: TRELLIS model exported by Bloom Beyond for Mixamo");
                obj.AppendLine($"mtllib {name}.mtl");
                var written = new Dictionary<Material, string>();
                int baseIndex = 1, tris = 0;
                foreach (var p in parts)
                {
                    Vector3[] vs = p.mesh.vertices;
                    Vector3[] ns = p.mesh.normals;
                    Vector2[] uvs = p.mesh.uv;
                    Matrix4x4 nm = p.m.inverse.transpose;
                    // Unity is left-handed, OBJ right-handed: mirror X and flip the winding.
                    foreach (Vector3 v in vs)
                    {
                        Vector3 w = (p.m.MultiplyPoint3x4(v) + offset) * scale;
                        obj.AppendLine(string.Format(ci, "v {0:0.######} {1:0.######} {2:0.######}", -w.x, w.y, w.z));
                    }
                    bool hasN = ns != null && ns.Length == vs.Length;
                    bool hasUv = uvs != null && uvs.Length == vs.Length;
                    if (hasN) foreach (Vector3 n in ns) { Vector3 w = nm.MultiplyVector(n).normalized; obj.AppendLine(string.Format(ci, "vn {0:0.####} {1:0.####} {2:0.####}", -w.x, w.y, w.z)); }
                    if (hasUv) foreach (Vector2 uv in uvs) obj.AppendLine(string.Format(ci, "vt {0:0.######} {1:0.######}", uv.x, uv.y));

                    for (int sub = 0; sub < p.mesh.subMeshCount; sub++)
                    {
                        Material mat = p.mats != null && p.mats.Length > 0 ? p.mats[Mathf.Min(sub, p.mats.Length - 1)] : null;
                        string mtlName = WriteMaterial(mat, name, work, mtl, written);
                        obj.AppendLine($"usemtl {mtlName}");
                        int[] t = p.mesh.GetTriangles(sub);
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            obj.AppendLine("f " + Corner(t[i] + baseIndex, hasUv, hasN) + " " + Corner(t[i + 2] + baseIndex, hasUv, hasN) + " " + Corner(t[i + 1] + baseIndex, hasUv, hasN));
                            tris++;
                        }
                    }
                    baseIndex += vs.Length;
                }
                File.WriteAllText(Path.Combine(work, name + ".obj"), obj.ToString());
                File.WriteAllText(Path.Combine(work, name + ".mtl"), mtl.ToString());
                foreach (var p in parts) if (p.temp) Object.DestroyImmediate(p.mesh);

                string zip = Path.Combine(ExportFolder, name + "_for_Mixamo.zip");
                if (File.Exists(zip)) File.Delete(zip);
                ZipFile.CreateFromDirectory(work, zip);
                Debug.Log($"[TRELLIS] {name}: {tris} triangles, {written.Count} material(s) -> {zip}" +
                          (tris > TriangleBudget ? $"  WARNING: over the {TriangleBudget} triangle budget for integrated GPUs; raise TRELLIS's mesh simplification and export again." : ""));
                return zip;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        private static string Corner(int i, bool uv, bool n) => uv && n ? $"{i}/{i}/{i}" : uv ? $"{i}/{i}" : n ? $"{i}//{i}" : $"{i}";

        private static string WriteMaterial(Material mat, string name, string folder, StringBuilder mtl, Dictionary<Material, string> written)
        {
            if (mat != null && written.TryGetValue(mat, out string done)) return done;
            string mtlName = $"{name}_mat{written.Count}";
            if (mat != null) written[mat] = mtlName;
            mtl.AppendLine($"newmtl {mtlName}");
            mtl.AppendLine("Kd 1 1 1");
            Texture tex = MainTexture(mat);
            if (tex != null)
            {
                string png = mtlName + ".png";
                File.WriteAllBytes(Path.Combine(folder, png), ReadablePng(tex));
                mtl.AppendLine($"map_Kd {png}");
            }
            mtl.AppendLine();
            return mtlName;
        }

        /// <summary>The color texture of a glTFast / URP / Standard material.</summary>
        public static Texture MainTexture(Material m)
        {
            if (m == null) return null;
            foreach (string p in new[] { "baseColorTexture", "_BaseMap", "_MainTex", "baseColorMap" })
                if (m.HasProperty(p) && m.GetTexture(p) != null) return m.GetTexture(p);
            return m.mainTexture;
        }

        /// <summary>Any texture as PNG bytes (imported textures aren't CPU-readable, so it goes through a blit).</summary>
        private static byte[] ReadablePng(Texture t)
        {
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            byte[] png = copy.EncodeToPNG();
            Object.DestroyImmediate(copy);
            return png;
        }

        // ================================================================== 3-4: Mixamo FBX -> game character

        private bool InRigged => assetPath.Replace('\\', '/').StartsWith(RiggedFolder + "/") && assetPath.ToLowerInvariant().EndsWith(".fbx");

        private void OnPreprocessModel()
        {
            if (!InRigged) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            var todo = new List<string>();
            foreach (string p in imported)
            {
                string path = p.Replace('\\', '/');
                if (path.StartsWith(RiggedFolder + "/") && path.ToLowerInvariant().EndsWith(".fbx")) todo.Add(path);
            }
            if (todo.Count > 0) EditorApplication.delayCall += () => { foreach (string path in todo) BuildCharacter(path); };
        }

        [MenuItem("Bloom Beyond/TRELLIS/Rebuild Rigged Characters")]
        public static void RebuildAll()
        {
            if (!AssetDatabase.IsValidFolder(RiggedFolder)) { Debug.Log($"[TRELLIS] No {RiggedFolder} folder yet."); return; }
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { RiggedFolder }))
                BuildCharacter(AssetDatabase.GUIDToAssetPath(guid));
        }

        /// <summary>Mixamo FBX -> Resources/Characters/Trellis/&lt;Name&gt;.prefab. Returns the prefab path, or null.</summary>
        public static string BuildCharacter(string fbxPath)
        {
            string name = Path.GetFileNameWithoutExtension(fbxPath);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (model == null || importer == null) return null;
            Animator src = model.GetComponent<Animator>();
            if (src == null || src.avatar == null || !src.avatar.isValid || !src.avatar.isHuman)
            {
                Debug.LogError($"[TRELLIS] {fbxPath}: no humanoid skeleton. Download it from Mixamo as 'FBX for Unity', 'With Skin', after the auto-rigger has run.");
                return null;
            }

            // 1. Scale to X Bot's height at import (a scaled prefab root would be overwritten by ToonCharacter.Spawn).
            float h = BodyHeight(model);
            if (h > 1e-3f && Mathf.Abs(h - TargetHeight) / TargetHeight > 0.02f)
            {
                importer.globalScale *= TargetHeight / h;
                importer.SaveAndReimport();   // Comes back here through OnPostprocessAllAssets.
                return null;
            }

            // 2. Textured toon material (the Mixamo FBX's own texture, else the original TRELLIS .glb's: same UVs).
            Directory.CreateDirectory(OutputFolder);
            Texture tex = null;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials) if (tex == null) tex = MainTexture(m);
            if (tex == null)
            {
                foreach (string ext in new[] { ".glb", ".gltf" })
                {
                    var glb = AssetDatabase.LoadAssetAtPath<GameObject>($"{SourceFolder}/{name}{ext}");
                    if (glb == null) continue;
                    foreach (Renderer r in glb.GetComponentsInChildren<Renderer>(true))
                        foreach (Material m in r.sharedMaterials) if (tex == null) tex = MainTexture(m);
                }
            }
            Material toon = ToonMaterial(name, tex);

            // 3. The prefab: the rigged model with the toon material, shadows on.
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            int tris = 0;
            foreach (SkinnedMeshRenderer r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = toon;
                r.sharedMaterials = mats;
                r.updateWhenOffscreen = true;
                if (r.sharedMesh != null) tris += r.sharedMesh.triangles.Length / 3;
            }
            Animator anim = inst.GetComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            string prefabPath = $"{OutputFolder}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            Object.DestroyImmediate(inst);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TRELLIS] {name}: rigged character ready at {prefabPath} ({BodyHeight(model):0.00} m before game scaling, {tris} triangles, texture {(tex != null ? tex.name : "NONE")})" +
                      (tris > TriangleBudget ? $"  WARNING: over the {TriangleBudget} triangle budget for integrated GPUs." : ""));
            return prefabPath;
        }

        private static float BodyHeight(GameObject model)
        {
            GameObject inst = Object.Instantiate(model);
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            bool any = false;
            var b = new Bounds();
            foreach (SkinnedMeshRenderer r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null) continue;
                var baked = new Mesh();
                r.BakeMesh(baked, true);
                Matrix4x4 m = BakedToWorld(r);
                foreach (Vector3 v in baked.vertices)
                {
                    Vector3 w = m.MultiplyPoint3x4(v);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
                Object.DestroyImmediate(baked);
            }
            Object.DestroyImmediate(inst);
            return any ? b.size.y : 0f;
        }

        /// <summary>BakeMesh(…, true) already applies the renderer's scale: only its position and rotation are left.</summary>
        private static Matrix4x4 BakedToWorld(SkinnedMeshRenderer r) => Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);

        /// <summary>Which painted color glows on each character (its visor, lava cracks, core), and how much. 0 = none.</summary>
        private static (Color key, float amount) Glow(string name)
        {
            Color cyan = new Color(0.3f, 1f, 1f), lava = new Color(1f, 0.45f, 0.1f);
            switch (name)
            {
                case "Hero": return (cyan, 1f);         // Visor, collar and suit lines.
                case "Brakka": return (lava, 1.5f);     // Furnace core and eye slit.
                case "Obsidian": return (lava, 1.5f);   // Lava cracks.
                default: return (cyan, 0f);             // Corvus' gold trim and Lumen's pale fluff would glow too much.
            }
        }

        private static Material ToonMaterial(string name, Texture tex)
        {
            string path = $"{OutputFolder}/{name}_Toon.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("BloomBeyond/ToonTextured");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
                // House style for heroes (same shade, rim and outline as the X Bot hero); tweak the .mat freely after.
                m.SetColor("_ShadeColor", new Color(0.46f, 0.55f, 0.74f));
                m.SetFloat("_RimStrength", 0.75f);
                m.SetFloat("_OutlineWidth", 0.0045f);
                m.SetFloat("_HighlightSize", 0.04f);
                (Color key, float amount) glow = Glow(name);
                m.SetColor("_GlowKey", glow.key);
                m.SetFloat("_GlowFromTexture", glow.amount);
            }
            else if (m.shader != shader) m.shader = shader;
            m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
