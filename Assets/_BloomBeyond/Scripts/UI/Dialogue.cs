using System;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.UI
{
    /// <summary>
    /// Plays a conversation one line at a time in the HUD's dialogue box.
    /// E / Enter / Space shows the whole line (if it's still typing), then goes to the next one.
    /// Player input is locked while it runs. Lives on the persistent GameFlow object.
    ///
    ///   Dialogue.Play("Elder Ribbit", Hud.Mint, new[] { "Hello!", "Find my lanterns." }, () => Debug.Log("done"));
    /// </summary>
    public class Dialogue : MonoBehaviour
    {
        private static Dialogue instance;

        private string speaker;
        private Color color;
        private string[] lines;
        private int index;
        private Action onDone;
        private bool chimes;
        private int startedFrame;
        private bool lockedBefore;

        public static bool Active => instance != null && instance.lines != null;

        private void Awake() => instance = this;

        /// <param name="chimes">Play a musical note per line (the Whisper-Ring birds talk in chimes).</param>
        public static void Play(string speaker, Color color, string[] lines, Action onDone = null, bool chimes = false)
        {
            if (instance == null || lines == null || lines.Length == 0) { onDone?.Invoke(); return; }
            GameFlow flow = GameFlow.Ensure();
            instance.lockedBefore = Active ? instance.lockedBefore : flow.InputLockFlag;
            flow.InputLocked = true;
            instance.speaker = speaker;
            instance.color = color;
            instance.lines = lines;
            instance.index = 0;
            instance.onDone = onDone;
            instance.chimes = chimes;
            instance.startedFrame = Time.frameCount;
            instance.ShowLine();
        }

        /// <summary>Ends the conversation without calling its onDone (scene changes).</summary>
        public static void Stop()
        {
            if (instance == null || instance.lines == null) return;
            instance.lines = null;
            instance.onDone = null;
            Hud.HideDialogue();
        }

        /// <summary>Skips to the end of the conversation, still calling its onDone (automated test).</summary>
        public static void Finish()
        {
            if (instance == null || instance.lines == null) return;
            instance.index = instance.lines.Length - 1;
            instance.EndConversation();
        }

        private void ShowLine()
        {
            Hud.ShowDialogue(speaker, TouchControls.Reword(lines[index]), color);   // (Phones: key names become button names.)
            if (chimes)
            {
                float[] scale = { 1f, 1.122f, 1.26f, 1.335f, 1.498f, 1.682f };
                Sfx.Play(SfxType.Chime, 0.35f, scale[(index * 3 + lines[index].Length) % scale.Length]);
            }
            else Sfx.Play(SfxType.Talk, 0.3f, 0.9f + (speaker.Length % 5) * 0.08f);
        }

        private void Update()
        {
            if (lines == null || Time.frameCount == startedFrame) return;
            if (!(InputHelper.MenuConfirmPressed || InputHelper.AttackPressed)) return;
            if (Hud.MenuOpen || (GameFlow.Instance != null && GameFlow.Instance.Paused)) return;

            if (Hud.DialogueTyping) { Hud.FinishTyping(); return; }

            index++;
            if (index < lines.Length) { ShowLine(); return; }
            EndConversation();
        }

        private void EndConversation()
        {
            Action done = onDone;
            lines = null;
            onDone = null;
            Hud.HideDialogue();
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = lockedBefore;
            flow.BlockInputThisFrame();   // This E press must not also re-open the conversation.
            done?.Invoke();
        }
    }
}
