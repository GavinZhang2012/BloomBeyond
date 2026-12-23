using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>A glowing sprout: walk past it and it becomes where you respawn.</summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private float radius = 1.6f;
        [SerializeField] private Renderer bud;
        [SerializeField] private Material litMaterial;
        [SerializeField] private Light glow;

        private ExplorePlayer player;
        private bool active;

        private void Start()
        {
            player = FindAnyObjectByType<ExplorePlayer>();
            if (glow != null) glow.enabled = false;
        }

        private void Update()
        {
            if (active || player == null) return;
            if ((player.transform.position - transform.position).sqrMagnitude > radius * radius) return;
            active = true;
            player.SetCheckpoint(transform.position + Vector3.up * 0.1f, transform.eulerAngles.y);
            if (bud != null && litMaterial != null) bud.sharedMaterial = litMaterial;
            if (glow != null) glow.enabled = true;
            Sfx.Play(SfxType.Confirm, 0.4f, 1.2f);
            Hud.Toast("Checkpoint!", Hud.Mint);
        }
    }
}
