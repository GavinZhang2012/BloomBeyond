using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The warp gate between sectors on a galaxy map. Fly close and press E to jump to the other chapter's map.
    /// Dark and locked until that chapter opens (chapter 2 opens once the Hollow Core is cleared); the ring spins
    /// and glows once it's open.
    /// </summary>
    public class WarpGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private int toChapter = 2;
        [SerializeField] private GameObject openVisual;
        [SerializeField] private GameObject closedVisual;
        [SerializeField] private Transform ring;
        [SerializeField] private WorldLabel label;

        private bool Open => Levels.ChapterUnlocked(Mathf.Max(1, toChapter == 1 ? 2 : toChapter));

        private void Start()
        {
            bool open = Open;
            if (openVisual != null) openVisual.SetActive(open);
            if (closedVisual != null) closedVisual.SetActive(!open);
            if (label != null)
            {
                label.Text = open ? (toChapter == 2 ? "WARP GATE  ·  to the Verdant Reach (Chapter 2)" : "WARP GATE  ·  back to the Bloom Sector")
                                  : "WARP GATE  ·  offline";
                label.Color = open ? Hud.Mint : new Color(0.7f, 0.7f, 0.75f);
            }
        }

        private void Update()
        {
            if (ring != null) ring.Rotate(0f, 0f, (Open ? 40f : 4f) * Time.deltaTime, Space.Self);   // Spins in the gate's own plane.
        }

        public string GetPrompt(PlayerInteractor player)
        {
            if (!Open) return "The warp gate is dark. (Rekindle the Hollow Core first.)";
            return toChapter == 2 ? "[E] Warp to the Verdant Reach (Chapter 2)" : "[E] Warp back to the Bloom Sector (Chapter 1)";
        }

        public void Interact(PlayerInteractor player)
        {
            if (!Open) { Sfx.Play(SfxType.Error, 0.4f); return; }
            Sfx.Play(SfxType.Confirm, 0.5f);
            Sfx.Play(SfxType.Warp, 0.7f);
            GalaxyMap.ArrivingByWarp = true;
            SceneLoader.Load(Levels.GalaxyForChapter(toChapter));
        }
    }
}
