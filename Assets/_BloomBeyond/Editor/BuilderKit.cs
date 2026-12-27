using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Shared toolbox for the scene builders: URP setup, physics layers, materials, primitives,
    /// lights, post-processing volumes and small Inspector-setting helpers.
    /// "internal" = usable by every script in this Editor assembly, invisible outside it.
    /// </summary>
    internal static class Kit
    {
        public const string Root = "Assets/_BloomBeyond";

        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private static Shader lit, unlit, particles;

        // =====================================================================
        // Project setup
        // =====================================================================

        public static void Begin()
        {
            cache.Clear();
            foreach (string f in new[] { "Art/Materials", "Art/Textures", "Prefabs/Combat", "Scenes/Arenas", "Scenes/Planets", "Scenes/Menus", "Scenes/Test","Settings", "Settings/Volumes" })
                EnsureFolder($"{Root}/{f}");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            SetupUrp();
            SetupLayers();
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (lit == null) Debug.LogError("[Bloom Beyond] URP shaders not found. Is the Universal RP package installed?");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>
        /// Creates the URP asset (Godot: the project's rendering settings) and makes it active.
        /// Tuned for a laptop iGPU: one shadow cascade, SMAA on the camera instead of MSAA.
        /// </summary>
        private static void SetupUrp()
        {
            string rendererPath = $"{Root}/Settings/BloomBeyond_URP_Renderer.asset";
            string assetPath = $"{Root}/Settings/BloomBeyond_URP.asset";

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                    var post = AssetDatabase.LoadAssetAtPath<Object>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                    if (post != null) SetProps(renderer, so => SetIfExists(so, "postProcessData", post));
                }
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            SetProps(asset, so =>
            {
                SetIfExists(so, "m_SupportsHDR", true);
                SetIfExists(so, "m_MSAA", 1);
                SetIfExists(so, "m_ShadowDistance", 45f);
                SetIfExists(so, "m_ShadowCascadeCount", 1);
                SetIfExists(so, "m_MainLightShadowsSupported", true);
                SetIfExists(so, "m_SoftShadowsSupported", true);
                SetIfExists(so, "m_MainLightShadowmapResolution", 2048);
            });

            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = null;   // Every quality level uses the default asset above.
            AssetDatabase.SaveAssets();
        }

        /// <summary>Adds our physics layers (Tags and Layers settings) if they're missing.</summary>
        private static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            string[] wanted = { "Ground", "Platform", "Player", "Enemy" };
            for (int i = 0; i < wanted.Length; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(8 + i);
                if (slot.stringValue != wanted[i]) slot.stringValue = wanted[i];
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static int Layer(string name) => Mathf.Max(0, LayerMask.NameToLayer(name));

        // =====================================================================
        // Materials (cached by name, saved under Art/Materials)
        // =====================================================================

        private static Material LoadOrCreate(string name, Shader shader)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            string path = $"{Root}/Art/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = shader;
            cache[name] = m;
            return m;
        }

        /// <summary>A lit, matte "toy" material. Optional emission makes parts glow.</summary>
        public static Material Mat(string name, Color color, float smoothness = 0.25f, Color? emission = null, float metallic = 0f)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Material m = LoadOrCreate(name, lit);
            // Natural surfaces (grass, moss, sand, rock, wood...) get a soft tiling variation map, so big areas read as
            // patchy ground instead of one flat paint colour. The map averages ~0.92, so the colour is lifted to match.
            bool natural = emission == null && !name.StartsWith("Env_") && NaturalSurface.IsMatch(name);   // (Blender kit meshes carry no UVs)
            m.SetTexture("_BaseMap", natural ? GroundNoise() : null);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetColor("_BaseColor", natural ? new Color(Mathf.Min(1f, color.r * 1.08f), Mathf.Min(1f, color.g * 1.08f), Mathf.Min(1f, color.b * 1.08f), color.a) : color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.SetColor("_EmissionColor", emission.Value);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Unlit color. Values above 1 (HDR) glow through the bloom effect: lanterns, bubbles, eyes.
        /// Also used for flat background layers (clean, cheap, no lighting).
        /// </summary>
        public static Material Glow(string name, Color hdrColor)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Material m = LoadOrCreate(name, unlit);
            m.SetColor("_BaseColor", hdrColor);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Stylised water (BloomBeyond/Water): deep colour below, a brighter horizon tint at grazing angles, and drifting
        /// glint lines. Unlit and opaque: cheap on integrated GPUs. Falls back to Glow if the shader is missing.
        /// </summary>
        public static Material Water(string name, Color deep, Color horizon, Color glint, float glintAmount = 0.55f, float rippleScale = 2.2f, float speed = 0.25f)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Shader sh = Shader.Find("BloomBeyond/Water");
            if (sh == null) return Glow(name, deep);
            Material m = LoadOrCreate(name, sh);
            m.SetColor("_DeepColor", deep);
            m.SetColor("_HorizonColor", horizon);
            m.SetColor("_GlintColor", glint);
            m.SetFloat("_GlintAmount", glintAmount);
            m.SetFloat("_RippleScale", rippleScale);
            m.SetFloat("_Speed", speed);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A swirling doorway (BloomBeyond/Portal) in the colour of an existing glow material.</summary>
        public static Material Portal(Material glow)
        {
            string name = "Portal_" + (glow != null ? glow.name : "Default");
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Shader sh = Shader.Find("BloomBeyond/Portal");
            if (sh == null) return glow;
            Color c = glow != null && glow.HasProperty("_BaseColor") ? glow.GetColor("_BaseColor") : new Color(1.2f, 0.9f, 0.6f);
            Material m = LoadOrCreate(name, sh);
            m.SetColor("_BaseColor", c);
            m.SetColor("_CoreColor", new Color(c.r * 0.06f + 0.02f, c.g * 0.06f + 0.02f, c.b * 0.06f + 0.03f));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>See-through lit material (wings, water).</summary>
        public static Material Clear(string name, Color color, float smoothness = 0.8f, Color? emission = null)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Material m = Mat(name, color, smoothness, emission);
            m.SetFloat("_Surface", 1f);   // Transparent
            m.SetFloat("_Blend", 0f);     // Alpha
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Additive soft dots for particles (fireflies, pops).</summary>
        public static Material ParticleGlow(string name, Color hdrColor)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            Material m = LoadOrCreate(name, particles != null ? particles : unlit);
            m.SetTexture("_BaseMap", SoftDot());
            m.SetColor("_BaseColor", hdrColor);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);   // Additive
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_BLENDMODE_ADD");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static readonly System.Text.RegularExpressions.Regex NaturalSurface = new System.Text.RegularExpressions.Regex(
            @"Grass|Moss|Sand|Dirt|Path|Soil|Mud|Hill|Rock|Stone|Cliff|Basalt|Ash|Boulder|Ground|Floor|Turf|Meadow|Snow|Ice|Frost|Coral|Reef|Bark|Log|Wood|Plank|Stump|Root|Island|Isle|Shore|Bank|Plateau|Marble|Brick|Cobble",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>A soft, tiling grey variation map (patches + speckle), 0.80..1.0. Multiplied into natural surfaces.</summary>
        private static Texture2D GroundNoise()
        {
            string path = $"{Root}/Art/Textures/GroundNoise.png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var rng = new System.Random(4242);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                int[] periods = { 4, 8, 16, 32 };
                float[] weights = { 0.45f, 0.28f, 0.17f, 0.10f };
                var lattices = new float[periods.Length][,];
                for (int o = 0; o < periods.Length; o++)
                {
                    int p = periods[o];
                    lattices[o] = new float[p, p];
                    for (int y = 0; y < p; y++) for (int x = 0; x < p; x++) lattices[o][x, y] = (float)rng.NextDouble();
                }
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = 0f;
                    for (int o = 0; o < periods.Length; o++)
                    {
                        int p = periods[o];
                        float fx = x * p / (float)size, fy = y * p / (float)size;
                        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                        float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        float[,] L = lattices[o];
                        float a = L[x0 % p, y0 % p], b = L[(x0 + 1) % p, y0 % p], c = L[x0 % p, (y0 + 1) % p], d = L[(x0 + 1) % p, (y0 + 1) % p];
                        n += Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) * weights[o];
                    }
                    n = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, n));
                    float speck = rng.NextDouble() < 0.06 ? (float)rng.NextDouble() * 0.06f : 0f;
                    float v = Mathf.Clamp01(0.80f + 0.20f * n - speck);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.sRGBTexture = true;
                    importer.mipmapEnabled = true;
                    importer.maxTextureSize = 256;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D SoftDot()
        {
            string path = $"{Root}/Art/Textures/SoftDot.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f - 0.5f, size / 2f - 0.5f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // =====================================================================
        // Objects
        // =====================================================================

        /// <summary>A primitive shape (visual only: its 3D collider is removed).</summary>
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Rot(GameObject go, float x, float y, float z)
        {
            go.transform.localRotation = Quaternion.Euler(x, y, z);
            return go;
        }

        public static GameObject NoShadow(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPos, float yRotation = 0f)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRotation, 0f);
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        public static BoxCollider2D Box2D(GameObject go, Vector2 offset, Vector2 size, bool trigger = false)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = offset;
            box.size = size;
            box.isTrigger = trigger;
            return box;
        }

        public static Light CreateLight(string name, Transform parent, Vector3 localPos, LightType type, Color color, float intensity, float range = 10f, bool shadows = false)
        {
            var go = Empty(name, parent, localPos);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        // =====================================================================
        // Post-processing (Godot: WorldEnvironment glow / tonemap / adjustments)
        // =====================================================================

        public struct Look
        {
            public float Bloom, BloomThreshold, Saturation, Contrast, PostExposure, Vignette;
        }

        public static Volume GlobalVolume(string name, Look look)
        {
            string path = $"{Root}/Settings/Volumes/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(look.BloomThreshold);
            bloom.intensity.Override(look.Bloom);
            bloom.scatter.Override(0.65f);

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.Neutral);   // Keeps colors bright and clean (ACES darkens them).

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(look.Saturation);
            color.contrast.Override(look.Contrast);
            color.postExposure.Override(look.PostExposure);

            // A painterly grade: cool, slightly blue shadows and warm sunlit highlights (soft-light blend, subtle).
            // Colour grading is baked into URP's LUT, so this costs nothing per pixel on integrated GPUs.
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.44f, 0.5f, 0.6f));
            split.highlights.Override(new Color(0.6f, 0.55f, 0.46f));
            split.balance.Override(-10f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(look.Vignette);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);   // Saved INSIDE the profile, or they vanish on reload.
            }
            EditorUtility.SetDirty(profile);

            var go = new GameObject("Global Volume (post FX)");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }

        // =====================================================================
        // Particles
        // =====================================================================

        public static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Material mat, Vector3 boxSize,
                                               float rate, float lifetime, float size, float speed, bool loop, int burst = 0)
        {
            var go = Empty(name, parent, localPos);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = loop;
            main.duration = loop ? 5f : 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = rate;
            if (burst > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });

            var shape = ps.shape;
            shape.shapeType = boxSize == Vector3.zero ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Box;
            if (boxSize == Vector3.zero) shape.radius = 0.1f; else shape.scale = boxSize;

            var sizeOverLife = ps.sizeOverLifetime;   // Twinkle: grow in, shrink out.
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // =====================================================================
        // Inspector helpers (set [SerializeField] private fields from code)
        // =====================================================================

        public static T Add<T>(GameObject go, Action<SerializedObject> setup = null) where T : Component
        {
            T c = go.AddComponent<T>();
            if (setup != null) SetProps(c, setup);
            return c;
        }

        public static void SetProps(Object target, Action<SerializedObject> apply)
        {
            var so = new SerializedObject(target);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Ref(SerializedObject so, string prop, Object value) => Prop(so, prop).objectReferenceValue = value;

        public static void Refs(SerializedObject so, string prop, IList<Object> values)
        {
            SerializedProperty list = Prop(so, prop);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        /// <summary>Like FindProperty, but fails loudly with the field name if it doesn't exist.</summary>
        public static SerializedProperty Prop(SerializedObject so, string prop) =>
            so.FindProperty(prop) ?? throw new ArgumentException($"{so.targetObject.GetType().Name} has no serialized field '{prop}'");

        private static void SetIfExists(SerializedObject so, string prop, object value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p == null) return;
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case Object o: p.objectReferenceValue = o; break;
            }
        }

        public static GameObject SavePrefab(GameObject go, string name)
        {
            string path = $"{Root}/Prefabs/Combat/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);   // Prefab = Godot's saved .tscn scene.
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
