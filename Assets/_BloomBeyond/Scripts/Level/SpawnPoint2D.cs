using UnityEngine;
using BloomBeyond.Combat;

namespace BloomBeyond.Level
{
    /// <summary>Where the player appears when they come through a Door2D with this id.</summary>
    [DefaultExecutionOrder(-50)]
    public class SpawnPoint2D : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private int face = 1;

        public string Id => id;

        private void Start()
        {
            if (string.IsNullOrEmpty(Door2D.PendingSpawn) || Door2D.PendingSpawn != id) return;
            Door2D.PendingSpawn = null;
            var player = FindFirstObjectByType<PlayerController2D>();
            if (player != null) player.Teleport(transform.position, face);
        }
    }
}
