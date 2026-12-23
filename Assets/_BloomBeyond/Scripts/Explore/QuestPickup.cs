using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Explore
{
    /// <summary>A planet's objective item you pick up by touching it (Glimmermarsh's stolen lanterns).</summary>
    public class QuestPickup : MonoBehaviour
    {
        [SerializeField] private string message = "Lantern found!";
        [SerializeField] private float radius = 1.2f;

        private ExplorePlayer player;

        private void Start()
        {
            if (PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared) gameObject.SetActive(false);
            player = FindAnyObjectByType<ExplorePlayer>();
        }

        private void Update()
        {
            if (player == null) return;
            if ((player.transform.position + Vector3.up * 0.8f - transform.position).sqrMagnitude > radius * radius) return;
            Sfx.Play(SfxType.Pickup, 0.6f);
            if (PlanetStage.Instance != null) PlanetStage.Instance.AddProgress(message);
            gameObject.SetActive(false);
        }
    }
}
