using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using BloomBeyond.Save;
using BloomBeyond.UI;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// EDITOR-ONLY tool that builds the whole game for you:
    ///   data assets (16 plants + Star-Seed, 5 planets, 13 upgrades, the GameDatabase),
    ///   materials, plant & alien models, the ship greenhouse, five planet areas,
    ///   lighting, sky/exposure/post FX volumes, the player and all game systems.
    ///
    /// Runs automatically if Scenes/BloomBeyond_Main.unity doesn't exist yet, and any time from
    /// the top menu:  Bloom Beyond > Build Game Scene.
    ///
    /// It's split over several files with "partial class" (one class, many files):
    ///   GameSceneBuilder.cs          menus, project setup, materials, helpers
    ///   GameSceneBuilder.Data.cs     plants, planets, upgrades, database
    ///   GameSceneBuilder.Models.cs   plant and alien models
    ///   GameSceneBuilder.Ship.cs     the greenhouse ship
    ///   GameSceneBuilder.Planets.cs  Glimmermarsh, Cinder-4, Whisper-Ring, Frostveil, Hollow Core
    ///
    /// Scripts in an "Editor" assembly never ship in your game (Godot: @tool scripts / EditorPlugins).
    /// </summary>
    [InitializeOnLoad]
    public static partial class GameSceneBuilder
    {
        private const string Root = "Assets/_BloomBeyond";
        private const string ScenePath = Root + "/Scenes/BloomBeyond_Main.unity";
        private const string AutoBuildKey = "BloomBeyond.AutoBuildMainTried";
        private const int IgnoreRaycastLayer = 2;

        private static Shader litShader;
        private static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        // [InitializeOnLoad] runs this static constructor every time scripts (re)load.
        static GameSceneBuilder() => EditorApplication.delayCall += TryAutoBuild;

        private static void TryAutoBuild()
        {
            if (File.Exists(ScenePath))
            {
                // If Unity is showing an empty, unsaved "Untitled" scene, jump straight into the game scene.
                var active = EditorSceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty && !EditorApplication.isPlayingOrWillChangePlaymode)
                    EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            if (SessionState.GetBool(AutoBuildKey, false)) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += TryAutoBuild;   // Try again once Unity is idle.
                return;
            }

            SessionState.SetBool(AutoBuildKey, true);
            Debug.Log("[Bloom Beyond] Building the full game scene (first time)...");
            Build(resetData: false);
        }

        [MenuItem("Bloom Beyond/Build Game Scene", priority = 0)]
        private static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild the game scene?",
                    "This regenerates BloomBeyond_Main.unity, models and materials.\n\n" +
                    "Your data assets (plants, planets, upgrades) are kept as they are.", "Rebuild", "Cancel"))
                return;
            Build(resetData: false);
        }

        [MenuItem("Bloom Beyond/Reset Game Data and Rebuild", priority = 1)]
        private static void ResetAndBuild()
        {
            if (!EditorUtility.DisplayDialog("Reset ALL game data?",
                    "Deletes and recreates every Plant, Planet and Upgrade asset with the default values " +
                    "from the builder code, then rebuilds the scene. Any Inspector tweaks to them are lost.", "Reset", "Cancel"))
                return;
            Build(resetData: true);
        }

        [MenuItem("Bloom Beyond/Open Game Scene", priority = 20)]
        private static void OpenScene()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Bloom Beyond/Delete Save File", priority = 40)]
        private static void DeleteSave()
        {
            if (File.Exists(SaveSystem.SavePath)) File.Delete(SaveSystem.SavePath);
            Debug.Log($"[Bloom Beyond] Save file deleted ({SaveSystem.SavePath}). Next Play starts a new game.");
        }

        [MenuItem("Bloom Beyond/Show Save Folder", priority = 41)]
        private static void ShowSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        /// <summary>For command-line builds: Unity.exe -batchmode -executeMethod BloomBeyond.EditorTools.GameSceneBuilder.BuildBatch</summary>
        public static void BuildBatch() => Build(resetData: false);

        private static bool IsHdrp => GraphicsSettings.defaultRenderPipeline is HDRenderPipelineAsset;

        public static void Build(bool resetData)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                ShowProgress("Creating folders", 0.02f);
                EnsureFolders();

                ShowProgress("Setting up HDRP", 0.05f);
                PlayerSettings.colorSpace = ColorSpace.Linear;   // HDRP requires Linear color space.
                SetupRenderPipeline();
                litShader = (IsHdrp ? Shader.Find("HDRP/Lit") : null) ?? Shader.Find("Standard");
                matCache.Clear();

                if (resetData)
                {
                    ShowProgress("Resetting data", 0.08f);
                    foreach (string folder in new[] { "Data/Plants", "Data/Planets", "Data/Upgrades" })
                        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { $"{Root}/{folder}" }))
                            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
                }

                ShowProgress("Creating plant models", 0.12f);
                var models = BuildPlantModels();

                ShowProgress("Creating game data", 0.2f);
                BuildData(models);

                ShowProgress("Building the ship", 0.3f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Light sun = BuildSun();
                var ship = BuildShip();

                ShowProgress("Building Glimmermarsh", 0.45f);
                var glimmer = BuildGlimmermarsh(new Vector3(1000f, 0f, 0f));
                ShowProgress("Building Cinder-4", 0.55f);
                var cinder = BuildCinder(new Vector3(2000f, 0f, 0f));
                ShowProgress("Building Whisper-Ring", 0.63f);
                var whisper = BuildWhisperRing(new Vector3(3000f, 0f, 0f));
                ShowProgress("Building Frostveil", 0.71f);
                var frost = BuildFrostveil(new Vector3(4000f, 0f, 0f));
                ShowProgress("Building the Hollow Core", 0.79f);
                var hollow = BuildHollowCore(new Vector3(5000f, 0f, 0f));

                ShowProgress("Adding the player and game systems", 0.88f);
                GameObject player = BuildPlayer(ship.location.SpawnPosition);
                BuildGameSystems(player, sun, ship, new[] { ship.location, glimmer, cinder, whisper, frost, hollow });

                ShowProgress("Saving", 0.95f);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                if (IsHdrp) Debug.Log("[Bloom Beyond] BloomBeyond_Main scene is ready (HDRP). Press Play!");
                else Debug.LogWarning("[Bloom Beyond] Scene built, but HDRP is NOT active. Open Window > Rendering > " +
                                      "HDRP Wizard, click 'Fix All', then run Bloom Beyond > Build Game Scene again.");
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
                "Data/Plants", "Data/Planets", "Data/Upgrades",
                "Prefabs/Plants", "Scenes", "Settings", "Settings/Volumes", "Shaders",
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
        // Materials (cached by name, saved under Art/Materials)
        // =====================================================================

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
        /// on a dark moon or a sunny canyon alike.
        /// </summary>
        private static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.3f, Color? emission = null)
        {
            if (matCache.TryGetValue(name, out Material cached)) return cached;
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
            matCache[name] = m;
            return m;
        }

        /// <summary>Glowing-only material (black base, bright emission): stars, screens, lanterns.</summary>
        private static Material Glow(string name, Color emission) => Mat(name, Color.black, 0f, 0.5f, emission);

        /// <summary>See-through material (glass, ice, mist).</summary>
        private static Material Clear(string name, Color color, float smoothness = 0.95f, Color? emission = null)
        {
            if (matCache.TryGetValue(name, out Material cached)) return cached;
            Material m = Mat(name, color, 0f, smoothness, emission);
            if (IsHdrp)
            {
                m.SetFloat("_SurfaceType", 1f);   // 1 = Transparent
                m.SetFloat("_BlendMode", 0f);     // 0 = Alpha
                m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);   // Keeps shiny highlights.
            }
            else
            {
                m.SetFloat("_Mode", 2f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            Validate(m);
            return m;
        }

        /// <summary>Additive glowing dots for sparkles.</summary>
        private static Material SparkleMaterial()
        {
            if (matCache.TryGetValue("Sparkle", out Material cached)) return cached;
            Material m = LoadOrCreateMaterial("Sparkle", litShader);
            Texture2D dot = SoftDotTexture();
            Color gold = new Color(1f, 0.85f, 0.45f);

            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 1f));
            m.SetTexture("_BaseColorMap", dot);
            m.SetTexture("_MainTex", dot);
            if (IsHdrp)
            {
                m.SetTexture("_EmissiveColorMap", dot);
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
                m.SetFloat("_Mode", 2f);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            Validate(m);
            matCache["Sparkle"] = m;
            return m;
        }

        /// <summary>After changing HDRP material properties from code, HDRP must re-sync its keywords/passes.</summary>
        private static void Validate(Material m)
        {
            if (IsHdrp)
            {
                try { HDMaterial.ValidateMaterial(m); }
                catch (Exception e) { Debug.LogWarning($"[Bloom Beyond] Could not validate material {m.name}: {e.Message}"); }
            }
            EditorUtility.SetDirty(m);
        }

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
                    tex.SetPixel(x, y, new Color(a, a, a, a));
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
        // Lights, volumes, particles
        // =====================================================================

        /// <summary>
        /// Creates a light. In HDRP every light also needs an HDAdditionalLightData component.
        /// Intensity: HDRP = lux (directional) / lumens (point, spot); 'fallback' is for non-HDRP.
        /// </summary>
        private static Light CreateLight(string name, Transform parent, Vector3 localPos, LightType type,
                                         Color color, float hdrpIntensity, float fallbackIntensity, float range, bool shadows = false)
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
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        private static Light BuildSun()
        {
            Light sun = CreateLight("Sun (Directional, re-aimed per location)", null, Vector3.zero, LightType.Directional,
                                    new Color(0.62f, 0.55f, 1f), 4f, 0.45f, 0f, true);
            sun.transform.rotation = Quaternion.Euler(62f, -35f, 0f);
            return sun;
        }

        private struct SkySettings
        {
            public Color Top, Middle, Bottom;
            public float SkyExposure, ExposureMin, ExposureMax, Compensation, Bloom, Saturation, FogDistance;
        }

        /// <summary>
        /// Builds an HDRP Volume profile (Godot: an Environment resource): gradient sky,
        /// auto exposure, optional fog, bloom, ACES tonemapping, color and vignette.
        /// </summary>
        private static VolumeProfile BuildProfile(string name, SkySettings s)
        {
            string path = $"{Root}/Settings/Volumes/{name}.asset";
            AssetDatabase.DeleteAsset(path);   // Fresh profile each rebuild.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            if (!IsHdrp) return profile;

            var env = profile.Add<VisualEnvironment>(true);
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);   // The sky tints the ambient light.

            var sky = profile.Add<GradientSky>(true);
            sky.top.Override(s.Top);
            sky.middle.Override(s.Middle);
            sky.bottom.Override(s.Bottom);
            sky.gradientDiffusion.Override(1.5f);
            sky.exposure.Override(s.SkyExposure);

            var exposure = profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Automatic);
            exposure.limitMin.Override(s.ExposureMin);
            exposure.limitMax.Override(s.ExposureMax);
            exposure.compensation.Override(s.Compensation);

            var fog = profile.Add<Fog>(true);
            fog.enabled.Override(s.FogDistance > 0f);
            if (s.FogDistance > 0f)
            {
                fog.meanFreePath.Override(s.FogDistance);
                fog.enableVolumetricFog.Override(false);   // Cheap fog (iGPU friendly).
            }

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(s.Bloom);
            bloom.scatter.Override(0.7f);

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(s.Saturation);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            // Each effect must be saved INSIDE the profile asset, or it is lost on reload.
            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>A Volume that only applies while the camera is inside its box.</summary>
        private static Volume CreateLocalVolume(string name, Transform parent, Vector3 localCenter, Vector3 size, VolumeProfile profile, float priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.layer = IgnoreRaycastLayer;   // So the E-key raycast passes straight through it.
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            var v = go.AddComponent<Volume>();
            v.isGlobal = false;
            v.blendDistance = 0f;
            v.priority = priority;
            v.sharedProfile = profile;
            return v;
        }

        private static ParticleSystem BuildSparkles(Transform parent, Vector3 localPos, float radius = 0.35f, float rate = 14f, bool playOnAwake = false)
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = playOnAwake;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new Color(1f, 0.9f, 0.55f);
            main.maxParticles = 80;
            main.gravityModifier = -0.05f;   // Drift gently upward.

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var sizeOverLife = ps.sizeOverLifetime;   // Twinkle: grow in, shrink out.
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SparkleMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>A one-shot burst (Cross-Breeder splice).</summary>
        private static ParticleSystem BuildBurst(Transform parent, Vector3 localPos)
        {
            ParticleSystem ps = BuildSparkles(parent, localPos, 0.3f, 0f);
            var main = ps.main;
            main.loop = false;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startLifetime = 1.2f;
            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            ps.gameObject.name = "SpliceBurst";
            return ps;
        }

        // =====================================================================
        // Small helpers
        // =====================================================================

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale,
                                       Material mat, bool keepCollider = false)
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

        private static GameObject Rot(GameObject go, float x, float y, float z)
        {
            go.transform.localRotation = Quaternion.Euler(x, y, z);
            return go;
        }

        private static GameObject NoShadow(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static GameObject Empty(string name, Transform parent, Vector3 localPos, float yRotation = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRotation, 0f);
            return go;
        }

        private static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }

        private static void AddWorldLabel(Transform parent, Vector3 localPos, string text, Color color, float maxDistance = 12f)
        {
            var go = new GameObject("Label: " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var label = go.AddComponent<WorldLabel>();
            SetProps(label, so =>
            {
                so.FindProperty("text").stringValue = text;
                so.FindProperty("color").colorValue = color;
                so.FindProperty("maxDistance").floatValue = maxDistance;
            });
        }

        private static T AddComponent<T>(GameObject go, Action<SerializedObject> setup = null) where T : Component
        {
            T c = go.AddComponent<T>();
            if (setup != null) SetProps(c, setup);
            return c;
        }

        private static void SetProps(Object target, Action<SerializedObject> apply)
        {
            var so = new SerializedObject(target);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefs(SerializedObject so, string prop, IList<Object> values)
        {
            SerializedProperty list = so.FindProperty(prop);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void SetStrings(SerializedObject so, string prop, IList<string> values)
        {
            SerializedProperty list = so.FindProperty(prop);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        private static float Rand(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>A random point on a ring (for scattering props around a planet).</summary>
        private static Vector3 RingPoint(System.Random rng, float minRadius, float maxRadius)
        {
            float a = Rand(rng, 0f, Mathf.PI * 2f);
            float r = Rand(rng, minRadius, maxRadius);
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }
    }
}
