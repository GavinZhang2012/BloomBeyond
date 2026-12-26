using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// A planet on the galaxy map. Fly close and press E to land.
    /// Locked planets are dark (with a lock ring), cleared ones get a golden ring, and the planet
    /// where the story continues has a pulsing beacon.
    /// </summary>
    public class PlanetNode : MonoBehaviour, IInteractable
    {
        [SerializeField] private string levelId = "1-1";
        [SerializeField] private float radius = 3f;
        [SerializeField] private GameObject lockedVisual;
        [SerializeField] private GameObject unlockedVisual;
        [SerializeField] private GameObject clearedVisual;
        [SerializeField] private GameObject beacon;
        [SerializeField] private WorldLabel label;

        public string LevelId => levelId;
        public float Radius => radius;
        public LevelInfo Info => Levels.Get(levelId);
        public bool Unlocked => Levels.IsUnlocked(levelId);

        private void Start() => Refresh();

        public void Refresh()
        {
            LevelInfo info = Info;
            GameFlow flow = GameFlow.Ensure();
            bool unlocked = Unlocked, cleared = flow.IsCleared(levelId);
            if (lockedVisual != null) lockedVisual.SetActive(!unlocked);
            if (unlockedVisual != null) unlockedVisual.SetActive(unlocked);
            if (clearedVisual != null) clearedVisual.SetActive(cleared);
            if (beacon != null) beacon.SetActive(unlocked && !cleared);
            if (label != null && info != null)
            {
                label.Text = unlocked
                    ? $"{info.Label}  {info.Title.ToUpperInvariant()}   ·   shards {flow.ShardsFound(levelId)}/{Levels.ShardsPerLevel}{(cleared ? "   ·   CLEARED" : "")}{SideQuestTag()}"
                    : $"{info.Label}  ???   (locked)";
                label.Color = unlocked ? info.Color : new Color(0.7f, 0.7f, 0.75f);
            }
        }

        /// <summary>"   ·   side quest" (or "SIDE QUEST DONE") when this planet has a playable side quest.</summary>
        private string SideQuestTag()
        {
            foreach (SideQuestInfo q in SideQuests.All)
                if (q.Planet == levelId && !string.IsNullOrEmpty(q.Scene))
                    return SideQuests.Status(q.Id) == QuestStatus.Completed ? "   ·   SIDE QUEST DONE" : "   ·   side quest";
            return "";
        }

        public string GetPrompt(PlayerInteractor player)
        {
            LevelInfo info = Info;
            if (info == null) return null;
            if (!Unlocked)
            {
                LevelInfo need = Levels.Get(info.Requires);
                return $"Locked: beat the {need?.BossName} on {need?.Title} first";
            }
            return $"[E] Land on {info.Title}  ({info.Label})";
        }

        public void Interact(PlayerInteractor player)
        {
            LevelInfo info = Info;
            if (info == null) return;
            if (!Unlocked) { Sfx.Play(SfxType.Error, 0.4f); return; }
            GameFlow.Instance.Data.lastLevel = levelId;
            Sfx.Play(SfxType.Confirm, 0.5f);
            Sfx.Play(SfxType.Warp, 0.5f);
            // The very first landing on Glimmermarsh is the cold open (no attacks yet; Corvus trains you).
            bool coldOpen = levelId == "1-1" && !StoryFlags.Has(StoryFlags.TrainingDone);
            SceneLoader.Load(coldOpen ? Levels.ColdOpenScene : info.PlanetScene);
        }
    }
}
