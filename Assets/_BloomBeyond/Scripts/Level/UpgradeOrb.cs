using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// The glowing reward orb a side-quest boss drops. The upgrade is already granted when the boss
    /// falls (so nothing is lost if you leave); touching the orb (it drifts to you) shows the reward.
    /// </summary>
    public class UpgradeOrb : PlayerZone
    {
        [SerializeField] private Upgrade upgrade = Upgrade.TwinPetalCharge;
        [SerializeField] private Transform visual;
        [SerializeField] private float homeAfter = 1.2f;

        public bool Collected { get; private set; }
        private float spawnedAt;

        private void OnEnable() => spawnedAt = Time.time;

        private void Update()
        {
            if (visual != null) visual.Rotate(0f, 0f, 200f * Time.deltaTime);
            if (Player == null || Collected) return;
            Vector3 target = Player.transform.position + Vector3.up * 1f;
            if (Time.time - spawnedAt < homeAfter)
                transform.position += Vector3.up * (Mathf.Sin((Time.time - spawnedAt) * 4f) * 0.6f * Time.deltaTime);
            else
                transform.position = Vector3.MoveTowards(transform.position, target, 9f * Time.deltaTime);
        }

        protected override void OnPlayerEnter()
        {
            if (Collected) return;
            Collected = true;
            Sfx.Play(SfxType.Shard, 0.7f);
            Hud.Banner($"REWARD UNLOCKED: {PlayerUpgrades.Name(upgrade).ToUpper()}!", $"({PlayerUpgrades.Hint(upgrade)})", 3.5f, Hud.Gold);
            Hud.Pip($"{PlayerUpgrades.Name(upgrade)}! Try holding I now.", 4f);
            gameObject.SetActive(false);
        }
    }
}
