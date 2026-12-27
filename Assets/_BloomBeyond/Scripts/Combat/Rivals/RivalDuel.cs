using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Rivals
{
    /// <summary>
    /// Runs a RIVAL DUEL scene (entered from a planet through a FightDoor):
    ///   1. The rival walks up and talks (why they're here, why they fight you).
    ///   2. A title card, then the duel.
    ///   3. Won: they kneel and talk again (what they learned, a hint for what's next), a story flag is
    ///      saved, coins are paid out, and E takes you back to the planet (to the ExploreSpawn by the door).
    ///   Lost: R to try again (no game over), Esc for the menu.
    /// Lines are written "Speaker|text".
    /// </summary>
    public class RivalDuel : MonoBehaviour
    {
        [Header("Story")]
        [SerializeField] private string doneFlag = "rival";
        [SerializeField] private string levelId = "1-2";
        [SerializeField] private string title = "RIVAL DUEL";
        [SerializeField] private string subtitle = "";
        [SerializeField] private string[] introLines = new string[0];
        [SerializeField] private string[] victoryLines = new string[0];
        [SerializeField] private int coinReward = 40;

        [Header("Actors")]
        [SerializeField] private PlayerController2D player;
        [Tooltip("Any Boss: a RivalBoss, or a chapter 2 boss fought as a duel (the Royal Collector).")]
        [SerializeField] private Boss rival;
        [SerializeField] private Color rivalColor = new Color(1f, 0.6f, 0.3f);
        [Tooltip("The banner when you win.")]
        [SerializeField] private string winTitle = "RIVAL DEFEATED!";

        [Header("Way back")]
        [SerializeField] private string returnScene = "Planet_1-2_Cinder4";
        [SerializeField] private string returnSpawn = "";
        [SerializeField] private string returnLabel = "Cinder-4";

        private enum State { Intro, Fight, Talk, Won, Lost }
        private State state = State.Intro;

        public bool Won => state == State.Won;
        public bool Fighting => state == State.Fight;
        public RivalBoss Rival => rival as RivalBoss;
        public Boss Opponent => rival;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            flow.Data.lastLevel = levelId;
            player.Health.SetMax(flow.MaxHearts);
            Hud.TrackPlayer(player.Health);
            var combat = player.GetComponent<PlayerCombat>();
            Hud.TrackGauge(combat != null ? combat.Gauge : null);
            Hud.ShowSkills(true);
            Hud.TrackBoss(rival.Health, rival.DisplayName);
            Hud.SetObjective("Defeat " + rival.DisplayName);
            player.Health.Died += () => { if (state == State.Fight) StartCoroutine(Lose()); };
            rival.Health.Died += () => { if (state == State.Fight) StartCoroutine(Win()); };
            StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            yield return new WaitForSeconds(0.6f);
            yield return Talk(introLines);
            Hud.Banner(title, subtitle, 2.2f, Hud.Gold);
            Hud.ShowControls(ArenaManager.ControlsHint());
            float start = Time.time;
            yield return Cinematics.Play(new CinematicRequest(CinematicKind.RivalIntro, player.transform, rival.transform));
            float left = 1.6f - (Time.time - start);
            if (left > 0f) yield return new WaitForSeconds(left);
            GameFlow.Instance.InputLocked = false;
            state = State.Fight;
            rival.BeginFight();
        }

        private IEnumerator Win()
        {
            state = State.Talk;
            player.Health.Invincible = true;
            GameFlow.Instance.InputLocked = true;
            yield return Cinematics.Play(new CinematicRequest(CinematicKind.RivalDefeat, player.transform, rival.transform));
            if (!Cinematics.LastStarted)
            {
                TimeControl.BaseScale = 0.3f;
                ArenaCamera.Shake(0.45f, 0.5f);
                yield return new WaitForSecondsRealtime(1.0f);
            }
            TimeControl.BaseScale = 1f;
            Sfx.Play(SfxType.Victory, 0.7f);
            GameFlow flow = GameFlow.Instance;
            flow.InputLocked = true;
            bool first = StoryFlags.Set(doneFlag);
            if (first && coinReward > 0) { flow.Data.coins += coinReward; flow.Save(); }
            yield return new WaitForSeconds(1.2f);
            yield return Talk(victoryLines);
            state = State.Won;
            Hud.Banner(winTitle,(first && coinReward > 0 ? $"+{coinReward} coins\n" : "") + $"Press E to return to {returnLabel}   ·   R to duel again", 0f, Hud.Gold);
        }

        private IEnumerator Lose()
        {
            state = State.Lost;
            Sfx.Play(SfxType.Defeat, 0.6f);
            TimeControl.BaseScale = 0.4f;
            yield return new WaitForSecondsRealtime(1f);
            TimeControl.BaseScale = 1f;
            if (SceneLoader.Busy) yield break;
            GameFlow.Instance.InputLocked = true;
            Hud.Banner("KNOCKED OUT", "Press R to try again   ·   Esc for the menu", 0f, Hud.Coral);
        }

        private IEnumerator Talk(string[] lines)
        {
            if (lines == null || lines.Length == 0) yield break;
            // Group lines in a row by the same speaker into one conversation box.
            int i = 0;
            while (i < lines.Length)
            {
                string speaker = Speaker(lines[i]);
                var group = new List<string>();
                while (i < lines.Length && Speaker(lines[i]) == speaker) { group.Add(Text(lines[i])); i++; }
                bool done = false;
                Color c = speaker == "You" ? Hud.Sky : rivalColor;
                Dialogue.Play(speaker, c, group.ToArray(), () => done = true);
                while (!done) yield return null;
            }
        }

        private static string Speaker(string line) { int k = line.IndexOf('|'); return k > 0 ? line.Substring(0, k) : ""; }
        private static string Text(string line) { int k = line.IndexOf('|'); return k > 0 ? line.Substring(k + 1) : line; }

        private void Update()
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null || flow.Paused || SceneLoader.Busy) return;
            if ((state == State.Lost || state == State.Won) && InputHelper.RetryPressed) { Hud.HideBanner(); SceneLoader.Reload(); return; }
            if (state == State.Won && InputHelper.ConfirmPressed)
            {
                Hud.HideBanner();
                Level.Door2D.PendingSpawn = returnSpawn;
                SceneLoader.Load(returnScene);
            }
        }
    }
}
