using System;
using BloomBeyond.Core;

namespace BloomBeyond.UI
{
    /// <summary>
    /// The Settings tab (from the title screen and the pause menu): sound on/off, music volume, effects volume,
    /// cinematic cutscenes on/off, flashing effects (full or reduced), graphics and fullscreen / window.
    /// Picking a row changes it right away (you hear the difference) and the menu stays open on that row.
    /// </summary>
    public static class SettingsMenu
    {
        public static void Show(Action onBack, int selected = 0)
        {
            string[] items =
            {
                "Sound: " + (GameSettings.SoundOn ? "ON" : "OFF"),
                "Music: " + GameSettings.Percent(GameSettings.MusicStep),
                "Sound effects: " + GameSettings.Percent(GameSettings.SfxStep),
                "Cinematic cutscenes: " + (GameSettings.Cinematics ? "ON" : "OFF"),
                "Flashing effects: " + (GameSettings.ReduceFlashing ? "REDUCED" : "FULL"),
                "Graphics: " + GraphicsQuality.Label(),
                "Screen: " + DisplayMode.Label() + "   (F11)",
                "Back",
            };
            bool[] disabled = { false, !GameSettings.SoundOn, !GameSettings.SoundOn, false, false, false, UnityEngine.Application.isMobilePlatform, false };
            Hud.ShowMenu("SETTINGS", "E / Enter changes a setting   ·   Esc goes back", items, i =>
            {
                switch (i)
                {
                    case 0: GameSettings.ToggleSound(); break;
                    case 1: GameSettings.CycleMusic(); break;
                    case 2: GameSettings.CycleSfx(); break;
                    case 3: GameSettings.ToggleCinematics(); break;
                    case 4: GameSettings.ToggleReduceFlashing(); break;
                    case 5: GraphicsQuality.Cycle(); break;
                    case 6: DisplayMode.Toggle(); break;
                    default: onBack?.Invoke(); return;
                }
                Sfx.Play(SfxType.Select, 0.5f);   // A sample at the new effects volume.
                Show(onBack, i);
            }, onBack, selected, disabled);
        }
    }
}
