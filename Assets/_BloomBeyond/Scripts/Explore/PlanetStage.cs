using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// Runs one planet stage: the arrival banner, the objective ("find 3 lanterns"), the HUD
    /// counters, and opening the way to the boss once the objective is done.
    ///
    /// Objective objects (QuestPickup, Breakable, Chime, CorePedestal) call AddProgress().
    /// When Progress reaches 'required', everything in 'hideWhenOpen' disappears (brambles, a
    /// barrier...) and everything in 'showWhenOpen' appears (a cloud bridge...).
    /// If you come back to a planet you already cleared, the way is open from the start.
    /// </summary>
    public class PlanetStage : MonoBehaviour
    {
        public static PlanetStage Instance { get; private set; }

        [SerializeField] private string levelId = "1-1";
        [SerializeField] private string objectiveText = "Find the stolen lanterns";
        [SerializeField, Min(1)] private int required = 3;
        [SerializeField] private string openMessage = "The way to the boss is open!";
        [SerializeField] private GameObject[] hideWhenOpen = new GameObject[0];
        [SerializeField] private GameObject[] showWhenOpen = new GameObject[0];
        [SerializeField] private ExplorePlayer player;
        [Tooltip("Optional: spoken when you first land (empty = no dialogue).")]
        [SerializeField] private string arrivalSpeaker = "PIP";
        [SerializeField, TextArea(2, 4)] private string[] arrivalLines = new string[0];

        public string LevelId => levelId;
        public int Progress { get; private set; }
        public int Required => required;
        public bool Open { get; private set; }
        /// <summary>This planet's boss was already beaten before you landed (a revisit).</summary>
        public bool StartedCleared { get; private set; }
        public ExplorePlayer Player => player;
        /// <summary>Came back through a door (from a side fight), not a fresh landing: no banner or arrival chat.</summary>
        public bool Returning { get; private set; }
        public LevelInfo Info => Levels.Get(levelId);

        private void Awake()
        {
            Instance = this;
            GameFlow flow = GameFlow.Ensure();
            StartedCleared = flow.IsCleared(levelId);
            Returning = !string.IsNullOrEmpty(Level.Door2D.PendingSpawn);
            foreach (GameObject go in showWhenOpen) if (go != null) go.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            GameFlow flow = GameFlow.Instance;
            flow.Data.lastLevel = levelId;

            Hud.ShowCounters(true);
            // First landing: the planet's illustrated story chapter plays first (once), then the banner. The arrival
            // lines below wait on game time, which stands still while the chapter plays.
            if (!Returning && !StartedCleared) BloomBeyond.Story.StoryChapters.Play("planet_" + levelId, ShowArrival);
            else ShowArrival();

            if (StartedCleared)
            {
                Progress = required;
                SetOpen(true, true);
            }
            else
            {
                UpdateObjective();
                if (arrivalLines != null && arrivalLines.Length > 0 && !Returning)
                    Invoke(nameof(SayArrival), 1.6f);
            }
        }

        private void ShowArrival()
        {
            GameFlow flow = GameFlow.Instance;
            LevelInfo info = Info;
            if (info != null && !Returning) Hud.Banner($"{info.Label}  ·  {info.Title.ToUpperInvariant()}", info.Kind, 3f, info.Color);
            Hud.ShowControls("WASD move   Mouse look   Space jump (land on critters to bop them)   E talk / use" + (flow.HasMove("dash") ? "   Shift dash (barge through critters)" : "") + "   Esc pause", 16f);
        }

        private void SayArrival()
        {
            if (!Dialogue.Active) Dialogue.Play(arrivalSpeaker, Hud.Sky, arrivalLines);
        }

        public void AddProgress(string message)
        {
            if (Open) return;
            Progress = Mathf.Min(required, Progress + 1);
            if (Progress >= required) SetOpen(true, false);
            else
            {
                if (!string.IsNullOrEmpty(message)) Hud.Toast($"{message}  ({Progress}/{required})", Hud.Gold);
                UpdateObjective();
            }
        }

        /// <summary>Counts objective progress made on an earlier visit (a saved, already-smashed boulder), silently.</summary>
        public void RestoreProgress()
        {
            if (Open) return;
            Progress = Mathf.Min(required, Progress + 1);
            if (Progress >= required) SetOpen(true, true);
            else UpdateObjective();
        }

        private void UpdateObjective()
        {
            if (Open)
            {
                LevelInfo info = Info;
                Hud.SetObjective(StartedCleared
                    ? $"Cleared! Explore, find star-shards ({GameFlow.Instance.ShardsFound(levelId)}/{Levels.ShardsPerLevel}), or face the {info?.BossName} again"
                    : $"The way is open: face the {info?.BossName}!");
            }
            else Hud.SetObjective($"{objectiveText}: {Progress}/{required}");
        }

        private void SetOpen(bool open, bool silent)
        {
            Open = open;
            foreach (GameObject go in hideWhenOpen) if (go != null) go.SetActive(!open);
            foreach (GameObject go in showWhenOpen) if (go != null) go.SetActive(open);
            UpdateObjective();
            if (!silent)
            {
                Sfx.Play(SfxType.Gate, 0.7f);
                Hud.Banner("THE WAY IS OPEN!", openMessage, 3.5f, Hud.Mint);
            }
        }

        private void Update()
        {
            if (StartedCleared && Open && Time.frameCount % 30 == 0) UpdateObjective();   // Keeps the shard count fresh.
#if UNITY_EDITOR || DEBUG
            if (InputHelper.FunctionKeyPressed(6) && !Open) { Hud.Toast("[dev] Objective complete"); DevComplete(); }
            if (InputHelper.FunctionKeyPressed(5)) SceneLoader.Reload();
#endif
        }

        /// <summary>Completes the objective instantly (dev key F6 and the automated test).</summary>
        public void DevComplete()
        {
            Progress = required;
            SetOpen(true, false);
        }
    }
}
