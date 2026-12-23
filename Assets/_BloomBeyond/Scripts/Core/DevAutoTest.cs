using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.Combat;
using BloomBeyond.Explore;
using BloomBeyond.UI;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Automated play-through, used only when the game is started with  -bbtest "folder"
    /// Tours the whole game: title, galaxy map, every planet (objective completed by cheat, gate
    /// checked), every boss fight (the player is invincible; a bot reflects shots so stuns get
    /// tested; the boss runs its patterns, is pushed into phase 2, then beaten), the ending.
    /// Screenshots go to the folder, and a summary (with every error logged) to summary.txt.
    /// Does nothing in normal play.
    /// </summary>
    public class DevAutoTest : MonoBehaviour
    {
        private string folder;
        private readonly List<string> report = new List<string>();
        private readonly List<string> errors = new List<string>();
        private int reflects;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbtest");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("DevAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<DevAutoTest>().folder = args[i + 1];
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;

        private void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{SceneManager.GetActiveScene().name}] {type}: {condition}\n{stack}");
        }

        private void Log(string line)
        {
            report.Add(line);
            Debug.Log("[AutoTest] " + line);
        }

        // The bot: in fights, hit back the first few reflectable shots that come close.
        private void Update()
        {
            var player = FindAnyObjectByType<PlayerController2D>();
            if (player == null || reflects >= 3) return;
            foreach (Projectile p in FindObjectsByType<Projectile>())
            {
                if (p.Team != Team.Enemy || !p.Reflectable) continue;
                if (Vector2.Distance(p.transform.position, (Vector2)player.transform.position + Vector2.up * 0.8f) > 2.5f) continue;
                if (p.TryReflect(Team.Player)) { reflects++; Log($"bot reflected a shot ({reflects})"); }
            }
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capture("00_title");

            GameFlow flow = GameFlow.Ensure();
            flow.NewGame();
            Hud.CloseMenu();

            yield return Go(Levels.GalaxyScene, 3f);
            Log($"galaxy: dialogue active {Dialogue.Active}, planets {FindObjectsByType<Galaxy.PlanetNode>().Length}");
            yield return Capture("01_galaxy_intro");
            Dialogue.Finish();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("02_galaxy");

            foreach (LevelInfo level in Levels.All)
            {
                yield return TestPlanet(level);
                yield return TestArena(level);
            }

            yield return Go(Levels.GalaxyScene, 3f);
            Log($"galaxy after: cores {flow.PowerCores}, dash {flow.HasMove("dash")}, dialogue {Dialogue.Active}");
            yield return Capture("90_galaxy_after");
            Dialogue.Finish();

            yield return Go(Levels.EndingScene, 7f);
            yield return Capture("95_ending");
            yield return new WaitForSecondsRealtime(1f);
            Dialogue.Finish();
            yield return new WaitForSecondsRealtime(14f);
            yield return Capture("96_ending_credits");
            Log($"ending: menu open {Hud.MenuOpen}");

            Log($"DONE. errors: {errors.Count}");
            var all = new List<string>(report) { "", "---- errors ----" };
            all.AddRange(errors);
            File.WriteAllLines(Path.Combine(folder, "summary.txt"), all);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator TestPlanet(LevelInfo level)
        {
            yield return Go(level.PlanetScene, 3.5f);
            Dialogue.Finish();
            GameFlow.Instance.InputLocked = false;
            PlanetStage stage = PlanetStage.Instance;
            if (stage == null) { Log($"{level.Id}: NO PlanetStage!"); yield break; }

            int coins = 0, shards = 0;
            foreach (Collectible c in FindObjectsByType<Collectible>())
                if (c.name.Contains("Shard")) shards++; else coins++;
            Log($"{level.Id} planet: objective {stage.Progress}/{stage.Required}, open {stage.Open}, coins {coins}, shards {shards}, " +
                $"npcs {FindObjectsByType<TalkNpc>().Length}, player {(stage.Player != null ? stage.Player.transform.position.ToString() : "MISSING")}");
            yield return Capture($"{level.Id}_a_planet");

            // Walk-test: does the player stand on solid ground at the spawn?
            yield return new WaitForSecondsRealtime(1f);
            Log($"{level.Id} planet: player grounded {stage.Player?.Grounded}, y {stage.Player?.transform.position.y:0.00}");

            stage.DevComplete();
            yield return new WaitForSecondsRealtime(1.5f);
            Log($"{level.Id} planet: after cheat open {stage.Open}");
            yield return Capture($"{level.Id}_b_open");

            BossGate gate = FindAnyObjectByType<BossGate>();
            if (gate == null) Log($"{level.Id}: NO BossGate!");
            else
            {
                Log($"{level.Id} gate -> {gate.ArenaScene} (matches catalog: {gate.ArenaScene == level.ArenaScene})");
                Vector3 front = gate.transform.position - gate.transform.forward * 3f;
                stage.Player.Teleport(front + Vector3.up * 0.2f, gate.transform.eulerAngles.y);
                yield return new WaitForSecondsRealtime(1.5f);
                Log($"{level.Id} at gate: grounded {stage.Player.Grounded}, y {stage.Player.transform.position.y:0.00}");
                yield return Capture($"{level.Id}_c_gate");
            }
        }

        private IEnumerator TestArena(LevelInfo level)
        {
            reflects = 0;
            yield return Go(level.ArenaScene, 1.5f);
            var manager = FindAnyObjectByType<ArenaManager>();
            if (manager == null) { Log($"{level.Id}: NO ArenaManager!"); yield break; }
            yield return Capture($"{level.Id}_d_intro");
            yield return new WaitForSecondsRealtime(1.6f);
            manager.SetGodMode(true);
            Boss boss = manager.Boss;
            Log($"{level.Id} arena: fighting {manager.Fighting}, boss {boss.DisplayName} {boss.Health.Current}/{boss.Health.Max}, hearts {manager.Player.Health.Max}");

            yield return new WaitForSecondsRealtime(7f);
            yield return Capture($"{level.Id}_e_fight");
            yield return new WaitForSecondsRealtime(7f);
            yield return Capture($"{level.Id}_f_fight");
            Log($"{level.Id} arena: boss HP {boss.Health.Current} after the bot's reflects ({reflects})");

            boss.Health.ForceDamage(Mathf.Max(1, boss.Health.Current - boss.Health.Max / 2 + 1), Team.Player);
            Log($"{level.Id} arena: phase 2 {boss.Phase2}, HP {boss.Health.Current}");
            yield return new WaitForSecondsRealtime(9f);
            yield return Capture($"{level.Id}_g_phase2");

            boss.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(6f);
            Log($"{level.Id} arena: won {manager.Won}, cleared {GameFlow.Instance.IsCleared(level.Id)}");
            yield return Capture($"{level.Id}_h_win");
        }

        private IEnumerator Go(string scene, float settle)
        {
            SceneLoader.Load(scene);
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(settle);
            Log($"loaded {SceneManager.GetActiveScene().name} (wanted {scene})");
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}.png"));
            Log($"shot {name}, fps ~{1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}");
        }
    }
}
