using System;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// "I can be hit here." Put it on a collider; hits that touch it go to its Health.
    /// Separate from Health so one character can have several hurtboxes (e.g. a weak spot).
    /// While Armored, hits "clank" off instead (the Magma Beetle's shell): no damage, but the
    /// attacker still gets feedback and a down-strike still bounces. Reflected shots ignore armor.
    /// If BreakableByHeavy, a heavy hit (L Vanish Strike) cracks the armor off for good.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private bool armored;
        [Tooltip("The L heavy breaks this armor (Cinder Crab shells, cracked rocks). Bosses' armor stays.")]
        [SerializeField] private bool breakableByHeavy;

        public Health Health => health;
        public Team Team => health != null ? health.Team : Team.Enemy;
        public bool Armored { get => armored; set => armored = value; }
        public bool BreakableByHeavy { get => breakableByHeavy; set => breakableByHeavy = value; }

        [Tooltip("Only heavy hits (L) and shots (K) hurt it; J rush hits clank off (cracked walls, crystals).")]
        [SerializeField] private bool onlyHeavyOrShots;
        public bool OnlyHeavyOrShots { get => onlyHeavyOrShots; set => onlyHeavyOrShots = value; }

        /// <summary>Fired when a hit bounces off the armor.</summary>
        public event Action Blocked;
        /// <summary>Fired when a heavy hit cracks the armor off.</summary>
        public event Action ArmorBroken;

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
        }

        public void NotifyBlocked() => Blocked?.Invoke();

        public void BreakArmor()
        {
            if (!armored) return;
            armored = false;
            ArmorBroken?.Invoke();
        }
    }
}
