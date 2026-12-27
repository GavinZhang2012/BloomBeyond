using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloomBeyond.Core
{
    /// <summary>
    /// The world's background sound, under the music: a seamless loop per world (Resources/Audio/Ambience, made by
    /// Tools/Audio/make_audio.py "ambience"), cross-faded on scene changes like the music.
    ///
    ///   1-1 Glimmermarsh  amb_marsh    crickets, frog croaks, lapping water
    ///   1-2 Cinder-4      amb_cinder   deep rumble, lava blubs, ember crackle
    ///   1-3 Whisper Ring  amb_ring     gusting wind, distant wind chimes
    ///   F   Hollow Core   amb_core     low hum, crystal shimmer
    ///
    /// Levels are set so every world sits about 7-8 dB under its music theme (atmosphere, not noise).
    /// The planet hubs, story fights, duels and arenas of a world all share its loop (side-view levels fade their
    /// music out after a while, so the ambience carries them). Menus and the galaxy map have none.
    /// It counts as a sound effect: the Settings' effects level scales it (off when sound is off).
    /// </summary>
    public static class Ambience
    {
        /// <summary>The mix level under the music and effects (each world's loop also has its own trim).</summary>
        public const float Mix = 0.55f;

        private static MonoBehaviour host;
        private static AudioSource a, b;   // 'a' plays the current loop; 'b' fades out the previous one.
        private static string current;
        private static float trim = 1f;
        private static Coroutine fading;
        private static float fadeTime = 2f;

        public static float Volume => current == null ? 0f : Mix * trim * GameSettings.SfxLevel;
        /// <summary>The loop playing now (null = none).</summary>
        public static string Current => current;

        public static void Init(MonoBehaviour owner)
        {
            if (host != null) return;   // (Unity-null after a play session ends: domain reload is off, so start over.)
            host = owner;
            current = null;
            fading = null;
            a = Make(owner.gameObject);
            b = Make(owner.gameObject);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Play(ForScene(SceneManager.GetActiveScene().name, out trim));
        }

        private static AudioSource Make(GameObject go)
        {
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 64;   // Below the music (0), above one-shot effects (128): a burst of hits never cuts it.
            return s;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            string loop = ForScene(scene.name, out float t);
            if (loop != current) trim = t;
            Play(loop);
        }

        /// <summary>The loop for a scene (Planet_1-2_Cinder4, Fight_1-1_Hideout, Arena_F_HollowWarden...), and its level trim.</summary>
        public static string ForScene(string scene, out float levelTrim)
        {
            levelTrim = 1f;
            string[] parts = scene.Split('_');
            if (parts.Length < 2) return null;
            switch (parts[1])
            {
                case "1-1": levelTrim = 1f; return "amb_marsh";
                case "1-2": levelTrim = 0.5f; return "amb_cinder";   // Bass-heavy: a little lower.
                case "1-3": levelTrim = 0.6f; return "amb_ring";
                case "F": levelTrim = 0.3f; return "amb_core";       // A constant hum: keep it well under.
                // Chapter 2 borrows the closest world until it gets its own loop (drop amb_reef / amb_frost /
                // amb_clock / amb_crown into Resources/Audio/Ambience to override).
                case "2-1": levelTrim = 1f; return Pick("amb_reef", "amb_marsh");
                case "2-2": levelTrim = 0.6f; return Pick("amb_frost", "amb_ring");
                case "2-3": levelTrim = 0.6f; return Pick("amb_clock", "amb_ring");
                case "2F": levelTrim = 0.3f; return Pick("amb_crown", "amb_core");
                default: return null;
            }
        }

        private static string Pick(string own, string fallback) => Resources.Load<AudioClip>("Audio/Ambience/" + own) != null ? own : fallback;

        /// <summary>Cross-fades to a loop (null = fade to silence). No restart if it's already playing.</summary>
        public static void Play(string loop, float fade = 2f)
        {
            if (host == null || loop == current) return;
            AudioClip clip = loop != null ? Resources.Load<AudioClip>("Audio/Ambience/" + loop) : null;
            if (clip == null) { current = null; Fade(fade); return; }
            current = loop;
            AudioSource from = a, to = b;
            a = to; b = from;
            to.clip = clip;
            to.time = Random.Range(0f, clip.length);   // Start somewhere new each visit, so it never sounds like a restart.
            to.volume = 0f;
            to.Play();
            Fade(fade);
        }

        /// <summary>The Settings changed: glide to the new level (or silence) right away.</summary>
        public static void Refresh()
        {
            if (host != null) Fade(0.05f);
        }

        private static void Fade(float seconds)
        {
            fadeTime = Mathf.Max(0.05f, seconds);
            if (fading == null) fading = host.StartCoroutine(FadeRoutine());
        }

        private static IEnumerator FadeRoutine()
        {
            while (true)
            {
                float step = Mathf.Max(Volume, 0.2f) * Time.unscaledDeltaTime / fadeTime;   // Real time: works while paused or in hit-stop.
                bool done = true;
                foreach (AudioSource s in new[] { a, b })
                {
                    if (s == null) continue;
                    float want = s == a ? Volume : 0f;
                    if (want > 0f && !s.isPlaying && s.clip != null) s.Play();   // Switched back on after sound was off.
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
