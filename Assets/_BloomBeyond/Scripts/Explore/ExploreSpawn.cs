using UnityEngine;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// Where the player appears on a planet stage when they come back through a Door2D with this id
    /// (e.g. out of Cinder-4's Ember Pass fight). It also becomes their checkpoint.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class ExploreSpawn : MonoBehaviour
    {
        [SerializeField] private string id = "after_pass";

        public string Id => id;

        private void Start()
        {
            if (string.IsNullOrEmpty(Level.Door2D.PendingSpawn) || Level.Door2D.PendingSpawn != id) return;
            Level.Door2D.PendingSpawn = null;
            var player = FindAnyObjectByType<ExplorePlayer>();
            if (player == null) return;
            player.Teleport(transform.position, transform.eulerAngles.y);
            player.SetCheckpoint(transform.position, transform.eulerAngles.y);
        }
    }
}
