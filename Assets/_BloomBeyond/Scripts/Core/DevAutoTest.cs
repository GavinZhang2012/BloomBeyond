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
            // BB_ONLY="1-2,1-3": a shorter tour of just those planets (and the ending), skipping the test room, shop and cold open.
            string only = Environment.GetEnvironmentVariable("BB_ONLY");
            bool partial = !string.IsNullOrEmpty(only);
            if (partial) Log($"partial tour: {only}");
            if (partial && Array.Exists(only.Split(','), id => Levels.Get(id) != null && Levels.Get(id).Chapter == 2))
            {
                // A Chapter 2-only tour stands in for a player who has finished Chapter 1: they always know every
                // Chapter 1 move (L Vanish Strike from the Rock Nomads, etc.), so grant them like real progress would.
                foreach (Skill s in PlayerSkills.All) PlayerSkills.Unlock(s);
                Log($"ch2 tour: chapter 1 moves granted [{string.Join(", ", flow.Data.unlockedMoves)}]");
            }
            else if (partial && Array.IndexOf(only.Split(','), "1-1") < 0)
            {
                // A Chapter 1 tour that skips 1-1 stands in for a player who cleared it: they earned L (Vanish Strike)
                // there, and the armored foes on 1-2 and 1-3 need it.
                PlayerSkills.Unlock(Skill.Heavy);
                Log("partial tour: L granted (stands in for clearing 1-1)");
            }
            if (!partial) yield return TestRoomPhase1();

            yield return Go(Levels.GalaxyScene, 3f);
            Log($"galaxy: dialogue active {Dialogue.Active}, planets {FindObjectsByType<Galaxy.PlanetNode>().Length}");
            yield return Capture("01_galaxy_intro");
            Dialogue.Finish();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("02_galaxy");
            if (!partial) yield return TestShop();

            if (!partial) yield return TestColdOpen();

            foreach (LevelInfo level in Levels.All)
            {
                if (partial && Array.IndexOf(only.Split(','), level.Id) < 0) continue;
                yield return TestPlanet(level);
                if (level.Id == "1-2") yield return TestEmberPass();
                yield return TestGauntlets(level);
                yield return TestArena(level);
            }

            yield return Go(Levels.GalaxyScene, 3f);
            Log($"galaxy after: cores {flow.PowerCores}, dash {flow.HasMove("dash")}, dialogue {Dialogue.Active}");
            yield return Capture("90_galaxy_after");
            Dialogue.Finish();

            // Chapter 2 in the tour: its own galaxy map (the warp gate back) and its own ending.
            bool ch2 = !partial ? false : Array.Exists(only.Split(','), id => Levels.Get(id) != null && Levels.Get(id).Chapter == 2);
            if (ch2)
            {
                Galaxy.GalaxyMap.ArrivingByWarp = true;
                yield return Go(Levels.GalaxyScene2, 3f);
                var gates = FindObjectsByType<Galaxy.WarpGate>();
                Log($"galaxy ch2: planets {FindObjectsByType<Galaxy.PlanetNode>().Length} (4), warp gates {gates.Length} (1), seeds {flow.VerdantSeeds}, hearts {flow.MaxHearts}, dialogue {Dialogue.Active}");
                yield return Capture("91_galaxy_ch2");
                Dialogue.Finish();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("92_galaxy_ch2_after");
                yield return Go(Levels.EndingScene2, 7f);
                yield return Capture("93_ending_ch2");
                Dialogue.Finish();
                yield return new WaitForSecondsRealtime(12f);
                yield return Capture("94_ending_ch2_credits");
                for (float waited = 0f; waited < 45f && !Hud.MenuOpen; waited += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
                Log($"ending ch2: menu open {Hud.MenuOpen}");
                Hud.CloseMenu();
            }

            // A chapter 2 tour stops at its own ending (the chapter 1 ending is checked by the full tour).
            if (!ch2)
            {
                yield return Go(Levels.EndingScene, 7f);
                yield return Capture("95_ending");
                yield return new WaitForSecondsRealtime(1f);
                Dialogue.Finish();
                yield return new WaitForSecondsRealtime(12f);
                yield return Capture("96_ending_credits");
                // The rest of the credits roll (7 cards), then THE END. With chapter 2 unlocked a stinger ("Meanwhile,
                // beyond the warp gate...") plays first and the menu becomes TO BE CONTINUED, so wait for it (up to 45 s).
                for (float waited = 0f; waited < 45f && !Hud.MenuOpen; waited += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
                Log($"ending: menu open {Hud.MenuOpen}");
            }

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
            {
                // The explore extras (PlanetExtras / Chapter2Extras): critters by kind, quests, chests, rune puzzles.
                var kinds = new Dictionary<string, int>();
                foreach (var c in FindObjectsByType<ExploreCritter>()) { string k = c.Type.ToString(); kinds[k] = kinds.TryGetValue(k, out int n) ? n + 1 : 1; }
                string ks = ""; foreach (var kv in kinds) ks += $"{kv.Key} x{kv.Value} ";
                Log($"{level.Id} extras: critters [{ks.Trim()}], quest givers {FindObjectsByType<QuestGiver>().Length}, quest items {FindObjectsByType<QuestItem>().Length}, " +
                    $"chests {FindObjectsByType<TreasureChest>().Length}, rune puzzles {FindObjectsByType<RunePuzzle>().Length}");
            }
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

        /// <summary>Cinder-4's middle: the lava maze, the Ember Pass fight (waves, Clinker's slag shell), and back.</summary>
        private IEnumerator TestEmberPass()
        {
            yield return Go(Levels.Get("1-2").PlanetScene, 3f);
            Dialogue.Finish();
            GameFlow.Instance.InputLocked = false;
            PlanetStage stage = PlanetStage.Instance;
            FightDoor door = null;   // Cinder-4 has several fight doors now (the Iron Duel side quest too): pick the pass.
            foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include)) if (d.FightScene == Levels.EmberPassScene) door = d;
            var pit = FindAnyObjectByType<CritterArena>();
            Log($"1-2 pit: arena {pit != null}, maze gone {GameObject.Find("The Ember Maze") == null}, pass door {door != null}, done already {door?.Done} (False)");
            if (door == null || stage == null) yield break;

            // A look into the Scorch Pit from the canyon, then a full round: walls of fire, three waves of imps.
            stage.Player.Teleport(new Vector3(-1.5f, 0.2f, 31.4f), 0f);
            yield return new WaitForSecondsRealtime(1.5f);
            Log($"1-2 pit: at the mouth, grounded {stage.Player.Grounded}, round running {pit?.Running} (False)");
            yield return Capture("1-2_m_pit");
            if (pit != null)
            {
                stage.Player.Teleport(pit.transform.position + new Vector3(0f, 0.3f, -3f), 0f);
                yield return new WaitForSecondsRealtime(3.2f);
                GameObject wall = GameObject.Find("Fire Wall South");
                Log($"1-2 pit: inside, grounded {stage.Player.Grounded}, running {pit.Running}, fire wall up {wall != null && wall.activeInHierarchy}, wave {pit.Wave + 1}, imps {pit.Alive.Count}");
                yield return Capture("1-2_m_pit_fight");
                for (float t = 0f; t < 60f && !pit.Won; t += 0.5f)
                {
                    foreach (ExploreCritter c in new List<ExploreCritter>(pit.Alive)) if (c != null) c.Strike(c.transform.position + Vector3.back, 99);
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                wall = GameObject.Find("Fire Wall South");
                Log($"1-2 pit: won {pit.Won} (True), fire wall down {wall == null || !wall.activeInHierarchy} (True)");
                yield return Capture("1-2_m_pit_won");
            }

            // Smash boulder 1 (it must still be smashed after the trip into the pass).
            Breakable first = null;
            foreach (var br in FindObjectsByType<Breakable>()) if (first == null || br.transform.position.z < first.transform.position.z) first = br;
            for (int i = 0; i < 3; i++) first.Hit(first.transform.position + Vector3.back * 2f);
            int progress = stage.Progress;

            stage.Player.Teleport(door.transform.position + Vector3.back * 2.5f + Vector3.up * 0.2f, 0f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("1-2_n_pass_door");
            door.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            var ep = FindAnyObjectByType<Level.EmberPass>();
            var player = FindAnyObjectByType<PlayerController2D>();
            Log($"ember pass: landed in {SceneManager.GetActiveScene().name} (wanted {Levels.EmberPassScene}), director {ep != null}, player x {player?.transform.position.x:0.0}");
            if (ep == null || player == null) yield break;
            var combat = player.GetComponent<PlayerCombat>();
            player.Health.Invincible = true;
            yield return Advance(() => !Dialogue.Active, 6f);
            yield return Capture("ep_a_start");

            for (int i = 0; i < ep.Waves.Length; i++)
            {
                PlaceAt(player, ep.Waves[i].transform.position.x);
                yield return new WaitForSecondsRealtime(1.4f);
                Log($"ember pass: wave {i + 1}: gate {ep.Waves[i].State}, foes {ep.Waves[i].MobsLeft}");
                yield return Capture($"ep_b_wave{i + 1}");
                foreach (var m in FindObjectsByType<Combat.Mobs.Mob>())
                    if (m.gameObject.activeInHierarchy && !(m is Combat.Mobs.BogBrute)) { m.Health.ForceDamage(99, Team.Player); yield return new WaitForSecondsRealtime(0.2f); }
                yield return new WaitForSecondsRealtime(2f);
                Log($"ember pass: wave {i + 1} after: gate {ep.Waves[i].State} (Cleared)");
            }

            // Clinker: J clanks off the slag shell, L cracks it, then he can be hurt.
            PlaceAt(player, ep.BossGate.transform.position.x);
            yield return Advance(() => ep.ClinkerBrute.gameObject.activeInHierarchy && !ep.Busy, 15f);
            yield return Capture("ep_c_clinker");
            var clinker = ep.ClinkerBrute;
            clinker.Freeze();
            player.Teleport(new Vector3(clinker.transform.position.x - 1.7f, 0.05f, 0f), 1);
            yield return new WaitForSecondsRealtime(0.3f);
            int hp = clinker.Health.Current;
            combat.DevPerform(Skill.Rush);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"ember pass: J on Clinker: HP {hp} -> {clinker.Health.Current} (same), clanks {ep.ShellClanks}, shell cracked {ep.ShellCracked} (False)");
            player.Teleport(new Vector3(clinker.transform.position.x - 2.2f, 0.05f, 0f), 1);
            yield return new WaitForSecondsRealtime(0.3f);
            hp = clinker.Health.Current;
            combat.DevPerform(Skill.Heavy);
            yield return new WaitForSecondsRealtime(0.7f);
            Log($"ember pass: L on Clinker: shell cracked {ep.ShellCracked} (True), armored {ep.ClinkerShell.Armored} (False), HP {hp} -> {clinker.Health.Current}");
            yield return Capture("ep_d_cracked");
            clinker.Resume();
            clinker.Health.ForceDamage(99, Team.Player);
            yield return Advance(() => ep.Won && !ep.Busy, 12f);
            Log($"ember pass: won {ep.Won}, flag {StoryFlags.Has(Level.EmberPass.DoneFlag)}, exit open {ep.ExitDoor != null && ep.ExitDoor.gameObject.activeInHierarchy}");
            yield return Capture("ep_e_won");
            player.Health.Invincible = false;

            ep.ExitDoor.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Dialogue.Finish();
            stage = PlanetStage.Instance;
            GameObject slag = GameObject.Find("Slag Wall (until the Ember Pass is won)");
            int smashed = 0;
            foreach (var br in FindObjectsByType<Breakable>()) smashed++;
            Log($"1-2 after the pass: scene {SceneManager.GetActiveScene().name}, player z {stage?.Player.transform.position.z:0.0} (67.8), slag wall gone {slag == null}, " +
                $"objective {stage?.Progress}/{stage?.Required} (was {progress}), boulders left standing {smashed} (2), returning {stage?.Returning}");
            yield return Capture("1-2_p_after_pass");
        }

        /// <summary>Every story fight (Gauntlet) behind a fight door on this planet: in, waves, champion, out.</summary>
        private IEnumerator TestGauntlets(LevelInfo level)
        {
            yield return Go(level.PlanetScene, 2.5f);
            var scenes = new System.Collections.Generic.List<string>();
            foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (d.FightScene != Levels.EmberPassScene) scenes.Add(d.FightScene);
            scenes.Sort();
            Log($"{level.Id}: story fights {scenes.Count}: {string.Join(", ", scenes)}");
            foreach (string s in scenes) yield return TestGauntlet(level, s);
        }

        private IEnumerator TestGauntlet(LevelInfo level, string fightScene)
        {
            yield return Go(level.PlanetScene, 2.5f);
            Dialogue.Finish();
            FightDoor door = null;
            foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (d.FightScene == fightScene) door = d;
            if (door == null) { Log($"{fightScene}: ERROR no door on the planet"); yield break; }
            bool wasDone = door.Done;
            Log($"{fightScene}: door unlocked {door.Unlocked}");
            door.gameObject.SetActive(true);
            door.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            var g = FindAnyObjectByType<Level.Gauntlet>();
            var player = FindAnyObjectByType<PlayerController2D>();
            Log($"{fightScene}: landed in {SceneManager.GetActiveScene().name}, director {g != null}, waves {g?.Waves.Length}, done before {wasDone}");
            var duel = FindAnyObjectByType<Combat.Rivals.RivalDuel>();
            if (g == null && duel != null && duel.Opponent is Combat.Bosses.VerdantBoss && player != null)
            {
                // A chapter 2 boss fought as a duel (the Royal Collector): intro, fight, win, back to the planet.
                player.Health.Invincible = true;
                yield return Advance(() => duel.Fighting, 25f);
                Boss foe = duel.Opponent;
                int max = foe.Health.Current;
                yield return new WaitForSecondsRealtime(6f);
                Log($"{fightScene}: duel vs {foe.DisplayName}: fighting {duel.Fighting}, HP {max} -> {foe.Health.Current} after 6s, move '{(foe as Combat.Bosses.VerdantBoss).Move}'");
                yield return Capture(fightScene + "_b_fight");
                foe.Health.ForceDamage(max / 2 + 1, Team.Player);
                yield return new WaitForSecondsRealtime(3f);
                Log($"{fightScene}: phase 2 {foe.Phase2} (True)");
                foe.Health.ForceDamage(999, Team.Player);
                yield return Advance(() => duel.Won, 30f);
                Log($"{fightScene}: duel won {duel.Won}, flag {StoryFlags.Has(level.Id + ":collector")} (True)");
                player.Health.Invincible = false;
                Level.Door2D.PendingSpawn = "after_collector";
                SceneLoader.Load(level.PlanetScene);
                yield return null;
                while (SceneLoader.Busy) yield return null;
                yield return new WaitForSecondsRealtime(2f);
                Dialogue.Finish();
                FightDoor backDoor = null;
                foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (d.FightScene == fightScene) backDoor = d;
                Log($"{fightScene}: back at {PlanetStage.Instance?.Player.transform.position}, door hidden {backDoor != null && !backDoor.gameObject.activeInHierarchy} (True)");
                yield return Capture(fightScene + "_e_back");
                yield break;
            }
            if (g == null || player == null)
            {
                // Rival duels and the Sunken Dojo are not gauntlets (the dojo has its own test): loading them is the check here.
                bool other = fightScene.StartsWith("Duel_") || fightScene == "SideQuest_SunkenDojo";
                Log(other ? $"{fightScene}: not a gauntlet, loaded OK" : $"{fightScene}: ERROR no gauntlet");
                yield break;
            }
            var combat = player.GetComponent<PlayerCombat>();
            player.Health.Invincible = true;
            yield return Advance(() => !Dialogue.Active, 10f);
            bool first = fightScene == "Fight_1-1_Hideout";
            if (first) yield return Capture(fightScene + "_a_start");

            for (int i = 0; i < g.Waves.Length; i++)
            {
                var gate = g.Waves[i];
                PlaceAt(player, gate.transform.position.x);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Advance(() => !Dialogue.Active, 10f);
                yield return new WaitForSecondsRealtime(1.2f);
                Log($"{fightScene}: wave {i + 1} '{gate.name}': gate {gate.State}, foes {gate.MobsLeft}, mobs held {Combat.Mobs.Mob.HoldAll} (False)");
                if (i == 0) yield return Capture(fightScene + "_b_wave1");
                if (first && i == 0)
                {
                    // A person with a sword must actually be able to hurt you.
                    Combat.Mobs.Duelist duelist = FindAnyObjectByType<Combat.Mobs.Duelist>();
                    if (duelist != null)
                    {
                        player.Health.Invincible = false;
                        player.Health.ResetHealth();
                        int before = player.Health.Current;
                        for (float t = 0f; t < 4f && player.Health.Current == before; t += 0.1f)
                        {
                            player.Teleport(new Vector3(duelist.transform.position.x - 1.4f, 0.05f, 0f), 1);
                            yield return new WaitForSecondsRealtime(0.1f);
                        }
                        Log($"{fightScene}: a duelist's sword hit the player: hearts {before} -> {player.Health.Current} (lower)");
                        player.Health.Invincible = true;
                        player.Health.ResetHealth();
                        // ...and you can hurt it with J.
                        int hp = duelist.Health.Current;
                        duelist.Stun(2f);
                        player.Teleport(new Vector3(duelist.transform.position.x - 1.3f, 0.05f, 0f), 1);
                        yield return new WaitForSecondsRealtime(0.2f);
                        combat.DevPerform(Skill.Rush);
                        yield return new WaitForSecondsRealtime(0.5f);
                        Log($"{fightScene}: J on a duelist: HP {hp} -> {duelist.Health.Current} (lower)");
                    }
                }
                for (float t = 0f; t < 12f && gate.State != Level.AmbushGate.GateState.Cleared; t += 0.4f)
                {
                    foreach (var m in FindObjectsByType<Combat.Mobs.Mob>(FindObjectsSortMode.None))
                        if (m.gameObject.activeInHierarchy && m != g.Champion && m.Health != null && !m.Health.IsDead) m.Health.ForceDamage(99, Team.Player);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                yield return new WaitForSecondsRealtime(1.2f);
                Log($"{fightScene}: wave {i + 1} after: gate {gate.State} (Cleared)");
            }

            PlaceAt(player, g.BossGate.transform.position.x);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Advance(() => g.Champion.gameObject.activeInHierarchy && !g.Busy && !Dialogue.Active, 20f);
            Log($"{fightScene}: champion {g.Champion.name} up {g.Champion.gameObject.activeInHierarchy}, HP {g.Champion.Health?.Current}, mobs held {Combat.Mobs.Mob.HoldAll} (False)");
            yield return Capture(fightScene + "_c_champion");
            if (g.ChampionShell != null)
            {
                g.Champion.Stun(3f);
                // Stand just off the armor's left edge (bigger champions have wider shells).
                var shellCol = g.ChampionShell.GetComponent<Collider2D>();
                float edge = shellCol != null ? shellCol.bounds.min.x : g.Champion.transform.position.x - 1.2f;
                player.Teleport(new Vector3(edge - 0.7f, 0.05f, 0f), 1);
                yield return new WaitForSecondsRealtime(0.3f);
                int hp = g.Champion.Health.Current;
                combat.DevPerform(Skill.Rush);
                yield return new WaitForSecondsRealtime(0.5f);
                Log($"{fightScene}: J on the armor: HP {hp} -> {g.Champion.Health.Current} (same), clanks {g.ShellClanks}; champ x {g.Champion.transform.position.x:F2}, shell edge {edge:F2}, player x {player.transform.position.x:F2}, stunned {g.Champion.Stunned}");
                g.Champion.Stun(3f);
                edge = shellCol != null ? shellCol.bounds.min.x : g.Champion.transform.position.x - 1.2f;
                player.Teleport(new Vector3(edge - 1.2f, 0.05f, 0f), 1);
                yield return new WaitForSecondsRealtime(0.3f);
                combat.DevPerform(Skill.Heavy);
                yield return new WaitForSecondsRealtime(0.7f);
                Log($"{fightScene}: L on the armor: cracked {g.ShellCracked} (True)");
            }
            g.Champion.Health.ForceDamage(999, Team.Player);
            yield return Advance(() => g.Won && !g.Busy, 20f);
            Log($"{fightScene}: won {g.Won}, flag {StoryFlags.Has(g.DoneFlag)}, exit open {g.ExitDoor != null && g.ExitDoor.gameObject.activeInHierarchy}, rank {g.Rank} (best {Level.Gauntlet.BestRank(g.DoneFlag)})");
            if (first) yield return Capture(fightScene + "_d_won");
            player.Health.Invincible = false;
            if (g.ExitDoor == null) yield break;
            g.ExitDoor.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Dialogue.Finish();
            FightDoor back = null;
            foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (d.FightScene == fightScene) back = d;
            var stage = PlanetStage.Instance;
            string quest = null;
            foreach (SideQuestInfo q in SideQuests.All) if (q.Scene == fightScene) quest = q.Id;
            if (quest == null)
                Log($"{fightScene}: back in {SceneManager.GetActiveScene().name} at {stage?.Player.transform.position}, door done {back?.Done} (True), door hidden {back != null && !back.gameObject.activeInHierarchy} (True)");
            else
            {
                SideQuestInfo info = SideQuests.Get(quest);
                Log($"{fightScene}: back in {SceneManager.GetActiveScene().name} at {stage?.Player.transform.position}, side quest {SideQuests.Status(quest)} (Completed), upgrade {PlayerUpgrades.Name(info.Reward)} {PlayerUpgrades.Has(info.Reward)} (True), door still open {back != null && back.gameObject.activeInHierarchy} (True)");
            }
            yield return Capture(fightScene + "_e_back");
            if (quest == SideQuests.IronDuel || quest == SideQuests.SkyGauntlet) yield return TestSideQuestRematch(level, fightScene, quest);
        }

        /// <summary>
        /// A side-quest gauntlet played a second time: it must be open again (a rematch), give no second reward, and
        /// the upgrade won the first time must work: Ember Knuckles' shockwave (Iron Duel), two stored bursts (Sky Gauntlet).
        /// </summary>
        private IEnumerator TestSideQuestRematch(LevelInfo level, string fightScene, string quest)
        {
            yield return Go(level.PlanetScene, 2.5f);
            Dialogue.Finish();
            FightDoor door = null;
            foreach (FightDoor d in FindObjectsByType<FightDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (d.FightScene == fightScene) door = d;
            if (door == null || !door.gameObject.activeInHierarchy) { Log($"{fightScene} rematch: ERROR the side-quest door is gone"); yield break; }
            door.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            var g = FindAnyObjectByType<Level.Gauntlet>();
            var player = FindAnyObjectByType<PlayerController2D>();
            if (g == null || player == null) { Log($"{fightScene} rematch: ERROR no gauntlet"); yield break; }
            var combat = player.GetComponent<PlayerCombat>();
            player.Health.Invincible = true;
            yield return Advance(() => !Dialogue.Active, 10f);
            Log($"{fightScene} rematch: open again {!g.Won && g.Waves[0].State != Level.AmbushGate.GateState.Cleared} (True)");
            foreach (var gate in g.Waves)
            {
                PlaceAt(player, gate.transform.position.x);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Advance(() => !Dialogue.Active, 10f);
                for (float t = 0f; t < 12f && gate.State != Level.AmbushGate.GateState.Cleared; t += 0.4f)
                {
                    foreach (var m in FindObjectsByType<Combat.Mobs.Mob>(FindObjectsSortMode.None))
                        if (m.gameObject.activeInHierarchy && m != g.Champion && m.Health != null && !m.Health.IsDead) m.Health.ForceDamage(99, Team.Player);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            PlaceAt(player, g.BossGate.transform.position.x);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Advance(() => g.Champion.gameObject.activeInHierarchy && !g.Busy && !Dialogue.Active, 20f);
            if (quest == SideQuests.IronDuel && g.ChampionShell != null)
            {
                g.Champion.Stun(3f);
                player.Teleport(new Vector3(g.Champion.transform.position.x - 2.4f, 0.05f, 0f), 1);
                yield return new WaitForSecondsRealtime(0.3f);
                int hp = g.Champion.Health.Current, waves = combat.EmberShockwaves;
                combat.DevPerform(Skill.Heavy);
                yield return new WaitForSecondsRealtime(0.7f);
                Log($"{fightScene} rematch: Ember Knuckles: L cracked the armor {g.ShellCracked} (True), shockwaves {waves} -> {combat.EmberShockwaves} (more), Marshal HP {hp} -> {g.Champion.Health.Current} (lower)");
            }
            if (quest == SideQuests.SkyGauntlet)
            {
                BloomGauge gauge = combat.Gauge;
                gauge.Add(999f);
                float full = gauge.Value;
                bool ready1 = gauge.Ready;
                gauge.SpendBurst();
                Log($"{fightScene} rematch: Golden Seed Core: gauge holds {full:0} (200), reserve after one burst {gauge.Value:0} (100), still ready {ready1 && gauge.Ready} (True)");
                gauge.SpendAll();
            }
            int coins = GameFlow.Instance.Data.coins;
            g.Champion.Health.ForceDamage(999, Team.Player);
            yield return Advance(() => g.Won && !g.Busy, 20f);
            Log($"{fightScene} rematch: won {g.Won}, quest still {SideQuests.Status(quest)} (Completed), exit open {g.ExitDoor != null && g.ExitDoor.gameObject.activeInHierarchy} (True)");
            player.Health.Invincible = false;
            if (g.ExitDoor == null) yield break;
            g.ExitDoor.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Dialogue.Finish();
            Log($"{fightScene} rematch: back in {SceneManager.GetActiveScene().name} at {PlanetStage.Instance?.Player.transform.position}");
        }

        private static class GauntletScenes { public const string IronDuel = "SideQuest_IronDuel", SkyGauntlet = "SideQuest_SkyGauntlet"; }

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
            {
                var rs = boss.GetComponentsInChildren<Renderer>(false);
                Bounds bb = rs.Length > 0 ? rs[0].bounds : new Bounds(boss.transform.position, Vector3.zero);
                foreach (var r in rs) bb.Encapsulate(r.bounds);
                Camera c = Camera.main;
                Vector3 vp = c != null ? c.WorldToViewportPoint(bb.center) : Vector3.zero;
                Log($"{level.Id} arena: boss at {boss.transform.position}, renderers {rs.Length}, bounds {bb.center} size {bb.size}, viewport {vp}");
            }
            yield return new WaitForSecondsRealtime(7f);
            yield return Capture($"{level.Id}_f_fight");
            Log($"{level.Id} arena: boss HP {boss.Health.Current} after the bot's reflects ({reflects})");

            // (A stunned boss takes extra damage: divide by its multiplier so this lands just past half health.)
            boss.Health.ForceDamage(Mathf.Max(1, Mathf.FloorToInt((boss.Health.Current - boss.Health.Max / 2 + 1) / Mathf.Max(0.1f, boss.Health.DamageMultiplier))), Team.Player);
            Log($"{level.Id} arena: phase 2 {boss.Phase2}, HP {boss.Health.Current}");
            yield return new WaitForSecondsRealtime(9f);
            yield return Capture($"{level.Id}_g_phase2");

            boss.Health.ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(6f);
            Log($"{level.Id} arena: won {manager.Won}, cleared {GameFlow.Instance.IsCleared(level.Id)}, moves [{string.Join(", ", GameFlow.Instance.Data.unlockedMoves)}]");
            yield return Capture($"{level.Id}_h_win");

            // The healed planet: the Botanist's footsteps bloom (BloomTrail).
            if (GameFlow.Instance.IsCleared(level.Id) && !level.IsFinale)
            {
                Dialogue.Stop();
                yield return Go(level.PlanetScene, 2.5f);
                Dialogue.Stop();
                var stage = PlanetStage.Instance;
                if (stage != null && stage.Player != null)
                {
                    Vector3 p0 = stage.Player.transform.position;
                    Vector3 fwd = stage.Player.transform.forward;
                    for (int k = 1; k <= 6; k++)
                    {
                        stage.Player.Teleport(p0 + fwd * (k * 0.9f) + Vector3.up * 0.1f, stage.Player.transform.eulerAngles.y);
                        yield return new WaitForSecondsRealtime(0.35f);
                    }
                    yield return new WaitForSecondsRealtime(0.5f);
                    int blooms = 0;
                    foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "Bloom" && t.gameObject.activeInHierarchy) blooms++;
                    Log($"{level.Id} healed planet: bloom trail flowers {blooms} (>0)");
                    yield return Capture($"{level.Id}_i_bloomtrail");
                }
            }
        }

        // ---------------- Phase 1: the moves, mobs and HUD in the test room ----------------

        /// <summary>The Bloom Station shop: the screen, buying, and every effect in a real fight. Puts everything back after.</summary>
        private IEnumerator TestShop()
        {
            GameFlow flow = GameFlow.Instance;
            var station = FindAnyObjectByType<Galaxy.UpgradeStation>();
            if (station == null) { Log("shop: ERROR no Bloom Station on the galaxy map"); yield break; }
            int coinsBefore = flow.Data.coins;
            flow.Data.coins = 12;
            station.Open(1);
            yield return new WaitForSecondsRealtime(0.6f);
            Log($"shop: open {Hud.MenuOpen}, items {Shop.All.Length}");
            yield return Capture("03_shop_poor");
            Hud.CloseMenu();

            flow.Data.coins = 400;
            int[] buy = { 0, 1, 2, 3, 4, 5, 5, 6, 8 };   // Heart, Sap, Thorn, Sprout, Bark, Nectar x2, Revive, Sunset blade.
            foreach (int i in buy) { station.Pick(i); yield return null; }
            Hud.CloseMenu();
            station.Open(9);
            yield return new WaitForSecondsRealtime(0.6f);
            Log($"shop: bought: hearts {flow.MaxHearts} (6), sap {Shop.Has(Shop.SunriseSap)}, thorn {Shop.Has(Shop.ThornSeeds)}, sprout {Shop.Has(Shop.QuickSprout)}, " +
                $"bark {Shop.Has(Shop.IronBark)}, nectar {Shop.Count(Shop.Nectar)} (2), revive {Shop.Count(Shop.Revive)} (1), blade {Shop.EquippedBlade}, coins left {flow.Data.coins} (135)");
            station.Pick(5); station.Pick(5); yield return null;   // Nectar is capped at 3.
            Log($"shop: nectar cap: {Shop.Count(Shop.Nectar)} (3), sold out {Shop.SoldOut(Shop.Get(Shop.Nectar))}");
            yield return Capture("04_shop_bought");
            Hud.CloseMenu();
            flow.InputLocked = false;

            // In a fight.
            yield return Go("TestRoom_Phase1", 2.5f);
            var player = FindAnyObjectByType<PlayerController2D>();
            var combat = player.GetComponent<PlayerCombat>();
            var perks = player.GetComponent<ShopPerks>();
            Renderer blade = null;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r.name == BladeSkin.BladeName) blade = r;
            Log($"shop fight: perks {perks != null}, gauge at start {combat.Gauge.Value:0} (50), K cooldown {combat.CooldownLength(Skill.KiBlast):0.00} (0.84), " +
                $"i-frames {player.Health.InvulnerableSeconds:0.00}, blade material {blade?.sharedMaterial?.name}");
            player.Health.ForceDamage(3, Team.Enemy);
            int hurt = player.Health.Current;
            bool drank = perks != null && perks.DrinkNectar();
            Log($"shop fight: nectar: drank {drank}, hearts {hurt} -> {player.Health.Current} (+2), nectar left {Shop.Count(Shop.Nectar)} (2)");
            bool died = false;
            player.Health.Died += () => died = true;
            player.Health.ForceDamage(99, Team.Enemy);
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"shop fight: revive: knocked out {died} (False), hearts {player.Health.Current} (3), revive left {Shop.Count(Shop.Revive)} (0)");
            yield return Capture("05_shop_revive");
            player.Health.ForceDamage(99, Team.Enemy);
            yield return new WaitForSecondsRealtime(0.2f);
            Log($"shop fight: no seeds left: knocked out {died} (True)");

            // Put everything back so the rest of the tour plays without upgrades.
            flow.Data.heartUpgrades = 0;
            flow.Data.shopOwned.Clear();
            flow.Data.nectars = 0;
            flow.Data.reviveSeeds = 0;
            flow.Data.bladeSkin = "";
            flow.Data.coins = coinsBefore;
            flow.Save();
            yield return Go(Levels.GalaxyScene, 2f);
            Dialogue.Finish();
        }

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
            // K is a skill: a second press during the cooldown does nothing.
            float kLeft = PlayerSkills.CooldownLeft(Skill.KiBlast);
            int shotsBefore = CountShots();
            combat.DevPerform(Skill.KiBlast, ignoreCooldown: false);
            yield return null;
            Log($"test room: K cooldown {kLeft:0.0}s of {PlayerSkills.CooldownLength(Skill.KiBlast):0.0}s, second K during it fired {CountShots() > shotsBefore} (should be False)");
            yield return Capture("tr_c_cooldown");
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

            // ; : the ultimate. Hits far away, then goes on a long cooldown.
            yield return new WaitForSecondsRealtime(1.6f);   // (Let the dummy refill.)
            PlaceAt(player, plain.transform.position.x - 6f);   // Too far for J, inside the blast.
            yield return new WaitForSecondsRealtime(0.3f);
            hp = plain.Health.Current;
            float lLeft = PlayerSkills.CooldownLeft(Skill.Heavy);
            combat.DevPerform(Skill.Ultimate, ignoreCooldown: false);
            yield return new WaitForSecondsRealtime(0.25f);
            Log($"test room: ; ultimate: winding up {combat.UsingUltimate}, player invincible {player.Health.Invincible}, rooted {player.Rooted}");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Capture("tr_f_ultimate");
            yield return new WaitForSecondsRealtime(0.5f);
            float uLeft = PlayerSkills.CooldownLeft(Skill.Ultimate);
            combat.DevPerform(Skill.Ultimate, ignoreCooldown: false);
            yield return null;
            Log($"test room: ; ultimate hit the dummy from 6 away: HP {hp} -> {plain.Health.Current}, cooldown {uLeft:0}s of {PlayerSkills.CooldownLength(Skill.Ultimate):0}s, " +
                $"again right away {combat.UsingUltimate} (should be False), rooted after {player.Rooted}; L cooldown length {PlayerSkills.CooldownLength(Skill.Heavy):0.0}s (left {lLeft:0.0})");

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

            yield return TestSunkenDojo(player);
        }

        /// <summary>The Sunken Dojo side quest, end to end: boulder, door, hermit, fight, a loss, the win, reward, way back.</summary>
        private IEnumerator TestSunkenDojo(PlayerController2D coursePlayer)
        {
            Level.Smashable boulder = null;
            foreach (var s in FindObjectsByType<Level.Smashable>()) if (s.name.StartsWith("Mossy")) boulder = s;
            if (boulder == null) { Log("dojo: MISSING the mossy boulder!"); yield break; }
            boulder.GetComponent<Health>().ForceDamage(99, Team.Player);
            yield return new WaitForSecondsRealtime(0.5f);
            var door = FindAnyObjectByType<Level.Door2D>();
            Log($"dojo: boulder broken {boulder.IsBroken}, door showing {door != null && door.gameObject.activeInHierarchy}, quest {SideQuests.Status(SideQuests.SunkenDojo)}");
            if (door == null) yield break;
            PlaceAt(coursePlayer, door.transform.position.x);
            yield return new WaitForSecondsRealtime(0.3f);
            door.Enter();
            yield return new WaitForSecondsRealtime(2.5f);

            var room = FindAnyObjectByType<Level.SideQuestRoom>();
            var player = FindAnyObjectByType<PlayerController2D>();
            var hermit = FindAnyObjectByType<Level.QuestNpc2D>();
            var gate = FindAnyObjectByType<Level.BossArenaGate>();
            var phantom = FindAnyObjectByType<Combat.Bosses.MirePhantom>();
            if (room == null || player == null || hermit == null || gate == null || phantom == null) { Log("dojo: MISSING a piece of the dojo!"); yield break; }
            player.Health.Invincible = true;
            Log($"dojo: arrived at x {player.transform.position.x:0.0} (spawn -18.5), objective '{Hud.CurrentObjective}', gate armed {gate.Armed}");
            yield return Capture("dq_a_arrive");

            // Walking into the arena before talking: nothing happens.
            PlaceAt(player, gate.transform.position.x);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"dojo: arena before the quest: gate {gate.State} (should be Waiting)");

            // Talk to the hermit.
            PlaceAt(player, hermit.transform.position.x - 0.5f);
            yield return new WaitForSecondsRealtime(0.4f);
            hermit.Talk();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("dq_b_hermit");
            Dialogue.Finish();
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"dojo: after hermit: quest {SideQuests.Status(SideQuests.SunkenDojo)}, gate armed {gate.Armed}, objective '{Hud.CurrentObjective}'");

            // Fight, phase 1.
            PlaceAt(player, gate.transform.position.x);
            yield return new WaitForSecondsRealtime(4f);
            int bubbles = FindObjectsByType<Projectile>().Length;
            Log($"dojo: fight: gate {gate.State}, phantom HP {phantom.Health.Current}/{phantom.Health.Max}, bubbles in the air {bubbles}");
            yield return Capture("dq_c_phase1");
            yield return new WaitForSecondsRealtime(3f);

            // Phase 2: clones.
            phantom.Health.ForceDamage(phantom.Health.Max / 2 + 1, Team.Player);
            int clonesSeen = 0;
            for (float t = 0f; t < 4f; t += 0.1f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                clonesSeen = Mathf.Max(clonesSeen, FindObjectsByType<Combat.Bosses.PhantomClone>().Length);
                if (clonesSeen == 2 && t > 1.2f) break;
            }
            Log($"dojo: phase 2 {phantom.Phase2}, clones seen {clonesSeen}");
            yield return Capture("dq_d_clones");
            var clones = FindObjectsByType<Combat.Bosses.PhantomClone>();
            if (clones.Length > 0)
            {
                clones[0].Health.ForceDamage(1, Team.Player);
                yield return new WaitForSecondsRealtime(0.3f);
                Log($"dojo: hit a clone: popped {!clones[0].Alive}, phantom HP still {phantom.Health.Current}");
            }

            // Lose: the fight resets and the player stands outside the gate.
            player.Health.Invincible = false;
            player.Health.ForceDamage(99, Team.Enemy);
            yield return new WaitForSecondsRealtime(3.5f);
            Log($"dojo: after a loss: player x {player.transform.position.x:0.0} (respawn -13.5), HP {player.Health.Current}/{player.Health.Max}, " +
                $"gate {gate.State}, phantom HP {phantom.Health.Current}/{phantom.Health.Max}, phase 2 {phantom.Phase2}, losses {room.Losses}");
            player.Health.Invincible = true;

            // Retry and win.
            PlaceAt(player, gate.transform.position.x);
            yield return new WaitForSecondsRealtime(2f);
            Log($"dojo: retry: gate {gate.State}");
            phantom.Health.ForceDamage(999, Team.Player);
            yield return new WaitForSecondsRealtime(1.2f);
            var orb = FindAnyObjectByType<Level.UpgradeOrb>();
            Log($"dojo: win: quest {SideQuests.Status(SideQuests.SunkenDojo)}, twin-petal {PlayerUpgrades.HasTwinPetalCharge}, gate {gate.State}, " +
                $"orb out {orb != null}, coins on the floor {FindObjectsByType<Level.Coin2D>().Length}");
            yield return Capture("dq_e_win");
            yield return new WaitForSecondsRealtime(3f);
            Log($"dojo: orb collected {orb != null && orb.Collected}, charge rate {player.GetComponent<PlayerCombat>().ChargeRate:0} per second (base 40)");
            yield return Capture("dq_f_reward");

            hermit.Talk();
            yield return new WaitForSecondsRealtime(0.3f);
            Dialogue.Finish();
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"dojo: hermit thanked {StoryFlags.Has(SideQuests.SunkenDojo + ":thanked")}, objective '{Hud.CurrentObjective}'");

            // Back out to the course.
            Level.Door2D exitDoor = null;
            foreach (var d in FindObjectsByType<Level.Door2D>()) exitDoor = d;
            PlaceAt(player, exitDoor.transform.position.x);
            yield return new WaitForSecondsRealtime(0.3f);
            exitDoor.Enter();
            yield return new WaitForSecondsRealtime(2.5f);
            var back = FindAnyObjectByType<PlayerController2D>();
            Log($"dojo: back in {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} at x {back?.transform.position.x:0.0} (door at 12), " +
                $"boulder stays broken {FindAnyObjectByType<Level.Door2D>() != null}");
            yield return Capture("dq_g_back");
        }

        // ---------------- The cold open: no attacks, a scripted loss, Corvus, training, two real fights ----------------

        private IEnumerator TestColdOpen()
        {
            Galaxy.PlanetNode node = null;
            foreach (var p in FindObjectsByType<Galaxy.PlanetNode>()) if (p.LevelId == "1-1") node = p;
            if (node == null) { Log("cold open: NO 1-1 planet on the galaxy map!"); yield break; }
            node.Interact(null);   // Land on Glimmermarsh the normal way.
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            var co = FindAnyObjectByType<Level.ColdOpen>();
            var player = FindAnyObjectByType<PlayerController2D>();
            Log($"cold open: landed in {SceneManager.GetActiveScene().name} (wanted {Levels.ColdOpenScene}), director {co != null}, " +
                $"J {PlayerSkills.Has(Skill.Rush)}, K {PlayerSkills.Has(Skill.KiBlast)} (both should be False)");
            if (co == null || player == null) yield break;
            yield return Capture("co_a_land");
            yield return Advance(() => !Dialogue.Active, 4f);

            // 2. The ambush: walk in, and DON'T fight (can't). The loss must come by itself, quickly.
            PlaceAt(player, 12f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("co_b_mudjaw");
            yield return Advance(() => co.AmbushSeconds > 0f, 6f);
            float fightStart = Time.time;
            Log($"cold open: ambush: phase {co.Current}, gate {FindGate("Ambush")?.State}, brute unbeatable {co.AmbushBrute.Unbeatable}, invincible {co.AmbushBrute.Health.Invincible}");
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("co_c_fight");
            while (co.Current == Level.ColdOpen.Phase.Ambush && Time.time - fightStart < 30f) yield return null;
            Log($"cold open: knocked out after {Time.time - fightStart:0.0}s of fighting (should be 20 at most), phase {co.Current}, " +
                $"brute enraged {co.AmbushBrute.Enraged}, brute HP {co.AmbushBrute.Health.Current}/{co.AmbushBrute.Health.Max}");

            // 3. The rescue.
            yield return Advance(() => Dialogue.Active, 5f);
            Dialogue.Finish();   // "...That's enough."
            yield return Advance(() => Dialogue.Active, 3f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("co_d_rescue");
            yield return Advance(() => co.MudjawLaunched, 12f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("co_d2_launch");
            Log($"cold open: Corvus knocked Mudjaw flying {co.MudjawLaunched}");
            yield return Advance(() => Hud.PointerCaption == "Your hearts", 15f);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("co_e0_hearts");
            Log($"cold open: HUD tour arrow '{Hud.PointerCaption}' (Your hearts)");
            yield return Advance(() => Hud.PointerCaption == "Your moves", 8f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("co_e0_moves");
            yield return Advance(() => co.Demoing, 10f);
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Capture("co_e1_demo");
            Log($"cold open: Corvus demonstrating J {co.Demoing}, J usable during the demo {PlayerSkills.Has(Skill.Rush)} (False)");
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.LessonRush && !co.Busy, 20f);
            Log($"cold open: training: player x {player.transform.position.x:0.0} (clearing 36), HP {player.Health.Current}/{player.Health.Max}, " +
                $"flags met {StoryFlags.Has(StoryFlags.CorvusMet)}, J {PlayerSkills.Has(Skill.Rush)}, K {PlayerSkills.Has(Skill.KiBlast)} (J only)");
            yield return Capture("co_e_clearing");

            // 4a. J on the dummy.
            PlaceAt(player, 41f);
            for (int i = 0; i < Level.ColdOpen.DummyHitsNeeded; i++) { co.Dummy.ForceDamage(1, Team.Player); yield return new WaitForSecondsRealtime(0.15f); }
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.LessonReflect, 8f);
            Log($"cold open: dummy hits {co.DummyHits}, phase {co.Current}");

            // 4b. Reflect a bubble (the bot hits close bubbles back).
            reflects = 0;
            PlaceAt(player, 46f);
            float waited = 0f;
            while (!co.Reflected && waited < 12f) { waited += 0.2f; yield return new WaitForSecondsRealtime(0.2f); }
            yield return Capture("co_f_reflect");
            Log($"cold open: reflected a frog bubble {co.Reflected} (after {waited:0.0}s)");
            if (!co.Reflected) co.LessonFrog.Health.ForceDamage(99, Team.Player);

            // 4c. Shift: Corvus shows it, then three flash-steps.
            var combat = player.GetComponent<PlayerCombat>();
            yield return Advance(() => co.Demoing, 15f);
            yield return new WaitForSecondsRealtime(0.55f);
            yield return Capture("co_f1_dashdemo");
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.LessonDash && !co.Busy, 15f);
            Log($"cold open: lesson dash: Shift {PlayerSkills.Has(Skill.Dash)}, K {PlayerSkills.Has(Skill.KiBlast)} (True, False)");
            for (int i = 0; i < Level.ColdOpen.DashesNeeded; i++) { player.DevDash(); yield return new WaitForSecondsRealtime(0.5f); }

            // 4d. Bloom Energy: the arrow at the bar, Corvus's aura, then hold I.
            yield return Advance(() => Hud.PointerCaption == "Bloom Energy", 10f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("co_f2_gauge");
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.LessonCharge && !co.Busy, 15f);
            Log($"cold open: dashes {co.Dashes}/{Level.ColdOpen.DashesNeeded}; lesson charge: gauge {combat.Gauge.Value:0}, can charge {PlayerSkills.CanCharge}, burst {PlayerSkills.Has(Skill.Burst)} (True, False)");
            StartCoroutine(combat.DevCharge(1.2f));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("co_f3_charge");
            yield return new WaitForSecondsRealtime(0.8f);
            Log($"cold open: after holding I: gauge {combat.Gauge.Value:0} (25+)");

            // 4e. K on the seed pods: REAL seed shots this time (they used to clank off).
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.LessonShot && !co.Busy, 15f);
            Log($"cold open: lesson K: J {PlayerSkills.Has(Skill.Rush)}, K {PlayerSkills.Has(Skill.KiBlast)}, pods {co.PodsLeft}, arrow '{Hud.PointerCaption}'");
            player.Teleport(new Vector3(51f, 0.05f, 0f), 1);
            yield return new WaitForSecondsRealtime(0.3f);
            int shots = 0;
            for (float t = 0f; t < 12f && co.PodsLeft > 0; t += 0.3f)
            {
                if (PlayerSkills.CooldownLeft(Skill.KiBlast) <= 0f) { combat.DevPerform(Skill.KiBlast, ignoreCooldown: false); shots++; }
                if (shots == 1 && t < 0.35f) { yield return new WaitForSecondsRealtime(0.15f); yield return Capture("co_g_pods"); }
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Log($"cold open: {shots} seed shots burst the pods: left {co.PodsLeft} (should be 0)");
            foreach (Health pod in co.SeedPods) if (!pod.IsDead) { pod.ForceDamage(99, Team.Player); yield return new WaitForSecondsRealtime(0.2f); }
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.Waves && !co.Busy, 10f);
            Log($"cold open: pods left {co.PodsLeft}, phase {co.Current}, wave gate armed {co.WaveGate.Armed}");

            // 5a. The critters.
            player.Health.Invincible = true;
            PlaceAt(player, 70f);
            yield return new WaitForSecondsRealtime(1.6f);
            Log($"cold open: waves: gate {co.WaveGate.State}, mobs left {co.WaveGate.MobsLeft}");
            yield return Capture("co_h_waves");
            foreach (var m in FindObjectsByType<Combat.Mobs.Mob>())
                if (m.gameObject.activeInHierarchy && !(m is Combat.Mobs.BogBrute)) { m.Health.ForceDamage(99, Team.Player); yield return new WaitForSecondsRealtime(0.2f); }
            yield return new WaitForSecondsRealtime(2.5f);
            Log($"cold open: waves: gate {co.WaveGate.State} (should be Cleared), phase {co.Current}, rematch armed {co.RematchGate.Armed}");

            // 5b. Rematch: lose once (it resets), then win.
            PlaceAt(player, 86f);
            yield return Advance(() => co.RematchBrute.gameObject.activeInHierarchy && !co.Busy, 6f);
            yield return Capture("co_i_rematch");
            if (co.RematchBrute.Health == null) { Log("cold open: ERROR the rematch never started"); yield break; }
            Log($"cold open: rematch: gate {co.RematchGate.State}, Mudjaw HP {co.RematchBrute.Health.Current}/{co.RematchBrute.Health.Max}, beatable {!co.RematchBrute.Health.Invincible}");
            player.Health.Invincible = false;
            player.Health.ForceDamage(99, Team.Enemy);
            yield return new WaitForSecondsRealtime(3f);
            Log($"cold open: after a loss: player x {player.transform.position.x:0.0} (76.5), HP {player.Health.Current}/{player.Health.Max}, " +
                $"gate {co.RematchGate.State}, Mudjaw active {co.RematchBrute.gameObject.activeSelf}");
            player.Health.Invincible = true;
            PlaceAt(player, 86f);
            yield return Advance(() => co.RematchBrute.gameObject.activeInHierarchy && !co.Busy, 6f);
            co.RematchBrute.Health.ForceDamage(99, Team.Player);
            yield return Advance(() => co.Current == Level.ColdOpen.Phase.Done, 12f);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"cold open: done: training saved {StoryFlags.Has(StoryFlags.TrainingDone)}, moves [{string.Join(", ", GameFlow.Instance.Data.unlockedMoves)}], " +
                $"door open {co.ExitDoor != null && co.ExitDoor.gameObject.activeInHierarchy}, feather out {co.Feather.activeSelf}");
            yield return Capture("co_j_farewell");
            PlaceAt(player, co.Feather.transform.position.x);
            yield return new WaitForSecondsRealtime(0.5f);
            Log($"cold open: feather seen {StoryFlags.Has(StoryFlags.FeatherSeen)}");
            player.Health.Invincible = false;

            co.ExitDoor.Enter();
            yield return null;
            while (SceneLoader.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            Log($"cold open: door -> {SceneManager.GetActiveScene().name}");
        }

        private static int CountShots()
        {
            int n = 0;
            foreach (Projectile p in FindObjectsByType<Projectile>()) if (p.name.StartsWith("Seed Shot")) n++;
            return n;
        }

        private static Level.AmbushGate FindGate(string nameStart)
        {
            foreach (var g in FindObjectsByType<Level.AmbushGate>()) if (g.name.StartsWith(nameStart)) return g;
            return null;
        }

        /// <summary>Clicks through any dialogue until the condition holds (or time runs out).</summary>
        private static IEnumerator Advance(Func<bool> until, float timeout)
        {
            for (float t = 0f; t < timeout && !until(); t += 0.15f)
            {
                if (Dialogue.Active) Dialogue.Finish();
                yield return new WaitForSecondsRealtime(0.15f);
            }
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
            // End of frame only comes when something is drawn: never in a batch-mode editor, nor in a hidden or covered
            // editor window. Give up on the picture after 2 s rather than stall the whole tour.
            bool shot = false;
            StartCoroutine(ShotAtEndOfFrame(name, () => shot = true));
            for (float t = 0f; !shot && t < 2f; t += Time.unscaledDeltaTime) yield return null;
            Log(shot ? $"shot {name}, fps ~{1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}" : $"shot {name} skipped (nothing is being drawn)");
        }

        private IEnumerator ShotAtEndOfFrame(string name, Action done)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{name}.png"));
            done();
        }
    }
}
