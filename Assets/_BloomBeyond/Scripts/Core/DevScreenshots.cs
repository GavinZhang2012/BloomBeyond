using System;
using System.Collections;
using System.IO;
using UnityEngine;
using BloomBeyond.Combat;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Automated smoke test, used only when the game is started with  -bbshots "folder"
    /// A tiny bot reflects the boss's first bubble (tests reflect + stun), then finishes the boss
    /// (tests the win screen + save), taking screenshots along the way, then quits.
    /// Lets a build be checked without anyone playing it. Does nothing in normal play.
    /// </summary>
    public class DevScreenshots : MonoBehaviour
    {
        private string folder;
        private bool reflectedOne;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbshots");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("DevScreenshots");
            DontDestroyOnLoad(go);
            go.AddComponent<DevScreenshots>().folder = args[i + 1];
        }

        private void Update()
        {
            if (reflectedOne) return;
            var player = FindAnyObjectByType<PlayerController2D>();
            if (player == null) return;
            foreach (Projectile p in FindObjectsByType<Projectile>())
            {
                if (p.Team != Team.Enemy || Vector2.Distance(p.transform.position, player.transform.position) > 3f) continue;
                reflectedOne = p.TryReflect(Team.Player);
                Debug.Log($"[DevScreenshots] bot reflected a bubble: {reflectedOne}");
            }
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            float start = Time.realtimeSinceStartup;
            (float time, string name)[] shots = { (1.0f, "intro"), (4.2f, "fight"), (0f, "stun"), (0f, "win") };

            yield return Shot(start, shots[0]);
            yield return Shot(start, shots[1]);

            // Wait for the stun (the bot reflects the first bubble that comes close).
            Boss boss = FindAnyObjectByType<Boss>();
            float limit = Time.realtimeSinceStartup + 10f;
            while (boss != null && boss.Health.DamageMultiplier < 1.5f && Time.realtimeSinceStartup < limit) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log($"[DevScreenshots] boss stunned: {boss != null && boss.Health.DamageMultiplier > 1.5f}, boss HP {boss?.Health.Current}");
            yield return Capture("stun");

            // Finish the fight.
            if (boss != null) boss.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(5.5f);
            Debug.Log($"[DevScreenshots] level 1-1 cleared: {GameFlow.Instance.IsCleared("1-1")}");
            yield return Capture("win");

            // Rematch: reload the arena (what E / R does on the win screen) and check it restarts cleanly.
            SceneLoader.Reload();
            yield return new WaitForSecondsRealtime(4f);
            Boss again = FindAnyObjectByType<Boss>();
            var hero = FindAnyObjectByType<PlayerController2D>();
            Debug.Log($"[DevScreenshots] rematch: boss HP {again?.Health.Current}/{again?.Health.Max}, player HP {hero?.Health.Current}, " +
                      $"input locked {GameFlow.Instance.InputLocked}, timeScale {Time.timeScale}");
            yield return Capture("rematch");

            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator Shot(float start, (float time, string name) shot)
        {
            while (Time.realtimeSinceStartup - start < shot.time) yield return null;
            yield return Capture(shot.name);
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}.png"));
            Debug.Log($"[DevScreenshots] {name}, fps ~{1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}");
        }
    }
}
