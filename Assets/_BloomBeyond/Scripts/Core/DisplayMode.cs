using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Fullscreen or a window (PC). Settings > Screen, or F11 any time (Alt+Enter works too).
    /// Unity remembers the last choice by itself between launches. Phones are always full screen.
    /// </summary>
    public static class DisplayMode
    {
        public static bool Fullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        public static string Label() => Fullscreen ? "FULLSCREEN" : "WINDOW";

        public static void Toggle()
        {
            if (Application.isMobilePlatform) return;
            if (Fullscreen)
            {
                Resolution d = Screen.currentResolution;
                int h = Mathf.Min(1080, Mathf.RoundToInt(d.height * 0.8f));
                Screen.SetResolution(Mathf.RoundToInt(h * 16f / 9f), h, FullScreenMode.Windowed);   // A comfy window, 16:9.
            }
            else
            {
                Resolution d = Screen.currentResolution;   // (In a window this is the desktop's size.)
                Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow);
            }
        }
    }
}
