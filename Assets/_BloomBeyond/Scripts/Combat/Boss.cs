using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Base class for every arena boss. The ArenaManager only talks to this, so adding the
    /// Magma Beetle or Storm-Crow later means writing one new subclass and nothing else.
    /// "abstract" = can't be used on its own; a real boss must fill in BeginFight().
    /// </summary>
    [RequireComponent(typeof(Health))]
    public abstract class Boss : MonoBehaviour
    {
        [SerializeField] private string displayName = "Boss";

        public string DisplayName => displayName;
        public Health Health { get; private set; }

        /// <summary>Second half of the fight (at or below 50% health): faster, meaner patterns.</summary>
        public bool Phase2 { get; protected set; }

        protected virtual void Awake() => Health = GetComponent<Health>();

        /// <summary>Called by the ArenaManager when the intro ends.</summary>
        public abstract void BeginFight();

        /// <summary>
        /// Puts the boss back to its starting state for a retry without reloading the scene
        /// (side-quest arenas). Bosses fought in a normal arena reload the scene instead.
        /// </summary>
        public virtual void ResetFight() { }
    }
}
