using System.Collections;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Runs a side-quest room (The Sunken Dojo; The Iron Duel and The Sky Gauntlet are replayable Gauntlets instead):
    ///   - the quest giver arms the boss gate once you accept
    ///   - losing in the arena never ends the game: fade out, the fight resets, and you stand just
    ///     outside the gate with full hearts, ready to go again
    ///   - winning the first time completes the quest (saved), grants its upgrade, drops coins and
    ///     the reward orb. Later visits are rematches (no second reward).
    /// </summary>
    public class SideQuestRoom : MonoBehaviour
    {
        [SerializeField] private string questId = SideQuests.SunkenDojo;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private QuestNpc2D giver;
        [SerializeField] private BossArenaGate gate;
        [Tooltip("Where you stand after losing (outside the gate).")]
        [SerializeField] private Transform respawn;
        [Tooltip("Switched on when the boss falls the first time: coins (with ids, so only once).")]
        [SerializeField] private GameObject rewardCoins;
        [SerializeField] private UpgradeOrb rewardOrb;
        [SerializeField] private Material puffMaterial;

        public bool Retrying { get; private set; }
        public int Losses { get; private set; }

        private string QuestName => SideQuests.Get(questId)?.Name ?? questId;
        private bool lentMoves;

        private void OnDestroy() { if (lentMoves) PlayerSkills.SandboxAll = false; }

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = false;
            // The way in is the mossy doorway on Glimmermarsh's Fen Isle (or the dev test course). Arriving with no attacks
            // at all means a save that skipped Corvus's training: lend every move for this room so it's playable.
            if (PlayerSkills.NoMovesYet) { PlayerSkills.SandboxAll = true; lentMoves = true; }
            player.Health.SetMax(flow.MaxHearts);
            var gauge = player.GetComponent<PlayerCombat>().Gauge;
            Hud.TrackPlayer(player.Health);
            Hud.TrackGauge(gauge);
            Hud.ShowSkills(true);
            Hud.ShowCounters(true);
#if UNITY_EDITOR || DEBUG
            Hud.ShowControls(ArenaManager.ControlsHint() + "\nE talk / enter   [dev] F1 heal   F7 fill gauge", 20f);
#else
            Hud.ShowControls(ArenaManager.ControlsHint() + "\nE talk / enter", 20f);
#endif

            if (rewardCoins != null) rewardCoins.SetActive(false);
            if (rewardOrb != null) rewardOrb.gameObject.SetActive(false);

            if (SideQuests.Status(questId) != QuestStatus.NotStarted) gate.Arm();
            if (giver != null) giver.QuestAccepted += () => { gate.Arm(); UpdateObjective(); };
            gate.Cleared += OnWon;
            player.Health.Died += OnLost;

            Hud.Banner(QuestName.ToUpper(), SideQuests.Status(questId) == QuestStatus.Completed ? "Rematch the Mire Phantom any time" : "Side quest", 2.5f, Hud.Lavender);
            UpdateObjective();
        }

        private void UpdateObjective()
        {
            switch (SideQuests.Status(questId))
            {
                case QuestStatus.NotStarted: Hud.SetObjective($"Talk to the {SideQuests.Get(questId)?.Giver}"); break;
                case QuestStatus.Active: Hud.SetObjective("Enter the sunken arena and defeat the Mire Phantom"); break;
                default:
                    Hud.SetObjective(StoryFlags.Has(questId + ":thanked")
                        ? "Side quest complete! (The arena is open for rematches)"
                        : $"Tell the {SideQuests.Get(questId)?.Giver} the news");
                    break;
            }
        }

        private void Update()
        {
#if UNITY_EDITOR || DEBUG   // Dev shortcuts: the editor and development builds only.
            if (InputHelper.FunctionKeyPressed(1)) { player.Health.ResetHealth(); Hud.Toast("Full health"); }
            if (InputHelper.FunctionKeyPressed(7)) { player.GetComponent<PlayerCombat>().Gauge.Add(BloomGauge.Max); Hud.Toast("Bloom Gauge full"); }
#endif
            if (!Dialogue.Active && Time.frameCount % 30 == 0) UpdateObjective();   // Picks up the "thanked" flag.
        }

        // ================= Win =================

        private void OnWon()
        {
            bool first = SideQuests.Complete(questId);   // Saves the status and grants the upgrade.
            Hud.TrackBoss(null, null);
            Vector3 at = gate.Boss != null ? gate.Boss.transform.position : gate.transform.position;
            if (first)
            {
                Hud.Toast($"Side quest complete: {QuestName}!", Hud.Gold);
                if (rewardCoins != null) rewardCoins.SetActive(true);   // Placed in the middle of the arena.
                if (rewardOrb != null)
                {
                    rewardOrb.transform.position = at + Vector3.up * 1.5f;
                    rewardOrb.gameObject.SetActive(true);
                }
            }
            else
            {
                Hud.Toast("Rematch won!", Hud.Gold);
                Hud.Pip("Still got it!", 3f);
            }
            UpdateObjective();
        }

        // ================= Lose: reset and retry =================

        private void OnLost()
        {
            if (Retrying) return;
            StartCoroutine(Retry());
        }

        private IEnumerator Retry()
        {
            Retrying = true;
            Losses++;
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            Hud.Banner("KNOCKED OUT", "The Phantom sinks back into the mire... Try again!", 1.6f, Hud.Coral);
            yield return new WaitForSecondsRealtime(1.4f);
            Hud.FadeTo(1f, 0.35f);
            yield return new WaitForSecondsRealtime(0.45f);

            gate.ResetGate();
            if (gate.Boss != null) gate.Boss.ResetFight();
            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            player.Teleport(respawn.position, 1);
            player.Health.ResetHealth();
            UpdateObjective();

            Hud.FadeTo(0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.3f);
            flow.InputLocked = false;
            Hud.Pip(Losses == 1 ? "Watch the glow: cyan means a bubble, red means it's about to lunge!" : "You've got this. Hit the bubbles back!", 4f);
            Retrying = false;
        }
    }
}
