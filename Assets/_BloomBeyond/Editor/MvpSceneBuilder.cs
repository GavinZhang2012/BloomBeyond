using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Interaction;
using BloomBeyond.Player;
using BloomBeyond.Trading;
using BloomBeyond.UI;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// EDITOR-ONLY tool that builds the whole MVP greenhouse for you in HDRP:
    /// HDRP asset, PBR materials, plant models, PlantData assets, room, pots, terminals,
    /// player, physical lighting, sky, exposure and post FX, then saves Scenes/Greenhouse_MVP.unity.
    ///
    /// It runs automatically the first time the project opens (if the scene doesn't exist),
    /// and any time from the top menu:  Bloom Beyond > Build MVP Greenhouse Scene.
    ///
    /// Scripts inside an "Editor" assembly never ship in your game. They are like Godot
    /// @tool scripts / EditorPlugins.
    ///
    /// HDRP NOTES (vs Godot / URP):
    ///  - Lights use REAL units: directional light in lux, point/spot lights in lumens.
    ///  - Exposure works like a camera: the "Exposure" volume override adapts to the
    ///    scene brightness, the way your eyes adjust indoors (Godot: CameraAttributes auto-exposure).
    ///  - Sky, fog, exposure and post FX all live in a Volume (Godot: WorldEnvironment).
    /// </summary>
    [InitializeOnLoad]
    public static class MvpSceneBuilder
    {
        private const string Root = "Assets/_BloomBeyond";
        private const string ScenePath = Root + "/Scenes/Greenhouse_MVP.unity";
        private const string AutoBuildKey = "BloomBeyond.AutoBuildTried";

        private static Shader litShader;
        private static Mats mats;

        // [InitializeOnLoad] runs this static constructor every time scripts (re)load.
        static MvpSceneBuilder() => EditorApplication.delayCall += TryAutoBuild;

        private static void TryAutoBuild()
        {
            if (File.Exists(ScenePath) || SessionState.GetBool(AutoBuildKey, false)) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += TryAutoBuild;   // Try again once Unity is idle.
                return;
            }

            SessionState.SetBool(AutoBuildKey, true);
            Debug.Log("[Bloom Beyond] First launch: building the MVP greenhouse scene (HDRP)...");
            Build();
        }

        [MenuItem("Bloom Beyond/Build MVP Greenhouse Scene", priority = 0)]
        private static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild greenhouse?",
                    "This regenerates Greenhouse_MVP.unity, the plant models and materials.\n\n" +
                    "Your PlantData assets (Data/Plants) are kept as they are.", "Rebuild", "Cancel"))
                return;
            Build();
        }

        [MenuItem("Bloom Beyond/Open MVP Scene", priority = 1)]
        private static void OpenScene()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        private static bool IsHdrp => GraphicsSettings.defaultRenderPipeline is HDRenderPipelineAsset;

        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                ShowProgress("Creating folders", 0.05f);
                EnsureFolders();

                ShowProgress("Setting up HDRP", 0.15f);
                PlayerSettings.colorSpace = ColorSpace.Linear;   // HDRP requires Linear color space.
                SetupRenderPipeline();

                litShader = (IsHdrp ? Shader.Find("HDRP/Lit") : null) ?? Shader.Find("Standard");

                ShowProgress("Creating materials", 0.3f);
                mats = new Mats();

                ShowProgress("Creating plant models", 0.45f);
                GameObject mossModel = BuildGlowMossPrefab();
                GameObject chiliModel = BuildEmberChiliPrefab();
                GameObject petalModel = BuildDriftPetalPrefab();

                ShowProgress("Creating PlantData assets", 0.55f);
                PlantData glowMoss = CreatePlant("GlowMoss", "Glow-Moss",
                    "A soft, bioluminescent moss from the marshes of Glimmermarsh. Easy to grow and a reliable source of starter credits.",
                    Element.Glow, Shape.Moss, LightLevel.Dim, WaterLevel.Normal, 25f, 8, 3, 4, 0.35f, mossModel);
                PlantData driftPetal = CreatePlant("DriftPetal", "Drift-Petal",
                    "A weightless bloom from Whisper-Ring that hovers above its stem. Keep it well soaked.",
                    Element.Mist, Shape.Flower, LightLevel.Normal, WaterLevel.Soaked, 40f, 18, 6, 7, 0.25f, petalModel);
                PlantData emberChili = CreatePlant("EmberChili", "Ember-Chili",
                    "A fiery fruit from the canyons of Cinder-4. Loves blazing light and dry soil, and sells for a high price.",
                    Element.Ember, Shape.Fruit, LightLevel.Bright, WaterLevel.Dry, 60f, 30, 10, 10, 0.2f, chiliModel);

                ShowProgress("Building the greenhouse", 0.7f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildLighting();
                BuildRoom();
                BuildStarfield();

                Transform pots = new GameObject("Pots").transform;
                BuildPot("PlanterPot_Dim", new Vector3(-3f, 0f, 3.6f), LightLevel.Dim, glowMoss, pots);
                BuildPot("PlanterPot_Normal", new Vector3(0f, 0f, 3.6f), LightLevel.Normal, driftPetal, pots);
                BuildPot("PlanterPot_Bright", new Vector3(3f, 0f, 3.6f), LightLevel.Bright, emberChili, pots);

                BuildTerminals();
                BuildPlayer(new[] { glowMoss, driftPetal, emberChili });
                BuildVolume();

                ShowProgress("Saving", 0.95f);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                if (IsHdrp) Debug.Log("[Bloom Beyond] Greenhouse_MVP scene is ready (HDRP). Press Play!");
                else Debug.LogWarning("[Bloom Beyond] Scene built, but HDRP is NOT active. Open Window > Rendering > " +
                                      "HDRP Wizard, click 'Fix All', then run Bloom Beyond > Build MVP Greenhouse Scene again.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Bloom Beyond] Scene build failed: {e}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void ShowProgress(string step, float t) => EditorUtility.DisplayProgressBar("Bloom Beyond", step + "...", t);

        // =====================================================================
        // Project setup
        // =====================================================================

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Art/Materials", "Art/Models", "Art/Textures", "Art/VFX",
                "Audio/Music", "Audio/SFX",
                "Data/Plants",
                "Prefabs/Farming", "Prefabs/Plants", "Prefabs/Player",
                "Scenes", "Settings", "Shaders",
            };
            foreach (string f in folders) EnsureFolder($"{Root}/{f}");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Creates and activates an HDRP asset if the project isn't using HDRP yet.</summary>
        private static void SetupRenderPipeline()
        {
            if (IsHdrp) return;   // Already set up (e.g. via the HDRP Wizard).

            try
            {
                string assetPath = $"{Root}/Settings/BloomBeyond_HDRP.asset";
                var hdrp = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(assetPath);
                if (hdrp == null)
                {
                    hdrp = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                    AssetDatabase.CreateAsset(hdrp, assetPath);
                }

                GraphicsSettings.defaultRenderPipeline = hdrp;
                QualitySettings.renderPipeline = hdrp;
                AssetDatabase.SaveAssets();
                Debug.Log("[Bloom Beyond] HDRP render pipeline asset created and activated.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Bloom Beyond] Could not auto-configure HDRP. Use Window > Rendering > HDRP Wizard > Fix All.\n" + e);
            }
        }

        // =====================================================================
        // Materials
        // =====================================================================

        private class Mats
        {
            public readonly Material Terracotta, Soil, BrushedMetal, DarkMetal, FloorPanel, Wood, Rug, Glass,
                Star, Planet, LampPanel, WarmGlow, ScreenTeal, ScreenAmber, ScreenLavender,
                MossBase, MossGlow, Stem, Leaf, Chili, Petal, PetalCore, Sparkle;

            public Mats()
            {
                // Emission values here are "how bright on screen" (exposure-independent), see Lit() below.
                Terracotta     = Lit("Terracotta",   new Color(0.70f, 0.36f, 0.22f), 0f, 0.22f);
                Soil           = Lit("Soil",         new Color(0.16f, 0.10f, 0.07f), 0f, 0.08f);
                BrushedMetal   = Lit("BrushedMetal", new Color(0.62f, 0.64f, 0.68f), 0.9f, 0.6f);
                DarkMetal      = Lit("DarkMetal",    new Color(0.17f, 0.18f, 0.21f), 0.85f, 0.5f);
                FloorPanel     = Lit("FloorPanel",   new Color(0.26f, 0.25f, 0.29f), 0.6f, 0.42f);
                Wood           = Lit("Wood",         new Color(0.42f, 0.27f, 0.16f), 0f, 0.35f);
                Rug            = Lit("Rug",          new Color(0.33f, 0.20f, 0.45f), 0f, 0.05f);
                Glass          = Transparent(Lit("Glass", new Color(0.65f, 0.78f, 1f, 0.1f), 0f, 0.97f));
                Star           = Lit("Star",         Color.black, 0f, 0f, new Color(4f, 4f, 4.8f));
                Planet         = Lit("PlanetGlimmermarsh", new Color(0.16f, 0.38f, 0.30f), 0f, 0.3f, new Color(0.05f, 0.3f, 0.2f));
                LampPanel      = Lit("LampPanel",    Color.white, 0f, 0.5f, Color.white);
                WarmGlow       = Lit("WarmLanternGlow", new Color(1f, 0.85f, 0.6f), 0f, 0.5f, new Color(5f, 3.2f, 1.6f));
                ScreenTeal     = Lit("ScreenTeal",   Color.black, 0f, 0.9f, new Color(0.25f, 1.8f, 1.6f));
                ScreenAmber    = Lit("ScreenAmber",  Color.black, 0f, 0.9f, new Color(2.2f, 1.3f, 0.35f));
                ScreenLavender = Lit("ScreenLavender", Color.black, 0f, 0.9f, new Color(1.2f, 0.9f, 2.2f));
                MossBase       = Lit("Plant_MossBase", new Color(0.10f, 0.32f, 0.24f), 0f, 0.15f, new Color(0.02f, 0.2f, 0.14f));
                MossGlow       = Lit("Plant_MossGlow", new Color(0.3f, 1f, 0.75f), 0f, 0.4f, new Color(0.5f, 3.2f, 2f));
                Stem           = Lit("Plant_Stem",   new Color(0.22f, 0.45f, 0.18f), 0f, 0.25f);
                Leaf           = Lit("Plant_Leaf",   new Color(0.18f, 0.52f, 0.20f), 0f, 0.35f);
                Chili          = Lit("Plant_EmberChili", new Color(0.85f, 0.15f, 0.04f), 0f, 0.7f, new Color(2f, 0.4f, 0.06f));
                Petal          = Lit("Plant_DriftPetal", new Color(0.88f, 0.80f, 1f), 0f, 0.45f, new Color(0.5f, 0.4f, 0.9f));
                PetalCore      = Lit("Plant_PetalCore", new Color(1f, 0.85f, 0.4f), 0f, 0.5f, new Color(2.8f, 2.1f, 0.7f));
                Sparkle        = SparkleMaterial();
            }
        }

        private static Material LoadOrCreateMaterial(string name, Shader shader)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = shader;
            return m;
        }

        /// <summary>
        /// A PBR material. In HDRP, emission is set with Exposure Weight = 0, which means
        /// "ignore camera exposure", so a value of 3 always looks bright and triggers bloom,
        /// no matter how dark or bright the room is.
        /// </summary>
        private static Material Lit(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            Material m = LoadOrCreateMaterial(name, litShader);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);

            Color e = emission ?? Color.black;
            if (IsHdrp)
            {
                m.SetFloat("_UseEmissiveIntensity", 0f);
                m.SetColor("_EmissiveColorLDR", e);
                m.SetColor("_EmissiveColor", e);
                m.SetFloat("_EmissiveExposureWeight", 0f);
            }
            else
            {
                m.SetColor("_EmissionColor", e);
                if (emission.HasValue) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
            }

            Validate(m);
            return m;
        }

        private static Material Transparent(Material m)
        {
            if (IsHdrp)
            {
                m.SetFloat("_SurfaceType", 1f);   // 1 = Transparent
                m.SetFloat("_BlendMode", 0f);     // 0 = Alpha
                m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);   // Glass keeps its shiny highlights.
            }
            else
            {
                m.SetFloat("_Mode", 2f);          // Standard shader "Fade"
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            Validate(m);
            return m;
        }

        /// <summary>Additive glowing dots for the "ideal growth" sparkles.</summary>
        private static Material SparkleMaterial()
        {
            Material m = LoadOrCreateMaterial("Sparkle", litShader);
            Texture2D dot = SoftDotTexture();
            Color gold = new Color(1f, 0.85f, 0.45f);

            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 1f));
            m.SetTexture("_BaseColorMap", dot);   // Alpha = round shape.
            m.SetTexture("_MainTex", dot);
            if (IsHdrp)
            {
                m.SetTexture("_EmissiveColorMap", dot);   // Glow = round shape too.
                m.SetFloat("_UseEmissiveIntensity", 0f);
                m.SetColor("_EmissiveColorLDR", gold * 4f);
                m.SetColor("_EmissiveColor", gold * 4f);
                m.SetFloat("_EmissiveExposureWeight", 0f);
                m.SetFloat("_SurfaceType", 1f);
                m.SetFloat("_BlendMode", 1f);   // 1 = Additive
            }
            else
            {
                m.SetColor("_EmissionColor", gold * 2f);
                m.EnableKeyword("_EMISSION");
            }
            Validate(m);
            return IsHdrp ? m : Transparent(m);   // HDRP is already set to transparent additive above.
        }

        /// <summary>
        /// After changing HDRP material properties from code, HDRP must re-sync its shader
        /// keywords and passes. This is the scripting equivalent of the Material Inspector doing it.
        /// </summary>
        private static void Validate(Material m)
        {
            if (IsHdrp)
            {
                try { UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m); }
                catch (Exception e) { Debug.LogWarning($"[Bloom Beyond] Could not validate material {m.name}: {e.Message}"); }
            }
            EditorUtility.SetDirty(m);
        }

        /// <summary>Generates a soft round dot texture (white glow, fading edges) for sparkles.</summary>
        private static Texture2D SoftDotTexture()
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
                    tex.SetPixel(x, y, new Color(a, a, a, a));   // Color fades too, so additive glow is round.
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
        // Plant models (procedural placeholder art, swap for real models later)
        // =====================================================================

        private static GameObject BuildGlowMossPrefab()
        {
            var root = new GameObject("GlowMoss_Model");
            var rng = new System.Random(7);

            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f * Mathf.Deg2Rad;
                float radius = 0.05f + (float)rng.NextDouble() * 0.17f;
                float s = 0.14f + (float)rng.NextDouble() * 0.1f;
                Prim(PrimitiveType.Sphere, "Clump", root.transform,
                     new Vector3(Mathf.Cos(angle) * radius, 0.04f, Mathf.Sin(angle) * radius),
                     new Vector3(s, s * 0.55f, s), i % 3 == 0 ? mats.MossGlow : mats.MossBase, false);
            }
            for (int i = 0; i < 6; i++)   // Little glowing spore stalks.
            {
                float angle = (i * 60f + 20f) * Mathf.Deg2Rad;
                float h = 0.08f + (float)rng.NextDouble() * 0.08f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 0.13f, 0f, Mathf.Sin(angle) * 0.13f);
                Prim(PrimitiveType.Cylinder, "Stalk", root.transform, p + Vector3.up * h * 0.5f, new Vector3(0.012f, h * 0.5f, 0.012f), mats.Stem, false);
                Prim(PrimitiveType.Sphere, "Spore", root.transform, p + Vector3.up * h, Vector3.one * 0.035f, mats.MossGlow, false);
            }
            return SavePrefab(root, "GlowMoss_Model");
        }

        private static GameObject BuildEmberChiliPrefab()
        {
            var root = new GameObject("EmberChili_Model");
            Prim(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.035f, 0.22f, 0.035f), mats.Stem, false);

            for (int i = 0; i < 4; i++)   // Leaves
            {
                float a = i * 90f + 45f;
                var leaf = Prim(PrimitiveType.Sphere, "Leaf", root.transform, Vector3.zero, new Vector3(0.22f, 0.025f, 0.09f), mats.Leaf, false);
                leaf.transform.localRotation = Quaternion.Euler(0f, a, -18f);
                leaf.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.1f, 0.3f + i * 0.03f, 0f);
            }
            for (int i = 0; i < 5; i++)   // Hanging chilis
            {
                float a = i * 72f;
                Vector3 pos = Quaternion.Euler(0f, a, 0f) * new Vector3(0.12f, 0.36f + (i % 2) * 0.07f, 0f);
                var chili = Prim(PrimitiveType.Capsule, "Chili", root.transform, pos, new Vector3(0.055f, 0.075f, 0.055f), mats.Chili, false);
                chili.transform.localRotation = Quaternion.Euler(0f, a, 25f);
            }
            return SavePrefab(root, "EmberChili_Model");
        }

        private static GameObject BuildDriftPetalPrefab()
        {
            var root = new GameObject("DriftPetal_Model");
            Prim(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.018f, 0.2f, 0.018f), mats.Stem, false);

            // The bloom floats above the stem tip and bobs. "Floats while growing"!
            var bloom = new GameObject("FloatingBloom");
            bloom.transform.SetParent(root.transform, false);
            bloom.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            bloom.AddComponent<FloatBob>();

            Prim(PrimitiveType.Sphere, "Core", bloom.transform, Vector3.zero, Vector3.one * 0.07f, mats.PetalCore, false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * (360f / 7f);
                var petal = Prim(PrimitiveType.Sphere, "Petal", bloom.transform, Vector3.zero, new Vector3(0.2f, 0.02f, 0.08f), mats.Petal, false);
                petal.transform.localRotation = Quaternion.Euler(0f, a, 22f);
                petal.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.09f, 0.03f, 0f);
            }
            return SavePrefab(root, "DriftPetal_Model");
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            string path = $"{Root}/Prefabs/Plants/{name}.prefab";
            // A prefab = Godot's saved PackedScene (.tscn) you can instance anywhere.
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // =====================================================================
        // PlantData assets
        // =====================================================================

        private static PlantData CreatePlant(string file, string displayName, string description,
            Element element, Shape shape, LightLevel light, WaterLevel water,
            float growthTime, int baseValue, int seedPrice, int xp, float bonusChance, GameObject model)
        {
            string path = $"{Root}/Data/Plants/{file}.asset";
            var data = AssetDatabase.LoadAssetAtPath<PlantData>(path);
            bool isNew = data == null;

            if (isNew)
            {
                data = ScriptableObject.CreateInstance<PlantData>();
                AssetDatabase.CreateAsset(data, path);
            }

            // PlantData's fields are private, so editor code edits them the same way the
            // Inspector does: through a SerializedObject.
            var so = new SerializedObject(data);
            if (isNew)
            {
                so.FindProperty("plantName").stringValue = displayName;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("element").intValue = (int)element;
                so.FindProperty("shape").intValue = (int)shape;
                so.FindProperty("idealLight").intValue = (int)light;
                so.FindProperty("idealWater").intValue = (int)water;
                so.FindProperty("growthTime").floatValue = growthTime;
                so.FindProperty("baseValue").intValue = baseValue;
                so.FindProperty("seedPrice").intValue = seedPrice;
                so.FindProperty("harvestXP").intValue = xp;
                so.FindProperty("bonusSeedChance").floatValue = bonusChance;
            }
            SerializedProperty modelProp = so.FindProperty("plantModelPrefab");
            if (modelProp.objectReferenceValue == null) modelProp.objectReferenceValue = model;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        // =====================================================================
        // Scene: lighting, room, stars
        // =====================================================================

        /// <summary>
        /// Creates a light. In HDRP every light also needs an HDAdditionalLightData component
        /// (HDRP's extra settings). Intensity: HDRP = lux (directional) / lumens (point, spot);
        /// the fallback value is used only if HDRP isn't active.
        /// </summary>
        private static Light CreateLight(string name, Transform parent, Vector3 localPos, LightType type,
                                         Color color, float hdrpIntensity, float fallbackIntensity, float range)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var light = go.AddComponent<Light>();
            light.type = type;
            if (IsHdrp && !go.TryGetComponent<HDAdditionalLightData>(out _))
                go.AddComponent<HDAdditionalLightData>();

            // Set values AFTER adding HDRP data, so HDRP's defaults don't overwrite them.
            light.color = color;
            light.intensity = IsHdrp ? hdrpIntensity : fallbackIntensity;
            light.range = range;
            return light;
        }

        private static void BuildLighting()
        {
            if (!IsHdrp)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.20f, 0.17f, 0.36f);
                RenderSettings.ambientEquatorColor = new Color(0.15f, 0.12f, 0.22f);
                RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.09f);
            }

            // Soft violet "starlight" through the glass roof (~4 lux = bright moonlight).
            Light star = CreateLight("Starlight (Directional)", null, Vector3.zero, LightType.Directional,
                                     new Color(0.62f, 0.55f, 1f), 4f, 0.45f, 0f);
            star.shadows = LightShadows.Soft;
            star.transform.rotation = Quaternion.Euler(62f, -35f, 0f);

            // Warm hanging lanterns: the cozy interior contrast.
            BuildLantern(new Vector3(-3.5f, 3.2f, -0.5f));
            BuildLantern(new Vector3(3.5f, 3.2f, -0.5f));
            BuildLantern(new Vector3(0f, 3.2f, -3.5f));
        }

        private static void BuildLantern(Vector3 pos)
        {
            var lantern = new GameObject("Lantern");
            lantern.transform.position = pos;
            Prim(PrimitiveType.Cylinder, "Cord", lantern.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.01f, 0.45f, 0.01f), mats.DarkMetal, false);
            NoShadow(Prim(PrimitiveType.Sphere, "Glow", lantern.transform, Vector3.zero, Vector3.one * 0.22f, mats.WarmGlow, false));

            // ~2500 lumens: a warm, bright household lamp.
            Light light = CreateLight("Light", lantern.transform, Vector3.down * 0.2f, LightType.Point,
                                      new Color(1f, 0.78f, 0.52f), 2500f, 2.2f, 9f);
            light.shadows = LightShadows.Soft;
        }

        private static void BuildRoom()
        {
            Transform room = new GameObject("Greenhouse Room").transform;
            const float w = 14f, d = 12f, h = 4f;

            Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(w, 0.2f, d), mats.FloorPanel);
            Prim(PrimitiveType.Cube, "Rug", room, new Vector3(0f, 0.005f, -0.8f), new Vector3(4.5f, 0.01f, 3f), mats.Rug, false);

            // Side and front walls (metal ship hull).
            Prim(PrimitiveType.Cube, "Wall_Left", room, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), mats.DarkMetal);
            Prim(PrimitiveType.Cube, "Wall_Right", room, new Vector3(w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), mats.DarkMetal);
            Prim(PrimitiveType.Cube, "Wall_Front", room, new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, 0.3f), mats.DarkMetal);

            // Back wall: low metal base + a big glass window out to space.
            Prim(PrimitiveType.Cube, "Wall_Back_Base", room, new Vector3(0f, 0.6f, d / 2f), new Vector3(w, 1.2f, 0.3f), mats.DarkMetal);
            NoShadow(Prim(PrimitiveType.Cube, "Window_Back", room, new Vector3(0f, 2.6f, d / 2f), new Vector3(w, 2.8f, 0.06f), mats.Glass));
            for (int i = -3; i <= 3; i++)
                Prim(PrimitiveType.Cube, "Window_Frame", room, new Vector3(i * 2.2f, 2.6f, d / 2f - 0.05f), new Vector3(0.1f, 2.8f, 0.12f), mats.BrushedMetal);

            // Glass biodome roof with metal ribs.
            NoShadow(Prim(PrimitiveType.Cube, "Roof_Glass", room, new Vector3(0f, h + 0.05f, 0f), new Vector3(w, 0.06f, d), mats.Glass));
            for (int i = -3; i <= 3; i++)
                Prim(PrimitiveType.Cube, "Roof_Rib", room, new Vector3(i * 2.2f, h - 0.05f, 0f), new Vector3(0.12f, 0.12f, d), mats.BrushedMetal, false);

            // Trim along the floor.
            Prim(PrimitiveType.Cube, "Trim_Left", room, new Vector3(-w / 2f + 0.2f, 0.06f, 0f), new Vector3(0.12f, 0.12f, d), mats.BrushedMetal, false);
            Prim(PrimitiveType.Cube, "Trim_Right", room, new Vector3(w / 2f - 0.2f, 0.06f, 0f), new Vector3(0.12f, 0.12f, d), mats.BrushedMetal, false);
        }

        private static void BuildStarfield()
        {
            Transform stars = new GameObject("Starfield").transform;
            var rng = new System.Random(42);

            for (int i = 0; i < 260; i++)
            {
                // Random direction, biased upward so most stars show through the roof and window.
                Vector3 dir = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 1.2f - 0.15f, (float)rng.NextDouble() * 2f - 1f).normalized;
                float dist = 70f + (float)rng.NextDouble() * 40f;
                float size = 0.15f + (float)rng.NextDouble() * 0.4f;
                NoShadow(Prim(PrimitiveType.Sphere, "Star", stars, dir * dist, Vector3.one * size, mats.Star, false));
            }

            // Glimmermarsh hanging outside the window, a hint of the first destination.
            NoShadow(Prim(PrimitiveType.Sphere, "Planet_Glimmermarsh", stars, new Vector3(38f, 14f, 70f), Vector3.one * 26f, mats.Planet, false));
        }

        // =====================================================================
        // Scene: pots, terminals, player
        // =====================================================================

        private static void BuildPot(string name, Vector3 position, LightLevel light, PlantData debugSeed, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            // One simple box collider on the root, used for both walking into it and E-key raycasts.
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(1f, 1.2f, 1f);

            Prim(PrimitiveType.Cube, "Platform", root.transform, new Vector3(0f, 0.075f, 0f), new Vector3(1.2f, 0.15f, 1.2f), mats.DarkMetal, false);
            Prim(PrimitiveType.Cylinder, "Pot", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.3f, 0.75f), mats.Terracotta, false);
            Prim(PrimitiveType.Cylinder, "Rim", root.transform, new Vector3(0f, 0.76f, 0f), new Vector3(0.82f, 0.035f, 0.82f), mats.Terracotta, false);
            Prim(PrimitiveType.Cylinder, "Soil", root.transform, new Vector3(0f, 0.765f, 0f), new Vector3(0.68f, 0.02f, 0.68f), mats.Soil, false);

            var anchor = new GameObject("PlantAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0.78f, 0f);

            // Grow lamp on a pole behind the pot.
            Prim(PrimitiveType.Cylinder, "LampPole", root.transform, new Vector3(0f, 1.15f, 0.62f), new Vector3(0.04f, 1.15f, 0.04f), mats.BrushedMetal, false);
            Prim(PrimitiveType.Cube, "LampArm", root.transform, new Vector3(0f, 2.28f, 0.33f), new Vector3(0.06f, 0.06f, 0.6f), mats.BrushedMetal, false);
            Prim(PrimitiveType.Cube, "LampHood", root.transform, new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.08f, 0.55f), mats.DarkMetal, false);
            var panel = NoShadow(Prim(PrimitiveType.Cube, "LampPanel", root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.45f, 0.02f, 0.45f), mats.LampPanel, false));

            // Spot light pointing straight down. PlanterPot sets its color & brightness from the light level.
            Light lamp = CreateLight("GrowLight", root.transform, new Vector3(0f, 2.15f, 0f), LightType.Spot, Color.white, 1800f, 3.5f, 4f);
            lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lamp.spotAngle = 75f;
            lamp.shadows = LightShadows.Soft;

            AddWorldLabel(root.transform, new Vector3(0f, 2.5f, 0f), light.ToString().ToUpperInvariant() + " LAMP", new Color(1f, 0.95f, 0.85f));

            // Sparkles for ideal growth / ready to harvest.
            var sparkles = BuildSparkles(root.transform, anchor.localPosition + Vector3.up * 0.25f);

            var pot = root.AddComponent<PlanterPot>();
            SetProps(pot, so =>
            {
                so.FindProperty("lightLevel").intValue = (int)light;
                so.FindProperty("plantAnchor").objectReferenceValue = anchor;
                so.FindProperty("sparkleEffect").objectReferenceValue = sparkles;
                so.FindProperty("growLight").objectReferenceValue = lamp;
                so.FindProperty("lampPanel").objectReferenceValue = panel.GetComponent<Renderer>();
                so.FindProperty("debugSeed").objectReferenceValue = debugSeed;
                // Lumens for HDRP; small "classic" values if HDRP isn't active.
                so.FindProperty("dimLampIntensity").floatValue = IsHdrp ? 400f : 1.2f;
                so.FindProperty("normalLampIntensity").floatValue = IsHdrp ? 1800f : 3.5f;
                so.FindProperty("brightLampIntensity").floatValue = IsHdrp ? 6000f : 8f;
            });
        }

        private static ParticleSystem BuildSparkles(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new Color(1f, 0.9f, 0.55f);
            main.maxParticles = 60;
            main.gravityModifier = -0.05f;   // Drift gently upward.

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var sizeOverLife = ps.sizeOverLifetime;   // Twinkle: grow in, shrink out.
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mats.Sparkle;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        private static void BuildTerminals()
        {
            // Seed Shop on the left wall, facing into the room.
            var shop = BuildTerminal("Seed Shop", new Vector3(-6.4f, 0f, 0.5f), -90f, mats.ScreenTeal, "SEED SHOP", new Color(0.4f, 1f, 0.9f));
            shop.AddComponent<SeedShop>();

            // Trade Terminal on the right wall.
            var trade = BuildTerminal("Trade Terminal", new Vector3(6.4f, 0f, 0.5f), 90f, mats.ScreenAmber, "TRADE TERMINAL", new Color(1f, 0.75f, 0.35f));
            trade.AddComponent<TradeTerminal>();

            // Locked Cross-Breeder Table teaser by the front wall.
            var breeder = new GameObject("Cross-Breeder Table (Locked)");
            breeder.transform.position = new Vector3(0f, 0f, -5.2f);
            breeder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var col = breeder.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0f);
            col.size = new Vector3(2.4f, 1.2f, 1.1f);
            Prim(PrimitiveType.Cube, "Tabletop", breeder.transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.4f, 0.08f, 1f), mats.Wood, false);
            Prim(PrimitiveType.Cube, "Base", breeder.transform, new Vector3(0f, 0.43f, 0f), new Vector3(2.2f, 0.86f, 0.9f), mats.DarkMetal, false);
            for (int i = -1; i <= 1; i++)   // The 3 slots: Plant A + Plant B -> Output
            {
                Prim(PrimitiveType.Cylinder, "Slot", breeder.transform, new Vector3(i * 0.75f, 0.96f, 0f), new Vector3(0.4f, 0.03f, 0.4f), mats.BrushedMetal, false);
                NoShadow(Prim(PrimitiveType.Sphere, "Dome", breeder.transform, new Vector3(i * 0.75f, 1.12f, 0f), new Vector3(0.38f, 0.32f, 0.38f), mats.Glass, false));
            }
            Prim(PrimitiveType.Cube, "Screen", breeder.transform, new Vector3(0f, 1.55f, 0.42f), new Vector3(1.2f, 0.5f, 0.04f), mats.ScreenLavender, false);
            AddWorldLabel(breeder.transform, new Vector3(0f, 2f, 0.4f), "CROSS-BREEDER (LOCKED)", new Color(0.85f, 0.78f, 1f));

            var sign = breeder.AddComponent<InfoSign>();
            SetProps(sign, so =>
            {
                so.FindProperty("prompt").stringValue = "Cross-Breeder Table (locked)";
                so.FindProperty("message").stringValue = "The Cross-Breeder unlocks at a higher Gardener Level. Coming soon!";
            });
        }

        private static GameObject BuildTerminal(string name, Vector3 pos, float yRotation, Material screen, string label, Color lightColor)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);   // Its front (local -Z) faces the room.

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.1f, 1.8f, 0.7f);

            Prim(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1f, 1.1f, 0.55f), mats.DarkMetal, false);
            Prim(PrimitiveType.Cube, "Desk", root.transform, new Vector3(0f, 1.12f, -0.12f), new Vector3(1.1f, 0.06f, 0.75f), mats.BrushedMetal, false);
            Prim(PrimitiveType.Cube, "Monitor", root.transform, new Vector3(0f, 1.55f, 0.1f), new Vector3(0.95f, 0.65f, 0.08f), mats.DarkMetal, false);
            NoShadow(Prim(PrimitiveType.Cube, "Screen", root.transform, new Vector3(0f, 1.55f, 0.055f), new Vector3(0.85f, 0.55f, 0.02f), screen, false));
            AddWorldLabel(root.transform, new Vector3(0f, 2.1f, 0f), label, lightColor);

            CreateLight("ScreenLight", root.transform, new Vector3(0f, 1.5f, -0.6f), LightType.Point, lightColor, 350f, 1.2f, 3f);
            return root;
        }

        private static void BuildPlayer(PlantData[] catalog)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -2.4f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();

            if (IsHdrp)
            {
                // HDRP's extra camera settings. TAA gives smooth, film-like edges.
                if (!camGo.TryGetComponent(out HDAdditionalCameraData hdCam))
                    hdCam = camGo.AddComponent<HDAdditionalCameraData>();
                hdCam.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            }

            var fpc = player.AddComponent<FirstPersonController>();
            SetProps(fpc, so => so.FindProperty("cameraPivot").objectReferenceValue = camGo.transform);

            var inventory = player.AddComponent<PlayerInventory>();
            SetProps(inventory, so =>
            {
                SerializedProperty list = so.FindProperty("seedCatalog");
                list.arraySize = catalog.Length;
                for (int i = 0; i < catalog.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = catalog[i];
            });

            player.AddComponent<PlayerProgress>();
            var interactor = player.AddComponent<PlayerInteractor>();
            SetProps(interactor, so => so.FindProperty("viewCamera").objectReferenceValue = cam);
            player.AddComponent<Hud>();
        }

        /// <summary>
        /// The HDRP Volume = Godot's WorldEnvironment: sky, exposure, fog and post-processing.
        /// </summary>
        private static void BuildVolume()
        {
            if (!IsHdrp) return;

            string path = $"{Root}/Settings/BloomBeyond_Greenhouse_Volume.asset";
            AssetDatabase.DeleteAsset(path);   // Fresh profile each rebuild.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            // Sky: deep indigo -> purple gradient (space seen through the biodome glass).
            var env = profile.Add<VisualEnvironment>(true);
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);   // Sky color tints the ambient light.

            var sky = profile.Add<GradientSky>(true);
            sky.top.Override(new Color(0.20f, 0.09f, 0.42f));
            sky.middle.Override(new Color(0.10f, 0.05f, 0.24f));
            sky.bottom.Override(new Color(0.02f, 0.01f, 0.06f));
            sky.gradientDiffusion.Override(1.5f);
            sky.exposure.Override(3f);   // EV boost so the sky reads as a soft purple glow.

            // Auto exposure, like eyes adjusting indoors. Limits stop it going too dark/bright.
            var exposure = profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Automatic);
            exposure.limitMin.Override(1f);
            exposure.limitMax.Override(9f);
            exposure.compensation.Override(0.3f);

            // No fog: we want crisp stars outside.
            var fog = profile.Add<Fog>(true);
            fog.enabled.Override(false);

            // Post FX: soft bloom on glowing plants, filmic tonemapping, gentle vignette.
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.7f);

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(10f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.5f);

            // Each effect must be saved INSIDE the profile asset, or it is lost on reload.
            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("Global Volume (Sky, Exposure, Post FX)").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;   // Beats HDRP's project-wide default volume.
            volume.sharedProfile = profile;
        }

        // =====================================================================
        // Small helpers
        // =====================================================================

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale,
                                       Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject NoShadow(GameObject go)
        {
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void AddWorldLabel(Transform parent, Vector3 localPos, string text, Color color)
        {
            var go = new GameObject("Label: " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var label = go.AddComponent<WorldLabel>();
            SetProps(label, so =>
            {
                so.FindProperty("text").stringValue = text;
                so.FindProperty("color").colorValue = color;
            });
        }

        private static void SetProps(Object target, Action<SerializedObject> apply)
        {
            var so = new SerializedObject(target);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
