using UnityEngine;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.Level;
using BloomBeyond.UI;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Test course (Scenes/Test/TestRoom_Phase1): every move is unlocked for this scene only.
    /// Left to right: practice dummies + a Moss Slime + a Spit-Frog, a bouncy mushroom up to a ledge
    /// with a secret crystal stash, a cracked wall (K / L), an ambush gate, then the Star-Seed.
    /// Grab it and head back to the ship on the far left; a challenger jumps you on the way.
    /// Open it from the menu: Bloom Beyond > Open Test Room, then press Play.
    ///
    /// Keys: R = reset   F1 = full health   F4 = god mode   F7 = fill the Bloom Gauge
    /// </summary>
    public class TestRoom : MonoBehaviour
    {
        [SerializeField] private PlayerController2D player;
        [Tooltip("The practice mobs at the start (optional to beat).")]
        [SerializeField] private Mob[] mobs;
        [SerializeField] private LevelGoal goal;
        [SerializeField] private LevelExit exit;

        private BloomGauge gauge;
        private bool knockedOut, godMode;
        private float startTime;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = false;
            PlayerSkills.SandboxAll = true;   // Everything on, for this scene only.

            player.Health.SetMax(flow.MaxHearts);
            gauge = player.GetComponent<PlayerCombat>().Gauge;
            startTime = Time.time;

            Hud.TrackPlayer(player.Health);
            Hud.TrackGauge(gauge);
            Hud.ShowSkills(true);
            Hud.ShowCounters(true);
            Hud.Banner("TEST COURSE", "Every move unlocked (just here). Grab the Star-Seed, then get back to the ship!", 3.5f, Hud.Mint);
            Hud.ShowControls(ArenaManager.ControlsHint() + "\nR reset   F1 heal   F4 god mode   F7 fill gauge", 40f);
            Hud.Pip("Warm up on the dummies, then head right!", 4f);

            int left = 0;
            foreach (Mob m in mobs)
                if (m != null)
                {
                    left++;
                    m.Health.Died += () => { if (--left == 0) Hud.Toast("Practice mobs cleared!", Hud.Gold); };
                }
            if (goal != null) goal.Reached += () => Hud.SetObjective("← Head back to the ship (far left)");
            if (exit != null) exit.Completed += Finish;
            player.Health.Died += () => { knockedOut = true; Hud.Banner("KNOCKED OUT", "Press R to reset the course", 0f, Hud.Coral); };
            Hud.SetObjective("Find the Star-Seed (far right) →");
        }

        private void OnDestroy() => PlayerSkills.SandboxAll = false;

        private void Finish()
        {
            float t = Time.time - startTime;
            Hud.SetObjective("Course clear! Press R to run it again");
            Hud.Banner("COURSE CLEAR!", $"Time: {Mathf.FloorToInt(t / 60f)}:{t % 60f:00.0}", 4f, Hud.Gold);
            Hud.Pip("Back on board. That was fun!", 4f);
        }

        private void Update()
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null || flow.Paused || SceneLoader.Busy) return;

            if (InputHelper.RetryPressed) { SceneLoader.Reload(); return; }
            if (knockedOut) return;
            if (InputHelper.FunctionKeyPressed(1)) { player.Health.ResetHealth(); Hud.Toast("Full health"); }
            if (InputHelper.FunctionKeyPressed(4))
            {
                godMode = !godMode;
                player.Health.Invincible = godMode;
                Hud.Toast($"God mode {(godMode ? "on" : "off")}");
            }
            if (InputHelper.FunctionKeyPressed(7)) { gauge.Add(BloomGauge.Max); Hud.Toast("Bloom Gauge full"); }
            if (godMode && !player.IsDashing) player.Health.Invincible = true;   // The dash turns it off when it ends.
        }
    }
}
