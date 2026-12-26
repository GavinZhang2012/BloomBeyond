using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Runs one boss fight from start to finish:
    ///   Intro (title card, input locked) -> Fight -> Won (Power Core, level cleared, saved, E = continue)
    ///                                             -> Lost (R = retry, Esc = menu)
    /// One per arena scene. It only knows the generic Boss class, so every level reuses it.
    /// Rewards, unlocks and where to go next come from the level catalog (Core/Levels.cs).
    /// </summary>
    public class ArenaManager : MonoBehaviour
    {
        [Header("Level")]
        [SerializeField] private string levelId = "1-1";
        [SerializeField] private string levelTitle = "WORLD 1-1  ·  GLIMMERMARSH";
        [SerializeField] private string rewardTitle = "POWER CORE #1";
        [Tooltip("Only used if the level isn't in the catalog (Levels.cs works it out otherwise).")]
        [SerializeField] private string unlockText = "Level 1-2 (Cinder-4) unlocked!";
        [Tooltip("Scene to load after winning. Empty = the galaxy map (or the ending, after the finale).")]
        [SerializeField] private string continueScene = "";
        [Tooltip("This fight needs the dash: give it to the player if they somehow don't have it yet.")]
        [SerializeField] private bool grantDash;

        [Header("Actors")]
        [SerializeField] private PlayerController2D player;
        [SerializeField] private Boss boss;
        [SerializeField] private Transform powerCore;
        [SerializeField] private Transform powerCoreTarget;
        [SerializeField] private float introSeconds = 2.6f;

        private enum State { Intro, Fight, Won, Lost }
        private State state = State.Intro;
        private bool godMode;

        public bool Fighting => state == State.Fight;
        public bool Won => state == State.Won;
        public PlayerController2D Player => player;
        public Boss Boss => boss;

        private string NextScene
        {
            get
            {
                if (!string.IsNullOrEmpty(continueScene)) return continueScene;
                LevelInfo info = Levels.Get(levelId);
                if (info == null) return Levels.GalaxyScene;
                return info.IsFinale ? Levels.EndingForChapter(info.Chapter) : info.GalaxyScene;
            }
        }

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            flow.Data.lastLevel = levelId;
            if (grantDash) PlayerSkills.Unlock(Skill.Dash);
            player.Health.SetMax(flow.MaxHearts);

            Hud.TrackPlayer(player.Health);
            var combat = player.GetComponent<PlayerCombat>();
            Hud.TrackGauge(combat != null ? combat.Gauge : null);
            Hud.ShowSkills(true);
            Hud.TrackBoss(boss.Health, boss.DisplayName);
            Hud.Banner(levelTitle, boss.DisplayName.ToUpperInvariant(), introSeconds, Hud.Gold);
            Hud.ShowControls(ControlsHint());

            player.Health.Died += () => { if (state == State.Fight) StartCoroutine(Lose()); };
            boss.Health.Died += () => { if (state == State.Fight) StartCoroutine(Win()); };
            if (powerCore != null) powerCore.gameObject.SetActive(false);

            StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            // The boss makes an entrance (a camera cutscene, if they're on), under the title card.
            float start = Time.time;
            yield return new WaitForSeconds(0.3f);
            yield return Cinematics.Play(new CinematicRequest(CinematicKind.BossIntro, player.transform, boss.transform));
            float left = introSeconds - (Time.time - start);
            if (left > 0f) yield return new WaitForSeconds(left);
            GameFlow.Instance.InputLocked = false;
            state = State.Fight;
            boss.BeginFight();
        }

        private IEnumerator Win()
        {
            state = State.Won;
            player.Health.Invincible = true;

            // The finisher: impact frame, slow-mo knockback, the hero's power pose (CinematicFactory).
            GameFlow.Instance.InputLocked = true;
            yield return Cinematics.Play(new CinematicRequest(CinematicKind.BossFinisher, player.transform, boss.transform));
            if (!Cinematics.LastStarted)
            {
                TimeControl.BaseScale = 0.25f;   // No cutscene: slow-motion on the final hit.
                ArenaCamera.Shake(0.5f, 0.6f);
                Sfx.Play(SfxType.Explosion, 0.7f);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            TimeControl.BaseScale = 1f;
            GameFlow.Instance.InputLocked = false;
            Sfx.Play(SfxType.Victory, 0.7f);

            // The Power Core pops out of the boss and floats to the middle of the arena.
            if (powerCore != null)
            {
                powerCore.gameObject.SetActive(true);
                Vector3 from = boss.transform.position + Vector3.up;
                Vector3 to = powerCoreTarget != null ? powerCoreTarget.position : from + Vector3.up * 2f;
                for (float t = 0f; t < 1.4f; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 1.4f);
                    powerCore.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                    powerCore.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, k);
                    yield return null;
                }
            }

            GameFlow flow = GameFlow.Instance;
            bool sandbox = PlayerSkills.SandboxAll;
            PlayerSkills.SandboxAll = false;   // So the "new move" check below sees the real unlocks.
            var hadSkill = new System.Collections.Generic.List<Skill>();
            foreach (Skill sk in PlayerSkills.All) if (PlayerSkills.Has(sk)) hadSkill.Add(sk);
            bool firstClear = flow.MarkCleared(levelId);
            Sfx.Play(SfxType.Coin, 0.6f);
            yield return new WaitForSeconds(0.6f);

            // What did this win unlock?
            string news = "";
            LevelInfo info = Levels.Get(levelId);
            if (firstClear)
            {
                LevelInfo next = info != null ? Levels.Next(levelId) : null;
                if (info == null) news = unlockText + "\n";
                else if (next != null && next.Chapter != info.Chapter) news = $"CHAPTER {next.Chapter} UNLOCKED: take the warp gate on the galaxy map!\n";
                else if (next != null) news = (next.IsFinale ? $"The way to {next.Title} is open!" : $"{next.Label} ({next.Title}) unlocked!") + "\n";
                if (info != null && info.Chapter == 2 && !info.IsFinale) news += "The seed takes root in you: +1 MAX HEART!\n";
                if (info != null && !string.IsNullOrEmpty(info.RewardMove)) flow.UnlockMove(info.RewardMove);
                foreach (Skill sk in PlayerSkills.All)
                    if (!hadSkill.Contains(sk) && PlayerSkills.Has(sk))
                        news += $"NEW MOVE: {PlayerSkills.Name(sk).ToUpperInvariant()}! {PlayerSkills.Hint(sk)}\n";
            }
            PlayerSkills.SandboxAll = sandbox;

            flow.InputLocked = true;
            string title = info != null && info.IsFinale ? (info.Chapter == 1 ? "THE HOLLOW CORE IS REKINDLED!" : "THE EVERGREEN HEART BEATS AGAIN!") : $"{rewardTitle} ACQUIRED!";
            Hud.Banner(title, news + "Press E to continue   ·   R to fight again", 0f, Hud.Gold);
        }

        private IEnumerator Lose()
        {
            state = State.Lost;
            Sfx.Play(SfxType.Defeat, 0.6f);
            TimeControl.BaseScale = 0.4f;
            yield return new WaitForSecondsRealtime(1f);
            TimeControl.BaseScale = 1f;
            if (SceneLoader.Busy) yield break;   // Already retrying (R during the slow-mo): don't leave a stuck banner behind.
            GameFlow.Instance.InputLocked = true;
            Hud.Banner("KNOCKED OUT", "Press R to try again   ·   Esc for the menu", 0f, Hud.Coral);
        }

        private void Update()
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null || flow.Paused || SceneLoader.Busy) return;

            if (state == State.Lost && InputHelper.RetryPressed) { Hud.HideBanner(); SceneLoader.Reload(); }
            if (state == State.Won && flow.InputLockFlag)
            {
                if (InputHelper.RetryPressed) { Hud.HideBanner(); SceneLoader.Reload(); }
                else if (InputHelper.ConfirmPressed) SceneLoader.Load(NextScene);
            }

