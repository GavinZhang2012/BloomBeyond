using System;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A side-quest giver in a 2D room. Stand next to them and press E.
    /// What they say depends on the quest's saved status:
    ///   NotStarted -> 'intro' lines, then the quest becomes Active
    ///   Active     -> 'reminder' lines
    ///   Completed  -> 'thanks' lines the first time after you win, then 'after' lines
    /// They hop and show a "!" while they have something new to say.
    /// </summary>
    public class QuestNpc2D : PlayerZone
    {
        [SerializeField] private string questId = SideQuests.SunkenDojo;
        [SerializeField] private string speaker = "Old Bullfrog Hermit";
        [SerializeField] private Color color = new Color(0.55f, 1f, 0.8f);
        [SerializeField, TextArea(2, 4)] private string[] intro = { "..." };
        [SerializeField, TextArea(2, 4)] private string[] reminder = { "..." };
        [SerializeField, TextArea(2, 4)] private string[] thanks = { "..." };
        [SerializeField, TextArea(2, 4)] private string[] after = { "..." };
        [SerializeField] private Transform visual;
        [Tooltip("A '!' shown above them while they have something new to say.")]
        [SerializeField] private GameObject exclaim;

        public event Action QuestAccepted;
        public string QuestId => questId;

        private Vector3 visualBase;
        private float hopT = 1f;
        private string ThanksFlag => questId + ":thanked";

        protected override void Awake()
        {
            base.Awake();
            if (visual != null) visualBase = visual.localPosition;
        }

        private bool HasNews
        {
            get
            {
                QuestStatus s = SideQuests.Status(questId);
                return s == QuestStatus.NotStarted || (s == QuestStatus.Completed && !StoryFlags.Has(ThanksFlag));
            }
        }

        protected override void OnPlayerStay()
        {
            if (Dialogue.Active) return;
            Hud.SetPrompt($"[E] Talk to {speaker}");
        }

        private void Update()
        {
            if (PlayerInside && !Dialogue.Active && InputHelper.InteractPressed &&
                (GameFlow.Instance == null || !GameFlow.Instance.InputLocked))
                Talk();

            if (exclaim != null) exclaim.SetActive(HasNews && !Dialogue.Active);
            if (visual != null)
            {
                hopT += Time.deltaTime * 3f;
                float hop = hopT < 1f ? Mathf.Sin(hopT * Mathf.PI) * 0.4f : 0f;
                visual.localPosition = visualBase + Vector3.up * hop;
                if (Player != null)   // Look at the player.
                {
                    float yaw = Player.transform.position.x >= transform.position.x ? 120f : 240f;
                    visual.localRotation = Quaternion.RotateTowards(visual.localRotation, Quaternion.Euler(0f, yaw, 0f), 360f * Time.deltaTime);
                }
            }
        }

        public void Talk()
        {
            hopT = 0f;
            switch (SideQuests.Status(questId))
            {
                case QuestStatus.NotStarted:
                    Dialogue.Play(speaker, color, intro, () =>
                    {
                        if (SideQuests.Start(questId))
                        {
                            SideQuestInfo info = SideQuests.Get(questId);
                            Hud.Toast($"Side quest started: {info?.Name}", Hud.Gold);
                            Sfx.Play(SfxType.Confirm, 0.5f);
                        }
                        QuestAccepted?.Invoke();
                    });
                    break;
                case QuestStatus.Active:
                    Dialogue.Play(speaker, color, reminder);
                    break;
                default:
                    if (StoryFlags.Has(ThanksFlag)) Dialogue.Play(speaker, color, after);
                    else Dialogue.Play(speaker, color, thanks, () => StoryFlags.Set(ThanksFlag));
                    break;
            }
        }
    }
}
