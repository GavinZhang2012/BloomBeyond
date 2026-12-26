using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloomBeyond.Core
{
    /// <summary>
    /// The soundtrack. Each scene can have a theme (Resources/Audio/Music, made by Tools/Audio/make_audio.py);
    /// changing scenes cross-fades to the new one, or fades out where there's none. Themes loop seamlessly.
    ///
    ///   Title, Ending   "Bloom Beyond"  (menu_theme)
    ///   GalaxyMap       "Starlane"      (rocket_theme: flying the ship between planets)
    ///   1-1 Glimmermarsh  "Glimmer Marsh" (marsh_theme)    the planet, its story fights, arenas and duels
    ///   1-2 Cinder-4      "Cinder Forge"  (cinder_theme)
    ///   1-3 Whisper Ring  "Whisper Ring"  (ring_theme)
    ///   F   Hollow Core   "Hollow Core"   (core_theme)
    ///
    /// Menus and the 3D planet hubs loop their theme. Side-view levels (story fights, duels, boss arenas) play their
    /// island's theme for the first LevelIntroSeconds only, then fade to silence so the fight sounds carry the level.
    ///
    /// Music.Play("menu_theme") / Music.Stop() from anywhere for anything scripted.
    /// </summary>
    public static class Music
    {
        /// <summary>Overall music volume: the mix level times the player's Settings (0 when sound is off).</summary>
        public static float Volume => 0.3f * GameSettings.MusicLevel;

        /// <summary>Side-view levels play their theme only for this long at the start, then fade out (3D hubs and menus loop).</summary>
        public const float LevelIntroSeconds = 25f;
        public const float LevelOutroFade = 6f;

        private static MonoBehaviour host;
        private static AudioSource a, b;   // Two sources: one fades out while the other fades in.
        private static string current;
        private static Coroutine fading;
        private static float fadeTime = 1.5f;
        private static Coroutine introTimer;   // Fades a side-view level's theme out after its opening stretch.

        public static void Init(MonoBehaviour owner)
        {
            if (host != null) return;   // (Unity-null after a play session ends: domain reload is off, so start over.)
            host = owner;
            current = null;
            fading = null;
            introTimer = null;
            a = Make(owner.gameObject);
            b = Make(owner.gameObject);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ForScene(SceneManager.GetActiveScene().name);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) ForScene(scene.name);
        }

        private static AudioSource Make(GameObject go)
        {
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 0;   // Music never gets cut for effects.
            return s;
        }

        private static void ForScene(string scene)
        {
            if (introTimer != null) { host.StopCoroutine(introTimer); introTimer = null; }
            switch (scene)
            {
                case Levels.TitleScene:
                case Levels.EndingScene:
                case Levels.EndingScene2:
                    Play("menu_theme");
                    break;
                case Levels.GalaxyScene:
                case Levels.GalaxyScene2:
                    Play("rocket_theme");
                    break;
                default:
                    string island = IslandTheme(scene);
                    if (island == null) { Stop(1.2f); break; }
                    Play(island);
                    // The 3D planet hubs keep their theme; side-view levels (fights, duels, arenas) only open with it.
                    if (!scene.StartsWith("Planet_")) introTimer = host.StartCoroutine(IntroThenFade());
                    break;
            }
        }

        private static IEnumerator IntroThenFade()
        {
            yield return new WaitForSecondsRealtime(LevelIntroSeconds);
            introTimer = null;
            Stop(LevelOutroFade);
        }

        /// <summary>The island a scene belongs to, from its name: Planet_1-2_Cinder4, Fight_1-1_Hideout, Duel_1-3_Kestrel, Arena_F_HollowWarden...</summary>
        private static string IslandTheme(string scene)
        {
            string[] parts = scene.Split('_');
            if (parts.Length < 2) return null;
            switch (parts[1])
            {
                case "1-1": return "marsh_theme";
                case "1-2": return "cinder_theme";
                case "1-3": return "ring_theme";
                case "F": return "core_theme";
                // Chapter 2 borrows the closest chapter 1 themes until it gets its own (drop a clip in
                // Resources/Audio/Music named reef_theme / frost_theme / clock_theme / crown_theme to override).
                case "2-1": return Pick("reef_theme", "marsh_theme");
                case "2-2": return Pick("frost_theme", "ring_theme");
                case "2-3": return Pick("clock_theme", "cinder_theme");
                case "2F": return Pick("crown_theme", "core_theme");
                default: return null;
            }
        }

        private static string Pick(string own, string fallback) => Resources.Load<AudioClip>("Audio/Music/" + own) != null ? own : fallback;

        /// <summary>The Settings changed: glide to the new volume (or silence) right away.</summary>
        public static void Refresh()
        {
            if (host != null) Fade(0.05f);   // Near-instant: an "off" switch should go quiet at once.
        }

        /// <summary>Cross-fades to a theme (no restart if it's already playing).</summary>
        public static void Play(string theme, float fade = 1.5f)
        {
            if (host == null || theme == current) return;
            AudioClip clip = Resources.Load<AudioClip>("Audio/Music/" + theme);
            if (clip == null) { Stop(fade); return; }
            current = theme;
            AudioSource from = a, to = b;
            a = to; b = from;   // 'a' is always the one playing (or about to).
            to.clip = clip;
            to.time = 0f;
            to.volume = 0f;
            to.Play();
            Fade(fade);
        }

        public static void Stop(float fade = 1.5f)
        {
            if (host == null || current == null) return;
            current = null;
            Fade(fade);
        }

        /// <summary>
        /// Every source glides toward its target: the current theme (a) up to Volume, everything else down to silence.
        /// So a new fade can start any time, even mid-fade, and nothing is ever left playing underneath.
        /// </summary>
        private static void Fade(float seconds)
        {
            fadeTime = Mathf.Max(0.05f, seconds);
            if (fading == null) fading = host.StartCoroutine(FadeRoutine());
        }

        private static IEnumerator FadeRoutine()
        {
            while (true)
            {
                float step = Mathf.Max(Volume, 0.2f) * Time.unscaledDeltaTime / fadeTime;   // (Never 0, or fading to silence would never finish.)   // Real time: works while paused or in hit-stop.
                bool done = true;
                foreach (AudioSource s in new[] { a, b })
                {
                    if (s == null) continue;
                    float want = s == a && current != null ? Volume : 0f;
                    if (want > 0f && !s.isPlaying && s.clip != null) s.Play();   // Music switched back on after it was stopped at 0.
                    s.volume = Mathf.MoveTowards(s.volume, want, step);
                    if (s.volume <= 0f && want <= 0f && s.isPlaying) s.Stop();
                    if (!Mathf.Approximately(s.volume, want)) done = false;
                }
                if (done) break;
                yield return null;
            }
            fading = null;
        }
    }
}
