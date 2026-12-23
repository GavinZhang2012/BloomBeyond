using UnityEngine;
#if BB_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BloomBeyond.Core
{
    /// <summary>
    /// One place to read keyboard and mouse input.
    ///
    /// Unity has TWO input systems: the old "Input Manager" (Input.GetKey...) and the
    /// newer "Input System" package. Which one is on depends on
    /// Project Settings > Player > Active Input Handling. This helper works with either,
    /// so the rest of the game never has to care. (Godot only has one: Input.is_action_pressed.)
    ///
    /// The "#if" lines are compile-time switches, like Godot's OS.has_feature(), but they
    /// decide which code is even compiled. BB_INPUT_SYSTEM is defined automatically
    /// (see BloomBeyond.Runtime.asmdef) when the Input System package is installed.
    /// </summary>
    public static class InputHelper
    {
#if BB_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        // ---------------- New Input System ----------------
        private static Keyboard Kb => Keyboard.current;
        private static Mouse Ms => Mouse.current;

        public static Vector2 Move
        {
            get
            {
                if (Kb == null) return Vector2.zero;
                float x = (Kb.dKey.isPressed || Kb.rightArrowKey.isPressed ? 1f : 0f)
                        - (Kb.aKey.isPressed || Kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (Kb.wKey.isPressed || Kb.upArrowKey.isPressed ? 1f : 0f)
                        - (Kb.sKey.isPressed || Kb.downArrowKey.isPressed ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public static Vector2 LookDelta => Ms != null ? Ms.delta.ReadValue() * 0.05f : Vector2.zero;
        public static bool SprintHeld => Kb != null && Kb.leftShiftKey.isPressed;
        public static bool JumpPressed => Kb != null && Kb.spaceKey.wasPressedThisFrame;
        public static bool InteractPressed => Kb != null && Kb.eKey.wasPressedThisFrame;
        public static bool CycleSeedPressed => Kb != null && Kb.qKey.wasPressedThisFrame;
        public static bool CycleHarvestPressed => Kb != null && Kb.rKey.wasPressedThisFrame;
        public static bool JournalPressed => Kb != null && Kb.tabKey.wasPressedThisFrame;
        public static bool EscapePressed => Kb != null && Kb.escapeKey.wasPressedThisFrame;
        public static bool ClickPressed => Ms != null && Ms.leftButton.wasPressedThisFrame;
        public static float ScrollDelta => Ms != null ? Ms.scroll.ReadValue().y : 0f;

        /// <summary>Returns 0-8 if a number key 1-9 was pressed this frame, otherwise -1.</summary>
        public static int NumberKeyPressed
        {
            get
            {
                if (Kb == null) return -1;
                for (int i = 0; i < 9; i++)
                    if (Kb[Key.Digit1 + i].wasPressedThisFrame) return i;
                return -1;
            }
        }

        /// <summary>True on the frame F1..F12 (n = 1..12) is pressed.</summary>
        public static bool FunctionKeyPressed(int n) => Kb != null && n >= 1 && n <= 12 && Kb[Key.F1 + (n - 1)].wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        // ---------------- Old Input Manager ----------------
        public static Vector2 Move =>
            Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);

        public static Vector2 LookDelta => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static bool SprintHeld => Input.GetKey(KeyCode.LeftShift);
        public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);
        public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);
        public static bool CycleSeedPressed => Input.GetKeyDown(KeyCode.Q);
        public static bool CycleHarvestPressed => Input.GetKeyDown(KeyCode.R);
        public static bool JournalPressed => Input.GetKeyDown(KeyCode.Tab);
        public static bool EscapePressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool ClickPressed => Input.GetMouseButtonDown(0);
        public static float ScrollDelta => Input.mouseScrollDelta.y;

        public static int NumberKeyPressed
        {
            get
            {
                for (int i = 0; i < 9; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
                return -1;
            }
        }

        public static bool FunctionKeyPressed(int n) => n >= 1 && n <= 12 && Input.GetKeyDown(KeyCode.F1 + (n - 1));

#else
        // ---------------- No usable input backend ----------------
        // Happens if Active Input Handling is "Input System (New)" but the package isn't installed.
        // Fix: Window > Package Manager > Unity Registry > Input System > Install.
        public static Vector2 Move => Vector2.zero;
        public static Vector2 LookDelta => Vector2.zero;
        public static bool SprintHeld => false;
        public static bool JumpPressed => false;
        public static bool InteractPressed => false;
        public static bool CycleSeedPressed => false;
        public static bool CycleHarvestPressed => false;
        public static bool JournalPressed => false;
        public static bool EscapePressed => false;
        public static bool ClickPressed => false;
        public static float ScrollDelta => 0f;
        public static int NumberKeyPressed => -1;
        public static bool FunctionKeyPressed(int n) => false;
#endif
    }
}
