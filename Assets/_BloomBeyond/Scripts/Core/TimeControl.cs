using System.Collections;
using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Game speed in one place, so effects don't fight each other:
    ///   BaseScale  = normal speed (1), or slow-motion (e.g. 0.3 on the final hit)
    ///   HitStop()  = freezes for a few hundredths of a second on impact, then returns to BaseScale.
    ///   Paused     = the pause menu is open: time stands still, whatever else is going on.
    /// "Hit-stop" is the tiny freeze that makes hits feel heavy (every action game uses it).
    /// Godot equivalent: Engine.time_scale.
    /// </summary>
    public static class TimeControl
    {
        /// <summary>Hit-stop lengths (seconds). Light = M1 jabs, Medium = Z hits, Heavy = X hits, reflects, bursts, staggers.</summary>
        public const float StopLight = 0.025f, StopMedium = 0.04f, StopHeavy = 0.06f;

        /// <summary>
        /// The player's own hits (ImpactFeedback tiers). Longer than the enemy-side stops above, so the
        /// player's blows are the ones that "land". Input is buffered through these (PlayerCombat).
        /// </summary>
        public const float StopJab = 0.05f, StopFinisher = 0.085f, StopSmash = 0.12f, StopUltimate = 0.16f;

        private static float baseScale = 1f;
        private static float stopUntil;
        private static bool paused;
        private static Coroutine running;

        public static float BaseScale
        {
            get => baseScale;
            set
            {
                baseScale = value;
                Apply();
            }
        }

        public static bool Paused
        {
            get => paused;
            set
            {
                paused = value;
                Apply();
            }
        }

        public static void Reset()
        {
            baseScale = 1f;
            stopUntil = 0f;
            paused = false;
            running = null;
            Time.timeScale = 1f;
        }

        public static void HitStop(float seconds)
        {
            if (GameFlow.Instance == null || paused) return;
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + seconds);
            Time.timeScale = 0.02f;
            if (running == null) running = GameFlow.Instance.StartCoroutine(Release());
        }

        private static void Apply()
        {
            if (paused) Time.timeScale = 0f;
            else if (Time.unscaledTime >= stopUntil) Time.timeScale = baseScale;
            else Time.timeScale = 0.02f;
        }

        private static IEnumerator Release()
        {
            // Unscaled time ignores timeScale (normal waits would almost never end at 0.02x).
            while (Time.unscaledTime < stopUntil) yield return null;
            running = null;
            Apply();
        }
    }
}
