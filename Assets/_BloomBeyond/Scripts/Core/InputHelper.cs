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
    ///   Move        A / D  (or arrows)        W / S also used for "up / down"
    ///   Jump        Space  (hold = higher); in the side view W / Up arrow too
    ///   J           Rush combo (tap repeatedly; reflects shots; Down + J in the air = pogo). Left click too.
    ///   K           Seed Shot (hold K, or Down + K, for a Bloom Beam)
    ///   L           Vanish Strike (heavy, breaks armor)
    ///   Shift       Flash-Step dash (right after an L hit: chase the enemy)
    ///   I / U       hold = charge the Bloom Gauge, tap when full = Star-Bloom Burst
    ///   ;           Bloom Supernova, the ultimate skill (K, L and ; have cooldowns, shown on the HUD)
    ///   Interact    E          Retry  R      Confirm  E / Enter      Pause  Esc
    ///   Look (planets)  mouse
    /// Locked moves are checked by PlayerSkills, not here.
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
        public static bool KiPressed => Down(Key.K);
        public static bool KiHeld => Kb != null && Kb.kKey.isPressed;
        public static bool HeavyPressed => Down(Key.L);
        public static bool AuraPressed => Down(Key.I) || Down(Key.U);
        public static bool AuraHeld => Held(Key.I, Key.U);
        public static bool UltimatePressed => Down(Key.Semicolon);
        public static bool NectarPressed => Down(Key.H);
        public static bool DashPressed => Down(Key.LeftShift) || Down(Key.RightShift);
        public static bool InteractPressed => Down(Key.E);
        public static bool ConfirmPressed => Down(Key.E) || Down(Key.Enter) || Down(Key.NumpadEnter);
        public static bool RetryPressed => Down(Key.R);
        public static bool EscapePressed => Down(Key.Escape);
        public static bool UpPressed => Down(Key.W) || Down(Key.UpArrow);
        public static bool UpHeld => Held(Key.W, Key.UpArrow);
        public static bool DownPressed => Down(Key.S) || Down(Key.DownArrow);
        public static bool MenuConfirmPressed => ConfirmPressed || Down(Key.Space);

        public static bool AimUp => UpHeld;

        /// <summary>True on the frame F1..F12 (n = 1..12) is pressed.</summary>
        public static bool FunctionKeyPressed(int n) => Kb != null && n >= 1 && n <= 12 && Kb[Key.F1 + (n - 1)].wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        // ---------------- Old Input Manager ----------------

        // Tabbing out: Windows often never delivers the key-up of a key held while switching away, so the game would
        // think it is still held (the hero walks on by himself). After any focus change, a key only counts as held
        // once it has been pressed again.
        private static int focusEpoch;
        private static readonly System.Collections.Generic.Dictionary<KeyCode, int> pressedIn = new System.Collections.Generic.Dictionary<KeyCode, int>();
        private static bool hooked;

        private static void Hook()
        {
            if (hooked) return;
            hooked = true;
            Application.focusChanged += _ => { focusEpoch++; Input.ResetInputAxes(); };
        }

        private static bool Key(KeyCode k)
        {
            Hook();
            if (!Application.isFocused) return false;
            if (Input.GetKeyDown(k)) pressedIn[k] = focusEpoch;
            if (!Input.GetKey(k)) return false;
            return focusEpoch == 0 || (pressedIn.TryGetValue(k, out int e) && e == focusEpoch);
        }

        /// <summary>
        /// GetKeyDown that also notes the press for Key(): a held check (KiHeld, AuraHeld...) is often first polled a
        /// frame AFTER the press (only once the move has started), and would otherwise miss it after a focus change.
        /// </summary>
        private static bool Down(KeyCode k)
        {
            Hook();
            if (!Input.GetKeyDown(k)) return false;
            pressedIn[k] = focusEpoch;
            return true;
        }

        private static float Axis(KeyCode pos, KeyCode posAlt, KeyCode neg, KeyCode negAlt) =>
            (Key(pos) || Key(posAlt) ? 1f : 0f) - (Key(neg) || Key(negAlt) ? 1f : 0f);

        // Every line also reads the on-screen controls (TouchControls: phones), so the whole game plays by touch too.
        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(
            Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
            Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow)) + TouchControls.Stick, 1f);

        // With touch on, a finger also moves the "mouse": only the drag-to-look area turns the camera, and only the J button attacks.
        public static Vector2 LookDelta => TouchControls.Enabled ? TouchControls.Look : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static bool SprintHeld => Key(KeyCode.LeftShift) || TouchControls.Held(TouchButton.Sprint) || TouchControls.Held(TouchButton.Dash);
        public static bool JumpPressed => Down(KeyCode.Space) || TouchControls.Down(TouchButton.Jump);
        public static bool JumpHeld => Key(KeyCode.Space) || TouchControls.Held(TouchButton.Jump);
        public static bool AttackPressed => Down(KeyCode.J) || (!TouchControls.Enabled && Input.GetMouseButtonDown(0)) || TouchControls.Down(TouchButton.Attack);
        public static bool KiPressed => Down(KeyCode.K) || TouchControls.Down(TouchButton.Ki);
        public static bool KiHeld => Key(KeyCode.K) || TouchControls.Held(TouchButton.Ki);
        public static bool HeavyPressed => Down(KeyCode.L) || TouchControls.Down(TouchButton.Heavy);
        public static bool AuraPressed => Down(KeyCode.I) || Down(KeyCode.U) || TouchControls.Down(TouchButton.Aura);
        public static bool AuraHeld => Key(KeyCode.I) || Key(KeyCode.U) || TouchControls.Held(TouchButton.Aura);
        public static bool UltimatePressed => Down(KeyCode.Semicolon) || TouchControls.Down(TouchButton.Ultimate);
        public static bool NectarPressed => Down(KeyCode.H) || TouchControls.Down(TouchButton.Nectar);
        public static bool DashPressed => Down(KeyCode.LeftShift) || Down(KeyCode.RightShift) || TouchControls.Down(TouchButton.Dash);
        public static bool InteractPressed => Down(KeyCode.E) || TouchControls.Down(TouchButton.Interact);
        public static bool ConfirmPressed => Down(KeyCode.E) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter) ||
            TouchControls.Down(TouchButton.Interact) || TouchControls.Down(TouchButton.Continue) || TouchControls.Tapped;
        public static bool RetryPressed => Down(KeyCode.R) || TouchControls.Down(TouchButton.Retry);
        public static bool EscapePressed => Down(KeyCode.Escape) || TouchControls.Down(TouchButton.Pause);
        public static bool UpPressed => Down(KeyCode.W) || Down(KeyCode.UpArrow);
        public static bool UpHeld => Key(KeyCode.W) || Key(KeyCode.UpArrow);
        public static bool DownPressed => Down(KeyCode.S) || Down(KeyCode.DownArrow);
        public static bool MenuConfirmPressed => ConfirmPressed || Down(KeyCode.Space);
        /// <summary>Up for combos (Up + J): the keys, or the stick pushed well up.</summary>
        public static bool AimUp => UpHeld || TouchControls.Stick.y > 0.6f;

        public static bool FunctionKeyPressed(int n) => n >= 1 && n <= 12 && Down(KeyCode.F1 + (n - 1));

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
        public static bool KiPressed => false;
        public static bool KiHeld => false;
        public static bool HeavyPressed => false;
        public static bool AuraPressed => false;
        public static bool AuraHeld => false;
        public static bool UltimatePressed => false;
        public static bool DashPressed => false;
        public static bool InteractPressed => false;
        public static bool ConfirmPressed => false;
        public static bool RetryPressed => false;
        public static bool EscapePressed => false;
        public static bool UpPressed => false;
        public static bool UpHeld => false;
        public static bool DownPressed => false;
        public static bool MenuConfirmPressed => false;
        public static bool AimUp => false;
        public static bool FunctionKeyPressed(int n) => false;
#endif
    }
}
