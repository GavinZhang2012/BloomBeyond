using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds every scene of the game from code and puts them in the build list in play order:
    /// Title, Galaxy Map, the four planets, the four boss arenas, the Ending.
    /// Missing scenes are built automatically the first time the editor opens the project.
    /// Menu: Bloom Beyond > ...   Batch: -executeMethod BloomBeyond.EditorTools.GameBuilder.BuildMissingBatch
    ///                                  (or RebuildBatch, optionally with "-bbonly Planet_1-2_Cinder4").
    /// </summary>
    [InitializeOnLoad]
    public static class GameBuilder
    {
        private struct Entry
        {
            public string Path;
            public Action Build;
            public Entry(string path, Action build) { Path = path; Build = build; }
            public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
        }

        private static Entry G(GauntletBuilder.Spec s) => new Entry(s.Path, () => GauntletBuilder.Build(s));

        private static readonly Entry[] Scenes =
        {
            new Entry(MenuScenes.TitlePath, MenuScenes.BuildTitle),
            new Entry(MenuScenes.GalaxyPath, MenuScenes.BuildGalaxy),
            new Entry(ColdOpenBuilder.ScenePath, ColdOpenBuilder.Build),   // First landing on 1-1: ambush, Corvus, training.
            new Entry(PlanetBuilders.Path11, PlanetBuilders.BuildGlimmermarsh),
            new Entry(PlanetBuilders.Path12, PlanetBuilders.BuildCinder4),
            new Entry(EmberPassBuilder.ScenePath, EmberPassBuilder.Build),   // Cinder-4's mid-level fight (past the Scorch Pit).
            // Story fights (Gauntlets) entered from the planets through fight doors.
            G(GauntletBuilder.Hideout), G(GauntletBuilder.ScorchCamp),
            G(GauntletBuilder.Belfry), G(GauntletBuilder.Gallery), G(GauntletBuilder.Overture),
            G(GauntletBuilder.Barracks), G(GauntletBuilder.Echoes), G(GauntletBuilder.Vanguard),
            new Entry(RivalArenas.PathBrakka, RivalArenas.BuildBrakka),     // Rival duels (doors on Cinder-4 and Whisper-Ring).
            new Entry(RivalArenas.PathZephyra, RivalArenas.BuildZephyra),
            new Entry(RivalArenas.PathKestrel, RivalArenas.BuildKestrel),
            new Entry(PlanetBuilders.Path13, PlanetBuilders.BuildWhisperRing),
            new Entry(PlanetBuilders.PathF, PlanetBuilders.BuildHollowCore),
            new Entry(ArenaBuilder.ScenePath, ArenaBuilder.Build),
            new Entry(BossArenas.Path12, BossArenas.BuildMagmaBeetle),
            new Entry(BossArenas.Path13, BossArenas.BuildStormCrow),
            new Entry(BossArenas.PathF, BossArenas.BuildHollowWarden),
            new Entry(MenuScenes.EndingPath, MenuScenes.BuildEnding),
            new Entry(SunkenDojoBuilder.ScenePath, SunkenDojoBuilder.Build),   // Side quest (Glimmermarsh).
            G(GauntletBuilder.IronDuel), G(GauntletBuilder.SkyGauntlet),        // Side quests (Cinder-4, Whisper-Ring).
            // ---- Chapter 2: the Verdant Reach (through the warp gate once the Hollow Core is cleared) ----
            new Entry(MenuScenes.Galaxy2Path, MenuScenes.BuildGalaxy2),
            new Entry(Chapter2Planets.Path21, Chapter2Planets.BuildCoralume),
            new Entry(Chapter2Planets.Path22, Chapter2Planets.BuildFrostveil),
            new Entry(Chapter2Planets.Path23, Chapter2Planets.BuildClockwood),
            new Entry(Chapter2Planets.Path2F, Chapter2Planets.BuildWitheredCrown),
            G(Chapter2Fights.Grotto), G(Chapter2Fights.Den), G(Chapter2Fights.Gearworks), G(Chapter2Fights.ThornGuard),
            G(Chapter2Fights.Toll), G(Chapter2Fights.IceMine), G(Chapter2Fights.Barracks), G(Chapter2Fights.Siege),
            G(Chapter2Fights.Briar), G(Chapter2Fights.Heartwood),
            new Entry(Chapter2Duels.PathCollector, Chapter2Duels.BuildRoyalCollector),   // King Grogg returns (Frostveil's west floe).
            G(Chapter2Fights.TideTrial), G(Chapter2Fights.AuroraTrial), G(Chapter2Fights.MainspringTrial),   // Chapter 2 side quests.
            new Entry(Chapter2Arenas.Path21, Chapter2Arenas.BuildClawdette),
            new Entry(Chapter2Arenas.Path22, Chapter2Arenas.BuildRimefang),
            new Entry(Chapter2Arenas.Path23, Chapter2Arenas.BuildTickTock),
            new Entry(Chapter2Arenas.Path2F, Chapter2Arenas.BuildWiltKing),
            new Entry(MenuScenes.Ending2Path, MenuScenes.BuildEnding2),
            new Entry(TestRoomBuilder.ScenePath, TestRoomBuilder.Build),   // Dev sandbox (last, so the game never starts there).
        };

        private const string SessionKey = "BloomBeyond.AutoBuildChecked";

        static GameBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += CheckScenes;
            // Recompiles often land while the game is playing; check again once back in edit mode.
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CheckScenes; };
        }

        private static void CheckScenes()
        {
            {
                // Checked once per editor session AND again whenever the builder code changes (the key carries its newest edit time).
                System.DateTime newestCode = NewestBuilderCode();
                string key = SessionKey + newestCode.Ticks;
                if (SessionState.GetBool(key, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool(key, true);
                if (MissingCount() > 0) Build(false, null);
                // Scenes are only regenerated on request, so after the level code changes the old scenes would stay as they were.
                if (OldestScene() < newestCode &&
                    EditorUtility.DisplayDialog("Bloom Beyond: levels changed",
                        "The level-building code is newer than the saved scenes, so the game still shows the OLD levels.\n\n" +
                        "Rebuild every scene now? (Hand edits made directly in the scenes will be lost.)", "Rebuild now", "Later"))
                    Build(true, null);
                else SyncBuildSettings();
            }
        }

        private static System.DateTime NewestBuilderCode()
        {
            var newest = System.DateTime.MinValue;
            foreach (string f in Directory.GetFiles(Kit.Root + "/Editor", "*.cs"))
            {
                System.DateTime t = File.GetLastWriteTime(f);
                if (t > newest) newest = t;
            }
            return newest;
        }

        private static System.DateTime OldestScene()
        {
            var oldest = System.DateTime.MaxValue;
            foreach (Entry e in Scenes)
                if (File.Exists(e.Path)) { System.DateTime t = File.GetLastWriteTime(e.Path); if (t < oldest) oldest = t; }
            return oldest;
        }

        private static int MissingCount()
        {
            int n = 0;
            foreach (Entry e in Scenes) if (!File.Exists(e.Path)) n++;
            return n;
        }

        // =====================================================================
        // Menu
        // =====================================================================

        [MenuItem("Bloom Beyond/Build Entire Game (missing scenes)", priority = 0)]
        private static void BuildMissingMenu() => Build(false, null);

        [MenuItem("Bloom Beyond/Rebuild Entire Game", priority = 1)]
        private static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild every scene?", "All Bloom Beyond scenes are rebuilt from code. Hand edits to them will be lost.", "Rebuild", "Cancel"))
                Build(true, null);
        }

        [MenuItem("Bloom Beyond/Open Title Scene", priority = 20)]
        private static void OpenTitle()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MenuScenes.TitlePath);
        }

        /// <summary>Opens the Phase 1 test room (building it first if it doesn't exist). Then press Play.</summary>
        [MenuItem("Bloom Beyond/Open Test Room (all moves)", priority = 21)]
        private static void OpenTestRoom()
        {
            if (!File.Exists(TestRoomBuilder.ScenePath) && !Build(false, "TestRoom_Phase1")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TestRoomBuilder.ScenePath);
        }

        [MenuItem("Bloom Beyond/Rebuild One Scene/Test Room", priority = 41)] private static void R11() => Build(true, "TestRoom_Phase1");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Side Quest: Sunken Dojo", priority = 42)] private static void R12() => Build(true, "SideQuest_SunkenDojo");

        /// <summary>Opens the Sunken Dojo side quest (building it first if needed). Then press Play.</summary>
        [MenuItem("Bloom Beyond/Open Side Quest: Sunken Dojo", priority = 22)]
        private static void OpenSunkenDojo()
        {
            if (!File.Exists(SunkenDojoBuilder.ScenePath) && !Build(false, "SideQuest_SunkenDojo")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SunkenDojoBuilder.ScenePath);
        }

        [MenuItem("Bloom Beyond/Rebuild One Scene/Story: 1-1 Cold Open", priority = 43)] private static void R13() => Build(true, "Story_1-1_ColdOpen");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Fight: 1-2 Ember Pass", priority = 44)] private static void R14() => Build(true, "Fight_1-2_EmberPass");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Planet: 1-2 Cinder-4 (Scorch Pit)", priority = 45)] private static void R15() => Build(true, "Planet_1-2_Cinder4");

        /// <summary>Opens Cinder-4's Ember Pass fight (building it first if needed). Then press Play.</summary>
        [MenuItem("Bloom Beyond/Open Fight: 1-2 Ember Pass", priority = 24)]
        private static void OpenEmberPass()
        {
            if (!File.Exists(EmberPassBuilder.ScenePath) && !Build(false, "Fight_1-2_EmberPass")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(EmberPassBuilder.ScenePath);
        }

        /// <summary>Opens the cold open (building it first if needed). Then press Play.</summary>
        [MenuItem("Bloom Beyond/Open Story: 1-1 Cold Open", priority = 23)]
        private static void OpenColdOpen()
        {
            if (!File.Exists(ColdOpenBuilder.ScenePath) && !Build(false, "Story_1-1_ColdOpen")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ColdOpenBuilder.ScenePath);
        }

        [MenuItem("Bloom Beyond/Rebuild One Scene/Title", priority = 30)] private static void R0() => Build(true, "Title");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Galaxy Map", priority = 31)] private static void R1() => Build(true, "GalaxyMap");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Planet 1-1 Glimmermarsh", priority = 32)] private static void R2() => Build(true, "Planet_1-1_Glimmermarsh");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Planet 1-2 Cinder-4", priority = 33)] private static void R3() => Build(true, "Planet_1-2_Cinder4");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Planet 1-3 Whisper-Ring", priority = 34)] private static void R4() => Build(true, "Planet_1-3_WhisperRing");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Planet F Hollow Core", priority = 35)] private static void R5() => Build(true, "Planet_F_HollowCore");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Arena 1-1 Marsh-Toad", priority = 36)] private static void R6() => Build(true, "Arena_1-1_MarshToad");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Arena 1-2 Magma Beetle", priority = 37)] private static void R7() => Build(true, "Arena_1-2_MagmaBeetle");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Arena 1-3 Storm-Crow", priority = 38)] private static void R8() => Build(true, "Arena_1-3_StormCrow");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Arena F Hollow Warden", priority = 39)] private static void R9() => Build(true, "Arena_F_HollowWarden");
        [MenuItem("Bloom Beyond/Rebuild One Scene/Ending", priority = 40)] private static void R10() => Build(true, "Ending");

        public const string Chapter2Scenes = "GalaxyMap,GalaxyMap_Ch2,Planet_2-1_Coralume,Planet_2-2_Frostveil,Planet_2-3_Clockwood,Planet_2F_WitheredCrown," +
            "Fight_2-1_BilgeGrotto,Fight_2-2_HowlingDen,Fight_2-3_Gearworks,Fight_2F_ThornGuard," +
            "Fight_2-1_CollectorsToll,Fight_2-2_BlackIceMine,Fight_2-3_CuckooBarracks,Fight_2-3_HourOfThorns,Fight_2F_BriarPrison,Fight_2F_HeartwoodGate," +
            "Duel_2-2_RoyalCollector,SideQuest_TideTrial,SideQuest_AuroraTrial,SideQuest_MainspringTrial," +
            "Arena_2-1_Clawdette,Arena_2-2_Rimefang,Arena_2-3_TickTock,Arena_2F_WiltKing,Ending,Ending_Ch2";

        [MenuItem("Bloom Beyond/Rebuild Chapter 2 (the Verdant Reach)", priority = 2)]
        private static void RebuildChapter2() => Build(true, Chapter2Scenes);

        [MenuItem("Bloom Beyond/Delete Save File", priority = 80)]
        private static void DeleteSave()
        {
            if (File.Exists(GameFlow.SavePath)) File.Delete(GameFlow.SavePath);
            Debug.Log("[Bloom Beyond] Save file deleted: " + GameFlow.SavePath);
        }

        [MenuItem("Bloom Beyond/Show Save Folder", priority = 81)]
        private static void ShowSave() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        // =====================================================================
        // Batch mode
        // =====================================================================

        public static void BuildMissingBatch() => Batch(false);
        public static void RebuildBatch() => Batch(true);

        private static void Batch(bool force)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbonly");
            string only = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            bool ok = Build(force, only);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // =====================================================================
        // Building
        // =====================================================================

        private static bool Build(bool force, string only)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            string previous = EditorSceneManager.GetActiveScene().path;
            bool ok = true;
            int built = 0;
            try
            {
                for (int i = 0; i < Scenes.Length; i++)
                {
                    Entry e = Scenes[i];
                    if (only != null && Array.IndexOf(only.Split(','), e.Name) < 0) continue;   // -bbonly A,B,C
                    if (!force && only == null && File.Exists(e.Path)) continue;
                    if (!Application.isBatchMode)
                        EditorUtility.DisplayProgressBar("Bloom Beyond", $"Building {e.Name}...", i / (float)Scenes.Length);
                    try
                    {
                        Kit.Begin();
                        e.Build();
                        built++;
                        Debug.Log($"[Bloom Beyond] Built {e.Name}");
                    }
                    catch (Exception ex)
                    {
                        ok = false;
                        Debug.LogError($"[Bloom Beyond] Building {e.Name} failed: {ex}");
                    }
                }
                AssetDatabase.SaveAssets();
                SyncBuildSettings();
            }
            finally
            {
                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Bloom Beyond] Game build finished: {built} scene(s) built{(ok ? "" : " (with errors, see above)")}.");
            if (!Application.isBatchMode)
            {
                string open = !string.IsNullOrEmpty(previous) && File.Exists(previous) && built == 0 ? previous : MenuScenes.TitlePath;
                if (File.Exists(open)) EditorSceneManager.OpenScene(open);
            }
            return ok;
        }

        /// <summary>The build list = exactly our scenes, in play order (Title first, so the game starts there).</summary>
        private static void SyncBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (Entry e in Scenes)
                if (File.Exists(e.Path)) list.Add(new EditorBuildSettingsScene(e.Path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
