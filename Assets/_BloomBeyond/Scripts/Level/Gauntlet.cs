using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A story fight in 2D, entered from a planet through a FightDoor (Cinder-4's Ember Pass, the bandit
    /// hideout on Glimmermarsh, the Squall's stages on Whisper-Ring, the Hollow Core's halls...).
    ///   1. An intro conversation.
    ///   2. Waves (AmbushGates). Each can open with a little conversation; the foes wait while people talk.
    ///   3. A champion (a mini-boss with a health bar). It can wear a SHELL that only L cracks.
    ///   4. Won: a story flag is saved, the exit opens, and it leads back to the planet (an ExploreSpawn there).
    /// Losing is never a game over: you respawn before the fight you lost (beaten foes stay beaten).
    ///
    /// Lines are written "Speaker|text". Lines in a row by the same speaker show as one conversation.
    /// </summary>
    public class Gauntlet : MonoBehaviour
    {
        [Header("Story")]
        [SerializeField] private string doneFlag = "gauntlet";
        [SerializeField] private string levelId = "1-1";
        [SerializeField] private string title = "THE GAUNTLET";
        [SerializeField] private string subtitle = "";
        [SerializeField] private string objective = "Fight your way through →";
        [SerializeField] private string[] introLines = new string[0];
        [Tooltip("One entry per wave: its lines, separated by new lines (empty = none).")]
        [SerializeField] private string[] waveLines = new string[0];
        [Tooltip("Optional: this fight is a side quest (SideQuests id). Winning it the first time completes the quest and grants its upgrade; it can be replayed any time as a rematch.")]
        [SerializeField] private string sideQuest = "";

        [Header("Fights")]
        [SerializeField] private PlayerController2D player;
        [SerializeField] private AmbushGate[] waves = new AmbushGate[0];
        [SerializeField] private Transform[] waveRespawns = new Transform[0];
        [SerializeField] private AmbushGate bossGate;
        [SerializeField] private Mob champion;
        [SerializeField] private Transform bossRespawn;

        [Header("Champion")]
        [SerializeField] private string championName = "CHAMPION";
        [SerializeField] private string championTitle = "";
        [SerializeField] private string[] championLines = new string[0];
        [SerializeField] private string championObjective = "Beat the champion";
        [Tooltip("Optional: an armored shell that only L cracks.")]
        [SerializeField] private Hurtbox championShell;
        [SerializeField] private GameObject shellVisual;
        [SerializeField] private string shellHint = "CLANK! Too tough. Crack it with L (Vanish Strike)!";

        [Header("Victory")]
        [SerializeField] private string victoryTitle = "VICTORY!";
        [SerializeField] private string victorySubtitle = "";
        [SerializeField] private string[] victoryLines = new string[0];
        [SerializeField] private string exitObjective = "Head back →";
        [SerializeField] private GameObject exitDoor;

        public string DoneFlag => doneFlag;
        public bool Busy { get; private set; }
        public bool Won { get; private set; }
        public bool ShellCracked { get; private set; }
        public int ShellClanks { get; private set; }
        public AmbushGate[] Waves => waves;
        public AmbushGate BossGate => bossGate;
        public Mob Champion => champion;
        public Hurtbox ChampionShell => championShell;
        public Door2D ExitDoor => exitDoor != null ? exitDoor.GetComponent<Door2D>() : null;

        private bool retrying;
        private float nextShellHintAt;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = false;
            flow.Data.lastLevel = levelId;
            player.Health.SetMax(flow.MaxHearts);
            Hud.TrackPlayer(player.Health);
            Hud.TrackGauge(player.GetComponent<PlayerCombat>().Gauge);
            Hud.ShowSkills(true);
            Hud.ShowCounters(true);
            Hud.ShowControls(ArenaManager.ControlsHint(), 14f);
            player.Health.Died += OnPlayerDied;

            bool isSideQuest = !string.IsNullOrEmpty(sideQuest);
            if (isSideQuest) SideQuests.Start(sideQuest);
            if (StoryFlags.Has(doneFlag) && !isSideQuest)   // (A side quest is always open for a rematch.)
            {
                foreach (AmbushGate g in waves) g.Disarm();
                if (bossGate != null) bossGate.Disarm();
                Won = true;
                if (exitDoor != null) exitDoor.SetActive(true);
                Hud.SetObjective(exitObjective);
                return;
            }

            if (exitDoor != null) exitDoor.SetActive(false);
            for (int i = 0; i < waves.Length; i++)
            {
                int k = i;
                if (k < waveLines.Length && !string.IsNullOrEmpty(waveLines[k]))
                    waves[k].Triggered += () => StartCoroutine(Talk(Lines(waveLines[k]), true));
            }
            if (bossGate != null)
            {
                bossGate.Triggered += () => StartCoroutine(ChampionIntro());
                // (The champion is switched off until its gate opens, so its own Awake hasn't run yet: ask for the component.)
                if (champion != null && champion.TryGetComponent(out Health championHealth))
                    championHealth.Died += () => StartCoroutine(ChampionDown());
                bossGate.Cleared += () => StartCoroutine(Victory());
            }
            if (championShell != null)
            {
                championShell.Blocked += OnShellBlocked;
                championShell.ArmorBroken += OnShellCracked;
            }
            Hud.Banner(title, subtitle, 2.4f, Hud.Coral);
            Hud.SetObjective(objective);
            if (introLines.Length > 0) StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            yield return new WaitForSeconds(1.2f);
            yield return Talk(introLines, false);
        }

        // ---------------- The champion ----------------

        private IEnumerator ChampionIntro()
        {
            Busy = true;
            yield return null;
            float wait = 0f;
            while (champion != null && !champion.gameObject.activeInHierarchy && wait < 2f) { wait += Time.deltaTime; yield return null; }
            if (champion != null)
            {
                Hud.TrackBoss(champion.Health, championName);
                Hud.Banner(championName, championTitle, 2f, Hud.Coral);
            }
            ArenaCamera.Shake(0.3f, 0.3f);
            Sfx.Play(SfxType.Roar, 0.7f, 0.8f);
            yield return Talk(championLines, true);
            Hud.SetObjective(championObjective);
            Busy = false;
        }

        /// <summary>The champion falls: a short finisher cutscene if they were the last foe standing (before they fade away).</summary>
        private IEnumerator ChampionDown()
        {
            yield return null;   // Let the gate count the loss first.
            if (bossGate != null && bossGate.MobsLeft == 0)
                Cinematics.Start(new CinematicRequest(CinematicKind.ChampionDown, player.transform, champion.transform));
        }

        private void OnShellBlocked()
        {
            ShellClanks++;
            if (Time.time < nextShellHintAt) return;
            nextShellHintAt = Time.time + 5f;
            Hud.Toast(shellHint, Hud.Gold);
        }

        private void OnShellCracked()
        {
            ShellCracked = true;
            if (shellVisual != null) shellVisual.SetActive(false);
            Hud.Toast("CRACK! The armor broke! Now hit them!", Hud.Gold);
            Sfx.Play(SfxType.Break, 0.7f, 0.7f);
            ArenaCamera.Shake(0.4f, 0.3f);
            champion?.Stun(1.6f);
        }

        private IEnumerator Victory()
        {
            Busy = true;
            Won = true;
            Hud.TrackBoss(null, null);
            StoryFlags.Set(doneFlag);
            GameFlow.Instance.Save();
            bool reward = !string.IsNullOrEmpty(sideQuest) && SideQuests.Complete(sideQuest);   // True the first time only.
            bool rematch = !string.IsNullOrEmpty(sideQuest) && !reward;
            if (rematch) Hud.Banner("REMATCH WON!", "Still got it!", 3f, Hud.Gold);
            else Hud.Banner(victoryTitle, victorySubtitle, 3f, Hud.Gold);
            if (reward)
            {
                SideQuestInfo q = SideQuests.Get(sideQuest);
                Hud.Toast($"Side quest complete! New upgrade: {PlayerUpgrades.Name(q.Reward)}. {PlayerUpgrades.Hint(q.Reward)}", Hud.Gold);
                Sfx.Play(SfxType.Chime, 0.6f);
            }
            Sfx.Play(SfxType.Victory, 0.6f);
            yield return new WaitForSeconds(1.6f);
            if (exitDoor != null) exitDoor.SetActive(true);
            if (!rematch) yield return Talk(victoryLines, false);
            Hud.SetObjective(exitObjective);
            Busy = false;
        }

        // ---------------- Talking ----------------

        /// <summary>Plays "Speaker|text" lines, grouping a speaker's lines. holdFoes freezes every mob meanwhile.</summary>
        private IEnumerator Talk(string[] lines, bool holdFoes)
        {
            if (lines == null || lines.Length == 0) yield break;
            if (holdFoes) Mob.HoldAll = true;
            int i = 0;
            while (i < lines.Length)
            {
                Split(lines[i], out string speaker, out _);
                var group = new List<string>();
                while (i < lines.Length)
                {
                    Split(lines[i], out string s, out string text);
                    if (s != speaker) break;
                    group.Add(text);
                    i++;
                }
                bool done = false;
                Dialogue.Play(speaker, ColorFor(speaker), group.ToArray(), () => done = true);
                while (!done) yield return null;
            }
            if (holdFoes) Mob.HoldAll = false;
        }

        private static string[] Lines(string block) => block.Split('\n');

        private static void Split(string line, out string speaker, out string text)
        {
            int bar = line.IndexOf('|');
            speaker = bar > 0 ? line.Substring(0, bar).Trim() : Galaxy.GalaxyMap.Pip;
            text = bar > 0 ? line.Substring(bar + 1).Trim() : line.Trim();
            if (speaker == "PIP") speaker = Galaxy.GalaxyMap.Pip;
        }

        public static Color ColorFor(string speaker)
        {
            if (speaker == Galaxy.GalaxyMap.Pip) return Hud.Sky;
            if (speaker.StartsWith("Corvus")) return Hud.Gold;
            if (speaker.StartsWith("Lumen") || speaker.StartsWith("Maestro")) return Hud.Lavender;
            if (speaker.StartsWith("Kiln") || speaker.StartsWith("Grumblestone") || speaker.StartsWith("Piccola")) return Hud.Mint;
            return Hud.Coral;
        }

        // ---------------- Losing: never a game over ----------------

        private void OnPlayerDied()
        {
            if (!retrying && !Won) StartCoroutine(Retry());
        }

        private IEnumerator Retry()
        {
            retrying = true;
            Mob.HoldAll = false;
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            Hud.Banner("KNOCKED OUT", "Shake it off and try again!", 1.4f, Hud.Coral);
            yield return new WaitForSecondsRealtime(1.3f);
            Hud.FadeTo(1f, 0.35f);
            yield return new WaitForSecondsRealtime(0.45f);
            Dialogue.Stop();

            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            Transform at = waveRespawns.Length > 0 ? waveRespawns[0] : null;
            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i].State == AmbushGate.GateState.Fighting) { waves[i].ResetGate(); at = i < waveRespawns.Length ? waveRespawns[i] : at; }
                else if (waves[i].State == AmbushGate.GateState.Cleared && i + 1 < waveRespawns.Length) at = waveRespawns[i + 1];
            }
            if (bossGate != null && (bossGate.State != AmbushGate.GateState.Waiting || AllWavesCleared()))
            {
                if (bossGate.State == AmbushGate.GateState.Fighting) bossGate.ResetGate();
                if (champion != null && champion.Health != null)
                {
                    if (champion is BogBrute brute) brute.ResetBrute();
                    else champion.ResetMob();
                }
                if (championShell != null) championShell.Armored = true;
                if (shellVisual != null) shellVisual.SetActive(true);
                ShellCracked = false;
                Hud.TrackBoss(null, null);
                Busy = false;
                at = bossRespawn != null ? bossRespawn : at;
            }
            if (at != null) player.Teleport(at.position, 1);
            player.Health.ResetHealth();
            Hud.HideBanner();

            Hud.FadeTo(0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.3f);
            flow.InputLocked = false;
            retrying = false;
        }

        private bool AllWavesCleared()
        {
            foreach (AmbushGate g in waves) if (g.State != AmbushGate.GateState.Cleared) return false;
            return true;
        }
    }
}
