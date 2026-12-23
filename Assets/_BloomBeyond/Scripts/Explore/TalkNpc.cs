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
        [Tooltip("Talks in musical chimes (Whisper-Ring birds).")]
        [SerializeField] private bool chimes;

        private Quaternion baseRotation;
        private Quaternion wantRotation;

        private void Awake()
        {
            baseRotation = transform.rotation;
            wantRotation = baseRotation;
        }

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

            Dialogue.Play(speaker, color, say, () => wantRotation = baseRotation, chimes);
        }

        private void Update()
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wantRotation, 360f * Time.deltaTime);
        }
    }
}
