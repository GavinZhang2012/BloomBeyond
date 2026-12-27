using System.IO;
using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Core
{
    /// <summary>
    /// The one object that survives scene changes (Godot: an Autoload singleton).
    /// Holds progress (cleared levels, moves, coins), saving, the input lock, sound and the HUD.
    ///
    /// You never place it in a scene: it creates itself before the first scene starts
    /// ([RuntimeInitializeOnLoadMethod]), so you can press Play in ANY scene and it just works.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public SaveData Data { get; private set; } = new SaveData();

        /// <summary>
        /// True during intros / cutscenes / dialogue / menus / results: player scripts ignore input.
        /// Also true while the game is paused, and for the rest of a frame in which a menu or a
        /// dialogue line consumed the key press (so one press of E never does two things).
        /// </summary>
        public bool InputLocked
        {
            get => inputLocked || Paused || Time.frameCount <= blockedFrame;
            set => inputLocked = value;
        }

        /// <summary>Just the lock flag scripts set (without the pause / one-frame parts).</summary>
        public bool InputLockFlag => inputLocked;

        /// <summary>The pause menu is open (time is frozen).</summary>
        public bool Paused
        {
            get => paused;
            set { paused = value; TimeControl.Paused = value; }
        }

        private bool inputLocked, paused;
        private int blockedFrame = -1;

        public static string SavePath => Path.Combine(Application.persistentDataPath, "bloombeyond_save.json");
        public static bool SaveExists => File.Exists(SavePath);

        /// <summary>Power Cores = chapter 1's main planets cleared (the finale doesn't give one).</summary>
        public int PowerCores => RewardsIn(1);

        /// <summary>Verdant Seeds = chapter 2's main planets cleared. Each one also grows an extra heart.</summary>
        public int VerdantSeeds => RewardsIn(2);

        /// <summary>Main planets cleared in one chapter.</summary>
        public int RewardsIn(int chapter)
        {
            int n = 0;
            foreach (LevelInfo l in Levels.All) if (l.Chapter == chapter && !l.IsFinale && IsCleared(l.Id)) n++;
            return n;
        }

        public int MaxHearts => Levels.BaseHearts + Mathf.Clamp(Data.heartUpgrades, 0, Levels.MaxHeartUpgrades) + VerdantSeeds
                                + (Data.upgrades.Contains(PlayerUpgrades.Id(Upgrade.HeartwoodBark)) ? 1 : 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate() => Ensure();

        /// <summary>Returns the GameFlow, creating it if needed.</summary>
        public static GameFlow Ensure()
        {
            if (Instance == null) new GameObject("GameFlow (persistent)").AddComponent<GameFlow>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);   // Survives SceneManager.LoadScene.

            TimeControl.Reset();
            Sfx.Init(gameObject.AddComponent<AudioSource>());
            Music.Init(this);
            Ambience.Init(this);
            TouchControls.Init(gameObject);
            if (Application.isMobilePlatform) { Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; }   // Phones default to 30 fps and dim mid-fight.
            Time.maximumDeltaTime = 0.1f;   // A long frame (tabbing back in, a hitch) never moves the world more than 0.1 s at once.
            gameObject.AddComponent<Hud>();
            gameObject.AddComponent<Dialogue>();
            gameObject.AddComponent<PauseMenu>();
            Load();
        }

        /// <summary>Ignore gameplay input for the rest of this frame (the key press was already used).</summary>
        public void BlockInputThisFrame() => blockedFrame = Time.frameCount;

        // ---------------- Progress ----------------

        public bool IsCleared(string levelId) => Data.clearedLevels.Contains(levelId);

        /// <summary>Marks a level as cleared and saves. Returns true if it's the first clear.</summary>
        public bool MarkCleared(string levelId)
        {
            if (IsCleared(levelId)) return false;
            Data.clearedLevels.Add(levelId);
            PlayerSkills.SyncWithProgress(this);
            Save();
            return true;
        }

        public bool HasMove(string moveId) => Data.unlockedMoves.Contains(moveId);

        public void UnlockMove(string moveId)
        {
            if (HasMove(moveId)) return;
            Data.unlockedMoves.Add(moveId);
            Save();
        }

        // ---------------- Collectibles ----------------

        public bool IsCollected(string id) => Data.collected.Contains(id);

        /// <summary>Records a coin / star-shard pickup. Returns false if it was already collected.</summary>
        public bool Collect(string id, bool isShard)
        {
            if (!string.IsNullOrEmpty(id))
            {
                if (IsCollected(id)) return false;
                Data.collected.Add(id);
            }
            if (isShard) Data.starShards++;
            else Data.coins++;
            Save();
            return true;
        }

        /// <summary>Star-shards found on one level (IDs look like "1-2:shard:0").</summary>
        public int ShardsFound(string levelId)
        {
            int n = 0;
            string prefix = levelId + ":shard:";
            foreach (string id in Data.collected) if (id.StartsWith(prefix)) n++;
            return n;
        }

        public bool SpendCoins(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            return true;
        }

        // ---------------- Save / load (JSON) ----------------

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (System.Exception e) { Debug.LogWarning($"[Bloom Beyond] Save failed: {e.Message}"); }
        }

        public void Load()
        {
            Data = new SaveData();
            if (File.Exists(SavePath))
            {
                try { JsonUtility.FromJsonOverwrite(File.ReadAllText(SavePath), Data); }
                catch (System.Exception e) { Debug.LogWarning($"[Bloom Beyond] Save file unreadable, starting fresh: {e.Message}"); }
            }
            Data.collected ??= new System.Collections.Generic.List<string>();
            Data.clearedLevels ??= new System.Collections.Generic.List<string>();
            Data.unlockedMoves ??= new System.Collections.Generic.List<string>();
            Data.questsStarted ??= new System.Collections.Generic.List<string>();
            Data.questsCompleted ??= new System.Collections.Generic.List<string>();
            Data.upgrades ??= new System.Collections.Generic.List<string>();
            Data.storyFlags ??= new System.Collections.Generic.List<string>();
            PlayerSkills.SyncWithProgress(this);   // Older saves get the moves their progress has earned.
        }

        public void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            Data = new SaveData();
            PlayerSkills.SyncWithProgress(this);
        }

        /// <summary>Wipes progress and writes a fresh save file (Title > New Game).</summary>
        public void NewGame()
        {
            DeleteSave();
            Save();
        }
    }
}
