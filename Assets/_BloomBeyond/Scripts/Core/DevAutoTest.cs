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

            Log($"new game: moves [{string.Join(", ", flow.Data.unlockedMoves)}]");
            yield return TestRoomPhase1();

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
            Log($"{level.Id} arena: won {manager.Won}, cleared {GameFlow.Instance.IsCleared(level.Id)}, moves [{string.Join(", ", GameFlow.Instance.Data.unlockedMoves)}]");
            yield return Capture($"{level.Id}_h_win");
        }

        // ---------------- Phase 1: the moves, mobs and HUD in the test room ----------------

        private IEnumerator TestRoomPhase1()
        {
            yield return Go("TestRoom_Phase1", 2.5f);
            var room = FindAnyObjectByType<TestRoom>();
            var player = FindAnyObjectByType<PlayerController2D>();
            if (room == null || player == null) { Log("test room: MISSING TestRoom or player!"); yield break; }
            var combat = player.GetComponent<PlayerCombat>();
            BloomGauge gauge = combat.Gauge;
            player.Health.Invincible = true;

            var unlocked = new List<string>();
            foreach (Skill s in PlayerSkills.All) if (PlayerSkills.Has(s)) unlocked.Add(PlayerSkills.Key(s));
            Log($"test room: sandbox {PlayerSkills.SandboxAll}, moves [{string.Join(" ", unlocked)}], dash {player.CanDash}, gauge {gauge.Value:0}");
            yield return Capture("tr_a_start");

            Combat.Mobs.TrainingDummy plain = null, shelled = null;
            foreach (var d in FindObjectsByType<Combat.Mobs.TrainingDummy>())
                if (d.GetComponent<Hurtbox>().Armored) shelled = d; else plain = d;
            var slime = FindAnyObjectByType<Combat.Mobs.MossSlime>();
            var frog = FindAnyObjectByType<Combat.Mobs.SpitFrog>();
            if (plain == null || shelled == null || slime == null || frog == null) { Log("test room: MISSING a dummy or mob!"); yield break; }

            // J rush x4 on the plain dummy (the player faces right, the dummy is to the right).
            PlaceAt(player, plain.transform.position.x - 0.9f);
            yield return new WaitForSecondsRealtime(0.4f);
            int hp = plain.Health.Current;
            float g0 = gauge.Value;
            int maxStep = 0;
            for (int i = 0; i < 4; i++)
            {
                combat.DevPerform(Skill.Rush);
                yield return new WaitForSecondsRealtime(0.17f);
                maxStep = Mathf.Max(maxStep, combat.ComboStep);
            }
            Log($"test room: J x4 on dummy: HP {hp} -> {plain.Health.Current}, combo reached {maxStep}, gauge {g0:0} -> {gauge.Value:0}");

            // L, then Shift = chase (flash-step next to the dummy, in the air).
            yield return new WaitForSecondsRealtime(1.5f);   // The dummy may be refilling.
            PlaceAt(player, plain.transform.position.x - 3.2f);
            yield return new WaitForSecondsRealtime(0.3f);
            combat.DevPerform(Skill.Rush);   // Out of reach: just checks nothing breaks.
            yield return new WaitForSecondsRealtime(0.4f);
            PlaceAt(player, plain.transform.position.x - 1.2f);
            yield return new WaitForSecondsRealtime(0.3f);
            hp = plain.Health.Current;
            combat.DevPerform(Skill.Heavy);
            yield return new WaitForSecondsRealtime(0.3f);
            Vector2 before = player.transform.position;
            player.DevDash();
            yield return new WaitForSecondsRealtime(0.1f);
            Vector2 after = player.transform.position;
            Log($"test room: L on dummy: HP {hp} -> {plain.Health.Current}; Shift chase moved {before} -> {after}, hanging {player.Hanging}, " +
                $"afterimages {FindObjectsByType<Afterimage>().Length}");
            yield return Capture("tr_b_chase");
            yield return new WaitForSecondsRealtime(0.8f);

            // The shelled dummy: J clanks, L cracks the shell and hurts.
            PlaceAt(player, shelled.transform.position.x - 1.1f);
            yield return new WaitForSecondsRealtime(0.6f);
            Hurtbox shell = shelled.GetComponent<Hurtbox>();
            hp = shelled.Health.Current;
            combat.DevPerform(Skill.Rush);
            yield return new WaitForSecondsRealtime(0.45f);
            Log($"test room: J on shell: armored {shell.Armored}, HP {hp} -> {shelled.Health.Current} (should not change)");
            combat.DevPerform(Skill.Heavy);
            yield return new WaitForSecondsRealtime(0.6f);
            Log($"test room: L on shell: armored now {shell.Armored}, HP {hp} -> {shelled.Health.Current}, gauge {gauge.Value:0}");

            // Plain Shift dash: afterimages + distance.
            PlaceAt(player, -10f);
            yield return new WaitForSecondsRealtime(0.6f);
            before = player.transform.position;
            player.DevDash();
            yield return new WaitForSecondsRealtime(0.05f);
            int ghosts = FindObjectsByType<Afterimage>().Length;
            yield return new WaitForSecondsRealtime(0.25f);
            Log($"test room: Shift dash {before.x:0.0} -> {player.transform.position.x:0.0}, afterimages seen {ghosts}");

            // K: a seed shot at the slime, then a beam.
            PlaceAt(player, slime.transform.position.x - 5f);
            yield return new WaitForSecondsRealtime(0.3f);
            int slimeHp = slime.Health.Current;
            combat.DevPerform(Skill.KiBlast);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"test room: K shot at slime: HP {slimeHp} -> {slime.Health.Current}");
            gauge.SpendAll();
            Log($"test room: beam with empty gauge fired {combat.DevBeam()} (should be False)");
            gauge.Add(40f);
            PlaceAt(player, slime.transform.position.x - 5f);
            yield return new WaitForSecondsRealtime(0.3f);
            slimeHp = slime.Health.Current;
            bool fired = combat.DevBeam();
            yield return new WaitForSecondsRealtime(0.1f);
            yield return Capture("tr_c_beam");
            yield return new WaitForSecondsRealtime(0.4f);
            Log($"test room: beam fired {fired}, gauge 40 -> {gauge.Value:0}, slime HP {slimeHp} -> {slime.Health.Current} (dead {slime.Health.IsDead})");

            // I: hold to charge the aura, then tap when full to burst.
            gauge.SpendAll();
            PlaceAt(player, -7.5f);
            yield return new WaitForSecondsRealtime(0.3f);
            StartCoroutine(combat.DevCharge(1.2f));
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"test room: charging {combat.Charging}, rooted {player.Rooted}");
            yield return Capture("tr_d_aura");
            yield return new WaitForSecondsRealtime(1.2f);
            Log($"test room: after 1.2 s of charge: gauge {gauge.Value:0}, still charging {combat.Charging}");
            gauge.Add(BloomGauge.Max);
            player.Health.Invincible = false;
            player.Health.ForceDamage(1, Team.Enemy);
            player.Health.Invincible = true;
            int heartsBefore = player.Health.Current;
            hp = plain.Health.Current;
            combat.DevPerform(Skill.Burst);
            yield return new WaitForSecondsRealtime(0.15f);
            yield return Capture("tr_e_burst");
            yield return new WaitForSecondsRealtime(0.4f);
            Log($"test room: I burst: gauge {gauge.Value:0}, hearts {heartsBefore} -> {player.Health.Current}, dummy HP {hp} -> {plain.Health.Current}");

            // The Spit-Frog: wait for its bubbles; the bot hits one back, which should stun it.
            reflects = 0;
            PlaceAt(player, frog.transform.position.x - 4f);
            bool stunned = false;
            for (float t = 0f; t < 9f && !stunned; t += 0.1f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                stunned = frog.Stunned;
            }
            Log($"test room: frog bubbles reflected {reflects}, frog stunned {stunned}, frog HP {frog.Health.Current}/{frog.Health.Max}");
            yield return Capture("tr_d_frog");

            // Finish the frog with a burst so the room clears.
            PlaceAt(player, frog.transform.position.x - 2f);
            yield return new WaitForSecondsRealtime(0.4f);
            gauge.Add(BloomGauge.Max);
            yield return new WaitForSecondsRealtime(0.7f);   // Burst cooldown.
            combat.DevPerform(Skill.Burst);
            yield return new WaitForSecondsRealtime(1f);
            if (!frog.Health.IsDead) frog.Health.ForceDamage(99, Team.Player);
            if (!slime.Health.IsDead) slime.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(1f);
            Log($"test room: frog dead {frog.Health.IsDead}, slime dead {slime.Health.IsDead}, player HP {player.Health.Current}");
            yield return Capture("tr_e_clear");

            yield return TestCourse(player, combat);
        }

        /// <summary>The level pieces: mushroom, smashable walls, ambush gate, goal, exit challenger, exit.</summary>
        private IEnumerator TestCourse(PlayerController2D player, PlayerCombat combat)
        {
            var exit = FindAnyObjectByType<Level.LevelExit>();
            var mushroom = FindAnyObjectByType<Level.BouncyMushroom>();
            var goal = FindAnyObjectByType<Level.LevelGoal>();
            var challenger = FindAnyObjectByType<Level.ExitChallenger>();
            Level.AmbushGate ambush = null;
            foreach (var g in FindObjectsByType<Level.AmbushGate>()) if (!(g is Level.ExitChallenger)) ambush = g;
            Level.Smashable wall = null, crystal = null;
            foreach (var s in FindObjectsByType<Level.Smashable>()) if (s.name.StartsWith("Cracked")) wall = s; else crystal = s;
            if (exit == null || mushroom == null || goal == null || challenger == null || ambush == null || wall == null || crystal == null)
            {
                Log("course: MISSING a level piece!");
                yield break;
            }

            // Exit before the goal: should nag, not complete.
            PlaceAt(player, -12f);
            yield return new WaitForSecondsRealtime(0.4f);
            Log($"course: exit before goal completed {exit.IsCompleted} (should be False)");

            // Bouncy mushroom: walk into it, should launch high.
            PlaceAt(player, 15.5f);
            yield return new WaitForSecondsRealtime(0.3f);
            var rb = player.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(17f, 0.05f);
            float peak = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                peak = Mathf.Max(peak, player.transform.position.y);
                yield return null;
            }
            Log($"course: mushroom bounces {mushroom.Bounces}, peak height {peak:0.0} (ledge is at 6)");
            yield return Capture("tr_f_bounce");

            // Cracked wall: J clanks, K shots / L break it.
            PlaceAt(player, wall.transform.position.x - 1.5f);
            yield return new WaitForSecondsRealtime(0.4f);
            var wallHp = wall.GetComponent<Health>();
            int hp = wallHp.Current;
            combat.DevPerform(Skill.Rush);
            yield return new WaitForSecondsRealtime(0.4f);
            Log($"course: J on cracked wall: HP {hp} -> {wallHp.Current} (should not change)");
            for (int i = 0; i < 3 && !wall.IsBroken; i++)
            {
                combat.DevPerform(Skill.Heavy);
                yield return new WaitForSecondsRealtime(0.7f);
            }
            for (int i = 0; i < 4 && !wall.IsBroken; i++)
            {
                combat.DevPerform(Skill.KiBlast);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Log($"course: cracked wall broken {wall.IsBroken}, HP {wallHp.Current}");

            // Crystal on the ledge (stand on the ledge next to it), hiding coins.
            int coins = GameFlow.Instance.Data.coins;
            rb.position = new Vector2(crystal.transform.position.x - 1.6f, 6.1f);
            yield return new WaitForSecondsRealtime(0.4f);
            for (int i = 0; i < 3 && !crystal.IsBroken; i++)
            {
                combat.DevPerform(Skill.Heavy);
                yield return new WaitForSecondsRealtime(0.7f);
            }
            Log($"course: crystal broken {crystal.IsBroken}, player y {player.transform.position.y:0.0}");
            for (float x = crystal.transform.position.x; x < crystal.transform.position.x + 3f; x += 0.4f)
            {
                rb.position = new Vector2(x, 6.1f);
                yield return new WaitForSecondsRealtime(0.06f);
            }
            Log($"course: secret coins {coins} -> {GameFlow.Instance.Data.coins}");

            // Ambush gate.
            PlaceAt(player, ambush.transform.position.x);
            yield return new WaitForSecondsRealtime(0.9f);
            Log($"course: ambush state {ambush.State}, mobs left {ambush.MobsLeft}, objective '{Hud.CurrentObjective}'");
            yield return Capture("tr_g_ambush");
            PlaceAt(player, ambush.transform.position.x + 9.5f);   // Try to walk out: the barrier should stop us.
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"course: tried to leave the ambush: x {player.transform.position.x:0.0} (barrier at {ambush.transform.position.x + 8.5f:0.0})");
            PlaceAt(player, ambush.transform.position.x);
            foreach (var m in FindObjectsByType<Combat.Mobs.Mob>())
                if (!(m is Combat.Mobs.TrainingDummy) && !m.Health.IsDead) m.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(1.5f);
            Log($"course: ambush state {ambush.State}, objective '{Hud.CurrentObjective}'");

            // Goal, then the challenger on the way back, then the exit.
            PlaceAt(player, goal.transform.position.x);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"course: goal reached {goal.IsReached}, challenger armed {challenger.Armed}");
            PlaceAt(player, challenger.transform.position.x);
            yield return new WaitForSecondsRealtime(1f);
            Log($"course: challenger state {challenger.State}, mobs left {challenger.MobsLeft}");
            yield return Capture("tr_h_challenger");
            foreach (var m in FindObjectsByType<Combat.Mobs.Mob>())
                if (!(m is Combat.Mobs.TrainingDummy) && !m.Health.IsDead) m.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(1.5f);
            Log($"course: challenger state {challenger.State}");
            PlaceAt(player, -12f);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"course: exit completed {exit.IsCompleted}, objective '{Hud.CurrentObjective}'");
            yield return Capture("tr_i_exit");
        }

        private static void PlaceAt(PlayerController2D player, float x)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            Vector2 p = new Vector2(x, 0.05f);
            rb.position = p;
            rb.linearVelocity = Vector2.zero;
            player.transform.position = p;
            Physics2D.SyncTransforms();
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
