using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.UI;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Save keys, plus testing shortcuts that only work in the Editor or a Development Build
    /// (Debug.isDebugBuild). They make it quick to test late-game features.
    ///   F5 save, F9 load
    ///   F2 +500 credits   F3 +1 Gardener Level   F4 finish growing every pot
    ///   F6 +1 friendship Leaf on every planet   F7 skip to the next day
    ///   F8 +3 seeds of every plant              F10 delete save & restart
    /// </summary>
    public class DevCheats : MonoBehaviour
    {
        private void Update()
        {
            Game g = Game.Instance;
            if (g == null) return;

            if (InputHelper.FunctionKeyPressed(5)) { g.Saves.Save(); Hud.Toast("Game saved.", Hud.Mint); }
            if (InputHelper.FunctionKeyPressed(9))
            {
                if (g.Saves.Load()) Hud.Toast("Game loaded.", Hud.Mint);
                else Hud.Toast("No save file yet.", Hud.Coral);
            }

            if (!Debug.isDebugBuild) return;

            if (InputHelper.FunctionKeyPressed(2)) { g.Progress.AddCredits(500); Hud.Toast("[Dev] +500 credits", Hud.Coral); }
            if (InputHelper.FunctionKeyPressed(3)) { g.Progress.AddXP(g.Progress.XPToNextLevel - g.Progress.XP); }
            if (InputHelper.FunctionKeyPressed(4))
            {
                foreach (PlanterPot pot in FindObjectsByType<PlanterPot>()) pot.DebugGrow();
                Hud.Toast("[Dev] All pots fully grown", Hud.Coral);
            }
            if (InputHelper.FunctionKeyPressed(6)) { g.Reputation.DevAddLeafEverywhere(); Hud.Toast("[Dev] +1 Leaf everywhere", Hud.Coral); }
            if (InputHelper.FunctionKeyPressed(7)) { g.Clock.AdvanceDay(); }
            if (InputHelper.FunctionKeyPressed(8))
            {
                foreach (PlantData p in Game.Db.Plants)
                    if (p != null && !p.IsStarSeed) g.Inventory.AddSeeds(new PlantKey(p), 3);
                Hud.Toast("[Dev] +3 seeds of every plant", Hud.Coral);
            }
            if (InputHelper.FunctionKeyPressed(10))
            {
                g.Saves.DeleteSave();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}
