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
    ///
    /// Music.Play("menu_theme") / Music.Stop() from anywhere for anything scripted.
    /// </summary>
    public static class Music
    {
        /// <summary>Overall music volume (0..1).</summary>
        public static float Volume = 0.55f;

        private static MonoBehaviour host;
        private static AudioSource a, b;   // Two sources: one fades out while the other fades in.
        private static string current;
        private static Coroutine fading;
        private static float fadeTime = 1.5f;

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
            switch (scene)
            {
                case Levels.TitleScene:
                case Levels.EndingScene:
                    Play("menu_theme");
                    break;
                case Levels.GalaxyScene:
                    Play("rocket_theme");
                    break;
                default:
                    Stop(1.2f);
                    break;
            }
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
                float step = Volume * Time.unscaledDeltaTime / fadeTime;   // Real time: works while paused or in hit-stop.
                bool done = true;
                foreach (AudioSource s in new[] { a, b })
                {
                    if (s == null) continue;
                    float want = s == a && current != null ? Volume : 0f;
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
