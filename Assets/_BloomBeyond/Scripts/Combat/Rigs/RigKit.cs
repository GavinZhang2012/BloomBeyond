using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// Builds code-made character rigs from primitive meshes (no colliders, so they never touch gameplay):
    /// lit armor parts, additive glow parts, and an "inverted hull" rim outline (a slightly bigger copy of a part
    /// that only draws its back faces, so just a thin glowing edge peeks out around the silhouette).
    /// </summary>
    public static class RigKit
    {
        // Theme colors (#7CE8FF bright rim/visor, #1FB6FF deep rim), as HDR so they bloom.
        public static readonly Color RimBright = new Color(0.49f, 0.91f, 1f) * 1.3f;
        public static readonly Color RimDeep = new Color(0.12f, 0.71f, 1f) * 1.9f;

        private static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        private static readonly Dictionary<Color, Material> litCache = new Dictionary<Color, Material>();
        private static readonly Dictionary<Color, Material> rimCache = new Dictionary<Color, Material>();
        private static readonly HashSet<Material> fxMaterials = new HashSet<Material>();
        private static Shader lit;

        /// <summary>True for glow / rim materials that must keep their own tint (hit flashes skip them).</summary>
        public static bool IsFx(Material m)
        {
            if (m == null) return false;
            if (fxMaterials.Contains(m)) return true;
            return m == ImpactFx.GlowMaterial || m == ImpactFx.CoreMaterial || m == ImpactFx.DustMaterial;
        }

        public static Mesh MeshOf(PrimitiveType type)
        {
            if (meshes.TryGetValue(type, out Mesh m) && m != null) return m;
            GameObject tmp = GameObject.CreatePrimitive(type);
            m = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(tmp);
            meshes[type] = m;
            return m;
        }

        /// <summary>
        /// A shared armor material (cached per color/finish). Cel-shaded with an ink outline (BloomBeyond/Toon) once the
        /// toon material is imported, so every code-built boss, mob and fighter matches the Mixamo characters; until then URP Lit.
        /// Metal reads as a cooler, deeper shade and a brighter rim; very smooth finishes get a small hard highlight.
        /// </summary>
        public static Material Lit(Color color, float metallic = 0.4f, float smoothness = 0.6f)
        {
            var key = new Color(color.r, color.g, color.b, metallic * 0.5f + smoothness * 0.25f);
            if (litCache.TryGetValue(key, out Material m) && m != null) return m;
            if (ToonCharacter.ToonReady)
            {
                Color shade = Color.Lerp(new Color(0.5f, 0.56f, 0.74f), new Color(0.36f, 0.4f, 0.58f), metallic);
                m = ToonCharacter.Toon(color, shade, Color.black, 0.4f + 0.35f * metallic, 0.006f, smoothness >= 0.65f ? 0.035f : 0f);
                litCache[key] = m;
                return m;
            }
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(lit) { name = "Rig Armor (runtime)" };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            litCache[key] = m;
            return m;
        }

        /// <summary>The back-face-only additive material used for rim outlines (cached per color).</summary>
        public static Material Rim(Color hdr)
        {
            if (rimCache.TryGetValue(hdr, out Material m) && m != null) return m;
            Material glow = ImpactFx.GlowMaterial;
            if (glow == null) return null;
            m = new Material(glow) { name = "Rig Rim (runtime)" };
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 1f);   // Cull FRONT faces: only the far shell shows.
            m.SetColor("_BaseColor", hdr);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hdr);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 20;
            rimCache[hdr] = m;
            fxMaterials.Add(m);
            return m;
        }

        /// <summary>An empty joint (pivot) to rotate.</summary>
        public static Transform Joint(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        /// <summary>A solid lit part. rim > 0 adds an outline that thick (world units) in rimColor.</summary>
        public static MeshRenderer Part(string name, Transform parent, PrimitiveType shape, Vector3 pos, Vector3 size,
                                        Material mat, Vector3 euler = default, float rim = 0f, Color rimColor = default)
            => Part(name, parent, MeshOf(shape), pos, size, mat, euler, rim, rimColor);

        /// <summary>The same, with any mesh made to fit a 1x1x1 box (like the primitives): see Model().</summary>
        public static MeshRenderer Part(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 size,
                                        Material mat, Vector3 euler = default, float rim = 0f, Color rimColor = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            if (modelMeshes.Contains(mesh))
            {
                // Fit the sculpted mesh to exactly 'size', centred on 'pos', whatever units it was imported in.
                Bounds b = mesh.bounds;
                Vector3 k = new Vector3(size.x / Mathf.Max(1e-4f, b.size.x), size.y / Mathf.Max(1e-4f, b.size.y), size.z / Mathf.Max(1e-4f, b.size.z));
                go.transform.localScale = k;
                go.transform.localPosition = pos - go.transform.localRotation * Vector3.Scale(b.center, k);
            }
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (rim > 0f) AddRim(go.transform, mesh, size, rim, rimColor);
            return r;
        }

        private static Dictionary<string, Mesh> models;
        private static readonly HashSet<Mesh> modelMeshes = new HashSet<Mesh>();

        /// <summary>
        /// A sculpted part from Resources/Models/FrogParts.obj (made in Blender; each part fills a centred
        /// 1x1x1 box, front = +Z). Falls back to 'fallback' if the file is missing.
        /// Parts: Frog_Head, Frog_Body, Frog_Foot, Frog_Hand.
        /// </summary>
        public static Mesh Model(string part, PrimitiveType fallback = PrimitiveType.Sphere)
        {
            if (models == null)
            {
                models = new Dictionary<string, Mesh>();
                var file = Resources.Load<GameObject>("Models/FrogParts");
                if (file != null)
                    foreach (MeshFilter mf in file.GetComponentsInChildren<MeshFilter>(true))
                        if (mf.sharedMesh != null) { models[mf.name] = mf.sharedMesh; modelMeshes.Add(mf.sharedMesh); }
            }
            foreach (KeyValuePair<string, Mesh> kv in models)
                if (kv.Value != null && kv.Key.StartsWith(part)) return kv.Value;
            return MeshOf(fallback);
        }

        /// <summary>A part that glows (additive, HDR tint). Not outlined; no shadows.</summary>
        public static MeshRenderer GlowPart(string name, Transform parent, PrimitiveType shape, Vector3 pos, Vector3 size,
                                            Color hdr, Vector3 euler = default)
        {
            MeshRenderer r = Part(name, parent, shape, pos, size, ImpactFx.CoreMaterial, euler);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            FxKit.Tint(r, hdr);
            return r;
        }

        private static void AddRim(Transform part, Mesh shape, Vector3 size, float thickness, Color color)
        {
            Material m = Rim(color);
            if (m == null) return;
            var go = new GameObject("Rim");   // Named "Rim": after-images and hit flashes skip these.
            go.transform.SetParent(part, false);
            // Grow by the same world thickness on every axis, whatever the part's proportions.
            go.transform.localScale = new Vector3(1f + 2f * thickness / Mathf.Max(0.01f, size.x),
                                                  1f + 2f * thickness / Mathf.Max(0.01f, size.y),
                                                  1f + 2f * thickness / Mathf.Max(0.01f, size.z));
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Hides the old placeholder model(s) under 'visual', except the ones named in 'keep'.</summary>
        public static void HideOld(Transform visual, params string[] keep)
        {
            foreach (Transform child in visual)
            {
                if (System.Array.IndexOf(keep, child.name) >= 0) continue;
                child.gameObject.SetActive(false);
            }
        }

        /// <summary>Critically-ish damped spring step (for recoil wobbles). Real values in, game dt.</summary>
        public static void Spring(ref float x, ref float v, float target, float stiffness, float damping, float dt)
        {
            float c = 2f * damping * Mathf.Sqrt(stiffness);
            v += (-(x - target) * stiffness - c * v) * dt;
            x += v * dt;
        }
    }
}
