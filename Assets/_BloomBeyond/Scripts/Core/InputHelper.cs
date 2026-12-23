using UnityEngine;
#if BB_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BloomBeyond.Core
{
    /// <summary>
    /// One place to read keyboard and mouse input.
    ///
    /// Unity has TWO input systems: the old "Input Manager" (Input.GetKey...) and the newer
    /// "Input System" package. Which one is on depends on Project Settings > Player > Active Input
    /// Handling. This helper works with either, so the rest of the game never has to care.
    /// (Godot: Input.is_action_pressed(), with the actions defined in code here instead of a menu.)
    ///
    /// CONTROLS (kept simple on purpose, easy to change here):
    ///   Move        A / D  (or arrows)        W / S also used for "up / down" (S + attack in air = down-strike)
    ///   Jump        Space  (hold = higher); in boss arenas W / Up arrow too
    ///   Attack      J  or  left mouse
    ///   Dash        Left Shift  or  K         (locked until you earn it)
    ///   Interact    E          Retry  R      Confirm  E / Enter      Pause  Esc
    ///   Look (planets)  mouse
    /// </summary>
    public static class InputHelper
    {
#if BB_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        // ---------------- New Input System ----------------
        private static Keyboard Kb => Keyboard.current;
        private static Mouse Ms => Mouse.current;

        private static bool Held(Key a, Key b) => Kb != null && (Kb[a].isPressed || Kb[b].isPressed);
        private static bool Down(Key a) => Kb != null && Kb[a].wasPressedThisFrame;

        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(
            (Held(Key.D, Key.RightArrow) ? 1f : 0f) - (Held(Key.A, Key.LeftArrow) ? 1f : 0f),
            (Held(Key.W, Key.UpArrow) ? 1f : 0f) - (Held(Key.S, Key.DownArrow) ? 1f : 0f)), 1f);

        public static Vector2 LookDelta => Ms != null ? Ms.delta.ReadValue() * 0.05f : Vector2.zero;
        public static bool SprintHeld => Kb != null && Kb.leftShiftKey.isPressed;
        public static bool JumpPressed => Down(Key.Space);
        public static bool JumpHeld => Kb != null && Kb.spaceKey.isPressed;
        public static bool AttackPressed => Down(Key.J) || (Ms != null && Ms.leftButton.wasPressedThisFrame);
        public static bool DashPressed => Down(Key.LeftShift) || Down(Key.K);
        public static bool InteractPressed => Down(Key.E);
        public static bool ConfirmPressed => Down(Key.E) || Down(Key.Enter) || Down(Key.NumpadEnter);
        public static bool RetryPressed => Down(Key.R);
        public static bool EscapePressed => Down(Key.Escape);
        public static bool UpPressed => Down(Key.W) || Down(Key.UpArrow);
        public static bool UpHeld => Held(Key.W, Key.UpArrow);
        public static bool DownPressed => Down(Key.S) || Down(Key.DownArrow);
        public static bool MenuConfirmPressed => ConfirmPressed || Down(Key.Space);

        /// <summary>True on the frame F1..F12 (n = 1..12) is pressed.</summary>
        public static bool FunctionKeyPressed(int n) => Kb != null && n >= 1 && n <= 12 && Kb[Key.F1 + (n - 1)].wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        // ---------------- Old Input Manager ----------------
        private static float Axis(KeyCode pos, KeyCode posAlt, KeyCode neg, KeyCode negAlt) =>
            (Input.GetKey(pos) || Input.GetKey(posAlt) ? 1f : 0f) - (Input.GetKey(neg) || Input.GetKey(negAlt) ? 1f : 0f);

        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(
            Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
            Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow)), 1f);

        public static Vector2 LookDelta => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static bool SprintHeld => Input.GetKey(KeyCode.LeftShift);
        public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);
        public static bool JumpHeld => Input.GetKey(KeyCode.Space);
        public static bool AttackPressed => Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0);
        public static bool DashPressed => Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.K);
        public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);
        public static bool ConfirmPressed => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        public static bool RetryPressed => Input.GetKeyDown(KeyCode.R);
        public static bool EscapePressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool UpPressed => Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        public static bool UpHeld => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        public static bool DownPressed => Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        public static bool MenuConfirmPressed => ConfirmPressed || Input.GetKeyDown(KeyCode.Space);

        public static bool FunctionKeyPressed(int n) => n >= 1 && n <= 12 && Input.GetKeyDown(KeyCode.F1 + (n - 1));

#else
        // ---------------- No usable input backend ----------------
        // Happens if Active Input Handling is "Input System (New)" but the package isn't installed.
        // Fix: Window > Package Manager > Unity Registry > Input System > Install.
        public static Vector2 Move => Vector2.zero;
        public static Vector2 LookDelta => Vector2.zero;
        public static bool SprintHeld => false;
        public static bool JumpPressed => false;
        public static bool JumpHeld => false;
        public static bool AttackPressed => false;
        public static bool DashPressed => false;
        public static bool InteractPressed => false;
        public static bool ConfirmPressed => false;
        public static bool RetryPressed => false;
        public static bool EscapePressed => false;
        public static bool UpPressed => false;
        public static bool UpHeld => false;
        public static bool DownPressed => false;
        public static bool MenuConfirmPressed => false;
        public static bool FunctionKeyPressed(int n) => false;
#endif
    }
}
