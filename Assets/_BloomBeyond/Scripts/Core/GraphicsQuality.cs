using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Graphics presets + dynamic resolution, so the game stays smooth on integrated GPUs (AMD Radeon / Intel laptops):
    ///   AUTO         picks Performance on phones, Balanced on an integrated / low-memory GPU, Quality on a real graphics card.
    ///   PERFORMANCE  ~70% render scale (FSR upscaled), small shadow map, fewer per-object lights.
    ///   BALANCED     ~85% render scale (FSR), 1K shadows.
    ///   QUALITY      full resolution, 2K shadows, every light.
    /// In a build, the render scale then slides inside the preset's range to hold ~60 fps (dynamic resolution).
    /// The pipeline asset is CLONED at startup and only the clone is changed, so the project's asset on disk never is.
    /// Kept in PlayerPrefs with the other settings (GameSettings).
    /// </summary>
    public class GraphicsQuality : MonoBehaviour
    {
        public enum Mode { Auto, Performance, Balanced, Quality }

        private struct Preset { public float Scale, Min, Max, ShadowDistance; public int Shadows, Lights; public bool Soft; }

        private static readonly Preset[] Presets =
        {
            default,
            new Preset { Scale = 0.72f, Min = 0.6f, Max = 0.8f, Shadows = 1024, ShadowDistance = 28f, Lights = 2, Soft = false },
            new Preset { Scale = 0.85f, Min = 0.7f, Max = 1.0f, Shadows = 1024, ShadowDistance = 38f, Lights = 3, Soft = true },
            new Preset { Scale = 1.0f, Min = 0.85f, Max = 1.0f, Shadows = 2048, ShadowDistance = 45f, Lights = 4, Soft = true },
        };

        private const string Key = "bb_graphics";
        private static GraphicsQuality instance;
        private static UniversalRenderPipelineAsset asset;
        private static Mode mode = (Mode)(-1);

        private Preset live;
        private float scale, windowTime;
        private int windowFrames, slow, fast;

        /// <summary>The chosen setting (Auto included).</summary>
        public static Mode Chosen { get { if ((int)mode < 0) mode = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, 3); return mode; } }
        /// <summary>What Auto resolved to (or the chosen preset).</summary>
        public static Mode Effective => Chosen != Mode.Auto ? Chosen : Application.isMobilePlatform ? Mode.Performance : (IsIntegratedGpu ? Mode.Balanced : Mode.Quality);   // Phones: Performance (dense screens, hot chips).
        public static float CurrentScale => asset != null ? asset.renderScale : 1f;

        public static bool IsIntegratedGpu
        {
            get
            {
                string n = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
                if (n.Contains("intel") || n.Contains("uhd") || n.Contains("iris") || n.Contains("vega") || n.Contains("radeon(tm) graphics") ||
                    n.Contains("radeon graphics") || n.Contains("780m") || n.Contains("760m") || n.Contains("680m") || n.Contains("660m")) return true;
                return SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize <= 2048;
            }
        }

        public static string Label()
        {
            string s = Chosen.ToString().ToUpperInvariant();
            return Chosen == Mode.Auto ? $"{s} ({Effective})" : s;
        }

        public static void Cycle()
        {
            mode = (Mode)(((int)Chosen + 1) % 4);
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
            Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Graphics Quality");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GraphicsQuality>();
            Apply();
        }

        /// <summary>Applies the current preset to the (cloned) pipeline asset.</summary>
        public static void Apply()
        {
            if (asset == null)
            {
                var src = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
                if (src == null) return;
                asset = Instantiate(src);
                asset.name = src.name + " (runtime)";
                QualitySettings.renderPipeline = asset;
            }
            Preset p = Presets[(int)Effective];
            asset.renderScale = p.Scale;
            asset.upscalingFilter = p.Scale < 0.999f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
            asset.fsrOverrideSharpness = true;
            asset.fsrSharpness = 0.85f;
            asset.mainLightShadowmapResolution = p.Shadows;
            asset.shadowDistance = p.ShadowDistance;
            asset.maxAdditionalLightsCount = p.Lights;
            asset.msaaSampleCount = 1;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (instance != null) { instance.live = p; instance.scale = p.Scale; instance.slow = instance.fast = 0; }
        }

        private void Update()
        {
            // Dynamic resolution only in a real build: the editor's own overhead would make it drop for no reason.
            if (Application.isEditor || asset == null) return;
            windowTime += Time.unscaledDeltaTime;
            windowFrames++;
            if (windowTime < 0.5f) return;
            float fps = windowFrames / windowTime;
            windowTime = 0f;
            windowFrames = 0;
            if (fps < 52f) { slow++; fast = 0; } else if (fps > 58.5f) { fast++; slow = 0; } else { slow = 0; fast = 0; }
            if (slow >= 2 && scale > live.Min + 0.001f) { scale = Mathf.Max(live.Min, scale - 0.05f); slow = 0; asset.renderScale = scale; }
            else if (fast >= 10 && scale < live.Max - 0.001f) { scale = Mathf.Min(live.Max, scale + 0.05f); fast = 0; asset.renderScale = scale; }
        }
    }
}
