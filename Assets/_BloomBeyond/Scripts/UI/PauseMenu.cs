using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.Core;

namespace BloomBeyond.UI
{
    /// <summary>
    /// Esc pauses the game anywhere except the title and ending screens, with options that
    /// depend on where you are (retry a fight, go back to the planet, the galaxy map, the title...).
    /// Lives on the persistent GameFlow object.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private readonly List<System.Action> actions = new List<System.Action>();

        private void Update()
        {
            if (InputHelper.FunctionKeyPressed(11)) DisplayMode.Toggle();   // F11: fullscreen / window, anywhere.
            GameFlow flow = GameFlow.Instance;
            if (flow == null || flow.Paused || Hud.MenuOpen || Hud.MenuJustClosed || Dialogue.Active || SceneLoader.Busy) return;   // (JustClosed: that Esc backed out of a menu.)
            if (!InputHelper.EscapePressed) return;

            string scene = SceneManager.GetActiveScene().name;
            if (scene == Levels.TitleScene || Levels.IsEndingScene(scene)) return;
            Open(scene);
        }

        /// <summary>Tabbing out mid-game pauses it (nothing happens behind your back; Resume when you're back).</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (focused || Application.isBatchMode) return;   // (Batch-mode test runs never have focus.)
            GameFlow flow = GameFlow.Instance;
            if (flow == null || flow.Paused || Hud.MenuOpen || Dialogue.Active || SceneLoader.Busy) return;
            string scene = SceneManager.GetActiveScene().name;
            if (scene == Levels.TitleScene || Levels.IsEndingScene(scene)) return;
            Open(scene);
        }

        private void Open(string scene)
        {
            GameFlow flow = GameFlow.Instance;
            flow.Paused = true;
            Sfx.Play(SfxType.Select, 0.4f);

            var items = new List<string>();
            actions.Clear();
            void Item(string label, System.Action action) { items.Add(label); actions.Add(action); }

            Item("Resume", null);
            LevelInfo level = Levels.ByScene(scene);
            if (Levels.IsArenaScene(scene))
            {
                Item("Retry the fight", SceneLoader.Reload);
                if (level != null) Item($"Back to {level.Title}", () => SceneLoader.Load(level.PlanetScene));
                Item("Galaxy map", () => SceneLoader.Load(level != null ? level.GalaxyScene : Levels.GalaxyScene));
            }
            else if (Levels.IsPlanetScene(scene))
            {
                Item("Return to the ship (galaxy map)", () => SceneLoader.Load(level != null ? level.GalaxyScene : Levels.GalaxyScene));
            }
            Item("Settings", () => { flow.Paused = true; SettingsMenu.Show(() => Open(scene)); });
            Item("Quit to title", () => SceneLoader.Load(Levels.TitleScene));
            Item("Quit game", Quit);

            string sub = level != null ? $"{level.Label}  ·  {level.Title}" : "Galaxy map";
            Hud.ShowMenu("PAUSED", sub + "\nW/S choose   ·   E / Enter pick   ·   Esc resume", items.ToArray(), Pick, Resume);
        }

        private void Pick(int index)
        {
            Resume();
            actions[index]?.Invoke();
        }

        private static void Resume()
        {
            if (GameFlow.Instance != null) GameFlow.Instance.Paused = false;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
