using System;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// "I can be hit here." Put it on a collider; hits that touch it go to its Health.
    /// Separate from Health so one character can have several hurtboxes (e.g. a weak spot).
    /// While Armored, hits "clank" off instead (the Magma Beetle's shell): no damage, but the
    /// attacker still gets feedback and a down-strike still bounces. Reflected shots ignore armor.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private bool armored;

        public Health Health => health;
        public Team Team => health != null ? health.Team : Team.Enemy;
        public bool Armored { get => armored; set => armored = value; }

        /// <summary>Fired when a hit bounces off the armor.</summary>
        public event Action Blocked;

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
        }

        public void NotifyBlocked() => Blocked?.Invoke();
    }
}
