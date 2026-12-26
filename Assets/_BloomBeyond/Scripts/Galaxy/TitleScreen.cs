using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>The title screen menu: Continue / New Game / Quit.</summary>
    public class TitleScreen : MonoBehaviour
    {
        private void Start()
        {
            GameFlow.Ensure().InputLocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Invoke(nameof(ShowMain), 0.6f);
        }

        private static bool HasProgress
        {
            get
            {
                SaveData d = GameFlow.Instance.Data;
                return GameFlow.SaveExists && (d.introSeen || d.clearedLevels.Count > 0 || d.coins > 0);
            }
        }

        private void ShowMain()
        {
            GameFlow flow = GameFlow.Instance;
            string sub = "A little botanist's space adventure";
            if (HasProgress)
                sub += $"\nPower Cores {flow.PowerCores}/{Levels.MainLevelCount}" +
                       (Levels.ChapterUnlocked(2) ? $"  ·  Verdant Seeds {flow.VerdantSeeds}/{Levels.MainLevelsIn(2)}" : "") +
                       $"  ·  Star-shards {flow.Data.starShards}/{Levels.TotalShards}  ·  Coins {flow.Data.coins}";

            if (HasProgress)
                Hud.ShowMenu("BLOOM BEYOND", sub, new[] { "Continue", "New Game", "Settings", "Quit" }, i =>
                {
                    if (i == 0) Continue();
                    else if (i == 1) ConfirmNew();
                    else if (i == 2) UI.SettingsMenu.Show(ShowMain);
                    else PauseMenu.Quit();
                }, null, 0, null, true);
            else
                Hud.ShowMenu("BLOOM BEYOND", sub, new[] { "New Game", "Settings", "Quit" }, i =>
                {
                    if (i == 0) StartNew();
                    else if (i == 1) UI.SettingsMenu.Show(ShowMain);
                    else PauseMenu.Quit();
                }, null, 0, null, true);
        }

        private void ConfirmNew()
        {
            Hud.ShowMenu("START OVER?", "Your saved progress will be erased.", new[] { "Yes, start a new game", "No, go back" }, i =>
            {
                if (i == 0) StartNew();
                else ShowMain();
            }, ShowMain, 1);
        }

        private static void Continue()
        {
            SceneLoader.Load(Levels.HomeGalaxy);   // The sector you were last in.
        }

        private static void StartNew()
        {
            GameFlow.Instance.NewGame();
            // Cutscene #1: the Hollow Core shatters into the three Star-Seeds. Skip returns straight to the game.
            // Then the illustrated story slides (Story/StoryIntroDirector), which go on to the Galaxy Map.
            CutscenePlayer.Play("intro.mp4", () => Story.StoryIntroDirector.Play(Levels.GalaxyScene));
        }
    }
}
