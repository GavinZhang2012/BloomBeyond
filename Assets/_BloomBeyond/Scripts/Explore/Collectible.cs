using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A coin or a star-shard. Touch it to pick it up. Each has a unique ID (set by the level
    /// builder), and picked-up IDs are saved, so it stays gone when you come back.
    /// Coins buy heart upgrades at the Bloom Station; star-shards are the secret collectible (3 per planet).
    /// </summary>
    public class Collectible : MonoBehaviour
    {
        [SerializeField] private bool starShard;
        [SerializeField] private string id = "";
        [SerializeField] private float radius = 0.95f;
        [SerializeField] private GameObject pickupEffect;

        private static ExplorePlayer player;

        private void Start()
        {
            if (GameFlow.Ensure().IsCollected(id)) { Destroy(gameObject); return; }
            TrellisArt.Dress(TrellisArt.SpinOrSelf(transform), starShard ? "star_shard" : "coin");   // AI-made model, if there is one.
        }

        private void Update()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<ExplorePlayer>();
                if (player == null) return;
            }
            Vector3 center = player.transform.position + Vector3.up * 0.8f;
            if ((center - transform.position).sqrMagnitude > radius * radius) return;

            if (!GameFlow.Instance.Collect(id, starShard)) { Destroy(gameObject); return; }
            if (starShard)
            {
                string level = id.Split(':')[0];
                Sfx.Play(SfxType.Shard, 0.6f);
                Hud.Toast($"Star-shard!  ({GameFlow.Instance.ShardsFound(level)}/{Levels.ShardsPerLevel} on this planet)", Hud.Lavender);
            }
            else Sfx.Play(SfxType.Coin, 0.35f, 1f + Random.Range(-0.03f, 0.05f));

            if (pickupEffect != null)
            {
                GameObject fx = Instantiate(pickupEffect, transform.position, Quaternion.identity);
                fx.SetActive(true);
                Destroy(fx, 1.5f);
            }
            Destroy(gameObject);
        }
    }
}
