using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A planet's objective item you pick up by touching it (Glimmermarsh's stolen lanterns).
    /// Picking one up is saved, so leaving the planet (a story fight, the ship) and coming back keeps it found.
    /// </summary>
    public class QuestPickup : MonoBehaviour
    {
        [SerializeField] private string message = "Lantern found!";
        [SerializeField] private float radius = 1.2f;
        [Tooltip("TRELLIS model to show instead of the built-in shapes, if one exists (Resources/Trellis/<key>).")]
        [SerializeField] private string trellisKey = "lantern";

        private ExplorePlayer player;
        private string saveId;

        private void Start()
        {
            if (PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared) { gameObject.SetActive(false); return; }
            // Saved by planet and spot (each pickup sits in a fixed place in its scene).
            Vector3 p = transform.position;
            string level = PlanetStage.Instance != null ? PlanetStage.Instance.LevelId : gameObject.scene.name;
            saveId = $"pickup:{level}:{Mathf.RoundToInt(p.x * 2f)},{Mathf.RoundToInt(p.y * 2f)},{Mathf.RoundToInt(p.z * 2f)}";
            if (GameFlow.Instance != null && GameFlow.Instance.IsCollected(saveId))
            {
                if (PlanetStage.Instance != null) PlanetStage.Instance.RestoreProgress();   // Found on an earlier visit: still counts.
                gameObject.SetActive(false);
                return;
            }
            player = FindAnyObjectByType<ExplorePlayer>();
            TrellisArt.Dress(TrellisArt.SpinOrSelf(transform), trellisKey);
        }

        private void Update()
        {
            if (player == null) return;
            if ((player.transform.position + Vector3.up * 0.8f - transform.position).sqrMagnitude > radius * radius) return;
            Sfx.Play(SfxType.Pickup, 0.6f);
            GameFlow flow = GameFlow.Instance;
            if (flow != null && !flow.IsCollected(saveId))
            {
                flow.Data.collected.Add(saveId);
                flow.Save();
            }
            if (PlanetStage.Instance != null) PlanetStage.Instance.AddProgress(message);
            gameObject.SetActive(false);
        }
    }
}