#if UNITY_EDITOR || DEBUG
            DevKeys();
#endif
        }

#if UNITY_EDITOR || DEBUG
        // Dev shortcuts (only in the editor and development builds).
        private void DevKeys()
        {
            if (InputHelper.FunctionKeyPressed(1)) { player.Health.ResetHealth(); Hud.Toast("[dev] Full health"); }
            if (InputHelper.FunctionKeyPressed(2) && state == State.Fight) { boss.Health.ForceDamage(3, Team.Player); Hud.Toast("[dev] Boss -3"); }
            if (InputHelper.FunctionKeyPressed(3))
            {
                PlayerSkills.SandboxAll = !PlayerSkills.SandboxAll;
                Hud.Toast($"[dev] All moves {(PlayerSkills.SandboxAll ? "ON (not saved)" : "back to normal")}");
            }
            if (InputHelper.FunctionKeyPressed(7)) { player.GetComponent<BloomGauge>()?.Add(BloomGauge.Max); Hud.Toast("[dev] Bloom Gauge full"); }
            if (InputHelper.FunctionKeyPressed(4)) SetGodMode(!godMode);
            if (InputHelper.FunctionKeyPressed(5)) SceneLoader.Reload();
            if (InputHelper.FunctionKeyPressed(10)) { GameFlow.Instance.DeleteSave(); Hud.Toast("[dev] Save deleted"); SceneLoader.Reload(); }
            if (godMode && state == State.Fight) player.Health.Invincible = true;
        }
#endif

        private void OnDestroy() => PlayerSkills.SandboxAll = false;   // The F3 dev toggle never leaks into other scenes.

        /// <summary>The controls line, listing only the moves the player has.</summary>
        public static string ControlsHint()
        {
            string moves = "";
            if (PlayerSkills.Has(Skill.Rush)) moves += "J rush (tap, reflects)   Down+J pogo   ";
            if (PlayerSkills.Has(Skill.KiBlast)) moves += "K shot (hold = beam)   ";
            if (PlayerSkills.Has(Skill.Heavy)) moves += "L heavy   ";
            if (PlayerSkills.Has(Skill.Dash)) moves += PlayerSkills.Has(Skill.Heavy) ? "Shift flash-step (after L = chase)   " : "Shift flash-step   ";
            if (PlayerSkills.Has(Skill.Burst)) moves += "Hold I charge, tap I burst   ";
            else if (PlayerSkills.Has(Skill.Charge)) moves += "Hold I charge energy   ";
            if (PlayerSkills.Has(Skill.Ultimate)) moves += "; ultimate   ";
            if (Shop.Count(Shop.Nectar) > 0) moves += "H drink nectar";
            string combos = "";
            foreach (Skill c in PlayerSkills.Combos)
                if (PlayerSkills.Has(c)) combos += $"{PlayerSkills.Key(c)} {PlayerSkills.Name(c)}   ";
            return "A/D move   Space/W jump   Esc pause" + (moves.Length > 0 ? "\n" + moves.TrimEnd() : "") + (combos.Length > 0 ? "\n" + combos.TrimEnd() : "");
        }

        /// <summary>Player can't be hurt (dev key F4, and the automated test).</summary>
        public void SetGodMode(bool on)
        {
            godMode = on;
            player.Health.Invincible = on;
            Hud.Toast($"[dev] God mode {(on ? "on" : "off")}");
        }
    }
}
