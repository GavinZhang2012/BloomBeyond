using UnityEngine;
using BloomBeyond.Combat;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Base for "the player walked into this box" pieces (PIP lines, ambush triggers, bouncy mushrooms, exits).
    /// It compares the box against the player's collider every physics step instead of using trigger
    /// callbacks, so it works whatever layer it's on. Put a BoxCollider2D (trigger) on the same object.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public abstract class PlayerZone : MonoBehaviour
    {
        protected PlayerController2D Player { get; private set; }
        protected BoxCollider2D Zone { get; private set; }
        public bool PlayerInside { get; private set; }

        private Collider2D playerBox;

        protected virtual void Awake()
        {
            Zone = GetComponent<BoxCollider2D>();
            Zone.isTrigger = true;
        }

        protected virtual void Start() => FindPlayer();

        private void FindPlayer()
        {
            if (Player != null) return;
            Player = FindFirstObjectByType<PlayerController2D>();
            if (Player != null) playerBox = Player.GetComponent<BoxCollider2D>();
        }

        protected virtual void FixedUpdate()
        {
            FindPlayer();
            if (playerBox == null || !Zone.enabled) return;
            bool inside = Zone.bounds.Intersects(playerBox.bounds) && !Player.Health.IsDead;
            if (inside && !PlayerInside) OnPlayerEnter();
            if (inside) OnPlayerStay();
            if (!inside && PlayerInside) OnPlayerExit();
            PlayerInside = inside;
        }

        protected virtual void OnPlayerEnter() { }
        protected virtual void OnPlayerStay() { }
        protected virtual void OnPlayerExit() { }
    }
}
