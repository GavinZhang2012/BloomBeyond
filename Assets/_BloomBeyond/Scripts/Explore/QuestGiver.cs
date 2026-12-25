using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A QUEST-GIVER villager (an animated FolkRig): asks for help, counts your progress, pays you when it's done.
    ///   Gather: find N glowing QuestItems scattered around (they're saved one by one).
    ///   Hunt:   pop N critters of a kind.
    /// They also wander a little and turn to face you, like every villager.
    /// </summary>
    public class QuestGiver : MonoBehaviour, IInteractable
    {
        public enum Mode { Gather, Hunt }
        [SerializeField] private string speaker = "Villager";
        [SerializeField] private FolkLook look = FolkLook.Frog;
        [SerializeField] private Color color = new Color(0.5f, 1f, 0.6f);
        [SerializeField] private Mode mode = Mode.Gather;
        [SerializeField] private string questId = "quest";
        [SerializeField] private int needed = 5;
        [SerializeField] private ExploreCritter.Kind huntKind;
        [SerializeField] private int reward = 20;
        [SerializeField] private string[] askLines = new string[0];
        [SerializeField] private string progressLine = "How's it going? {0}/{1} so far.";
        [SerializeField] private string[] thanksLines = new string[0];
        [SerializeField] private string[] afterLines = new string[0];

        private bool started;
        private int kills;
        private FolkRig rig;

        public string QuestId => questId;
        public bool Started => started || ActKit.Done(questId + ":started");
        public bool Finished => ActKit.Done(questId + ":done");

        public void Setup(string who, FolkLook l, Color c, Mode m, string id, int count, ExploreCritter.Kind kind, int coins,
                          string[] ask, string progress, string[] thanks, string[] after)
        {
            speaker = who; look = l; color = c; mode = m; questId = id; needed = count; huntKind = kind; reward = coins;
            askLines = ask; progressLine = progress; thanksLines = thanks; afterLines = after;
        }

        private void Start()
        {
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.8f; col.radius = 0.45f; col.center = Vector3.up * 0.9f;
            FolkStyle st = Look(look);
            var visual = RigKit.Joint("Visual", transform, Vector3.zero);
            rig = FolkRig.Build(visual, st, speaker + " (rig)");
            var life = gameObject.AddComponent<Combat.Rigs.NpcLife>();
            life.Rig = rig;
            life.Radius = 1.6f;
            ExploreCritter.Defeated += OnCritter;
        }

        private void OnDestroy() => ExploreCritter.Defeated -= OnCritter;

        private void OnCritter(ExploreCritter.Kind k)
        {
            if (mode != Mode.Hunt || !Started || Finished || k != huntKind) return;
            kills++;
            Hud.Toast($"{speaker}'s request: {Mathf.Min(kills, needed)}/{needed}", color);
        }

        private int Progress => mode == Mode.Hunt ? kills : QuestItem.CountFound(questId);

        public string GetPrompt(PlayerInteractor player) => Dialogue.Active ? null : $"[E] Talk to {speaker}" + (!Started ? "  (!)" : !Finished && Progress >= needed ? "  (done!)" : "");

        public void Interact(PlayerInteractor player)
        {
            if (Dialogue.Active) return;
            rig?.Play(FolkAct.Talk, 0.8f);
            if (Finished) { Dialogue.Play(speaker, color, afterLines.Length > 0 ? afterLines : thanksLines); return; }
            if (!Started)
            {
                started = true;
                ActKit.First(questId + ":started");
                Dialogue.Play(speaker, color, askLines);
                QuestItem.RefreshAll();
                return;
            }
            if (Progress >= needed)
            {
                ActKit.First(questId + ":done");
                rig?.Play(FolkAct.Cheer, 1f);
                Dialogue.Play(speaker, color, thanksLines, () => ActKit.Pay(reward, speaker + "'s request done!"));
                return;
            }
            Dialogue.Play(speaker, color, new[] { string.Format(progressLine, Progress, needed) });
        }

        public static FolkStyle Look(FolkLook l)
        {
            switch (l)
            {
                case FolkLook.Nomad: return new FolkStyle { Look = l, Size = 0.95f, Skin = new Color(0.46f, 0.4f, 0.38f), Cloth = new Color(0.55f, 0.36f, 0.26f), Trim = new Color(0.4f, 0.34f, 0.32f), Glow = new Color(3f, 1.4f, 0.3f), Gear = FolkGear.Lantern };
                case FolkLook.Bird: return new FolkStyle { Look = l, Size = 0.85f, Skin = new Color(0.7f, 0.85f, 1f), Cloth = new Color(0.35f, 0.3f, 0.75f), Trim = new Color(0.62f, 0.8f, 1f), Glow = new Color(1.4f, 2.2f, 3f), Gear = FolkGear.Horn };
                case FolkLook.Moth: return new FolkStyle { Look = l, Size = 0.95f, Skin = new Color(0.95f, 0.95f, 0.98f), Cloth = new Color(0.8f, 0.75f, 1f), Trim = new Color(0.8f, 0.8f, 0.95f), Glow = new Color(0.8f, 1.8f, 3f) };
                default: return new FolkStyle { Look = FolkLook.Frog, Size = 0.75f, Skin = new Color(0.4f, 0.72f, 0.5f), Cloth = new Color(0.9f, 0.6f, 0.3f), Trim = new Color(1f, 0.8f, 0.35f), Glow = new Color(1.6f, 1.1f, 0.3f) };
            }
        }
    }
}
