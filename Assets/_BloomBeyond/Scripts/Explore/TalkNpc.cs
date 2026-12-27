using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// An alien you can talk to (E). What they say depends on how far along the planet you are:
    /// before the objective is done, after it's done (the way is open), and after the boss is beaten.
    /// They turn to face you while talking.
    /// </summary>
    public class TalkNpc : MonoBehaviour, IInteractable
    {
        [SerializeField] private string speaker = "Alien";
        [SerializeField] private Color color = new Color(0.55f, 1f, 0.8f);
        [SerializeField, TextArea(2, 4)] private string[] lines = { "Hello, botanist!" };
        [SerializeField, TextArea(2, 4)] private string[] linesWhenOpen = new string[0];
        [SerializeField, TextArea(2, 4)] private string[] linesWhenCleared = new string[0];
        [Tooltip("Optional: once THIS level is cleared (any chapter, e.g. \"F\" or \"2F\"), say linesLater instead. Lets old friends react to the story.")]
        [SerializeField] private string laterLevel = "";
        [SerializeField, TextArea(2, 4)] private string[] linesLater = new string[0];
        [Tooltip("A second, even later stage (e.g. after the Chapter 2 finale).")]
        [SerializeField] private string latestLevel = "";
        [SerializeField, TextArea(2, 4)] private string[] linesLatest = new string[0];
        [Tooltip("Talks in musical chimes (Whisper-Ring birds).")]
        [SerializeField] private bool chimes;

        private Quaternion baseRotation;
        private Quaternion wantRotation;
        private Combat.Rigs.NpcLife life;   // A wandering villager: it does its own facing and talk gestures.

        private void Awake()
        {
            baseRotation = transform.rotation;
            wantRotation = baseRotation;
        }

        private bool Wanders => life != null || (life = GetComponent<Combat.Rigs.NpcLife>()) != null;

        public string GetPrompt(PlayerInteractor player) => $"[E] Talk to {speaker}";

        public void Interact(PlayerInteractor player)
        {
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) wantRotation = Quaternion.LookRotation(to);

            PlanetStage stage = PlanetStage.Instance;
            string[] say = lines;
            bool cleared = stage != null && GameFlow.Instance.IsCleared(stage.LevelId);
            if (cleared && linesWhenCleared.Length > 0) say = linesWhenCleared;
            else if (stage != null && stage.Open && linesWhenOpen.Length > 0) say = linesWhenOpen;
            if (linesLatest.Length > 0 && latestLevel.Length > 0 && GameFlow.Instance.IsCleared(latestLevel)) say = linesLatest;
            else if (linesLater.Length > 0 && laterLevel.Length > 0 && GameFlow.Instance.IsCleared(laterLevel)) say = linesLater;

            // Gesture while talking (wandering villagers already do: NpcLife holds Talk during dialogue).
            Combat.Rigs.FolkRig rig = Wanders ? null : GetComponentInChildren<Combat.Rigs.FolkRig>();
            if (rig != null) rig.Hold(Combat.Rigs.FolkAct.Talk);
            Dialogue.Play(speaker, color, say, () =>
            {
                wantRotation = baseRotation;
                if (rig != null) rig.Hold(Combat.Rigs.FolkAct.Idle);
            }, chimes);
        }

        private void Update()
        {
            // A wandering villager turns itself (to walk, and to face you); turning it back here made it walk sideways.
            if (Wanders) return;
            // An eased turn (about 0.3 s) instead of a snap.
            transform.rotation = Quaternion.Slerp(transform.rotation, wantRotation, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
