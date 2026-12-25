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
        [Tooltip("The boss's health for the fight (0 = keep the Health component's). Set per boss class.")]
        [SerializeField] private int fightHealth = 0;

        public string DisplayName => displayName;
        public Health Health { get; private set; }

        /// <summary>Second half of the fight (at or below 50% health): faster, meaner patterns.</summary>
        public bool Phase2 { get; protected set; }

        /// <summary>The last third of the fight (at or below 33% health): its hardest attacks come out.</summary>
        public bool Phase3 { get; protected set; }

        /// <summary>The boss's default fight health (each boss sets its own; a value in the scene overrides it).</summary>
        protected virtual int DefaultFightHealth => 0;

        protected virtual void Awake()
        {
            Health = GetComponent<Health>();
            int hp = fightHealth > 0 ? fightHealth : DefaultFightHealth;
            if (hp > 0) Health.SetMax(hp);
        }

        /// <summary>
        /// Moves to phase 2 at 50% and phase 3 at 33% health, with a banner each time. Returns true if the phase changed.
        /// </summary>
        protected bool CheckPhases(string phase2Title, string phase2Sub, string phase3Title, string phase3Sub)
        {
            if (Health.IsDead) return false;
            if (!Phase2 && Health.Fraction <= 0.5f)
            {
                Phase2 = true;
                UI.Hud.Banner(phase2Title, phase2Sub, 1.8f, UI.Hud.Coral);
                Core.Sfx.Play(Core.SfxType.Roar, 0.6f, 0.9f);
                return true;
            }
            if (Phase2 && !Phase3 && Health.Fraction <= 0.34f)
            {
                Phase3 = true;
                UI.Hud.Banner(phase3Title, phase3Sub, 1.8f, UI.Hud.Coral);
                Core.Sfx.Play(Core.SfxType.Roar, 0.75f, 0.7f);
                ArenaCamera.Shake(0.5f, 0.4f);
                return true;
            }
            return false;
        }

        /// <summary>Called by the ArenaManager when the intro ends.</summary>
        public abstract void BeginFight();

        /// <summary>
        /// Puts the boss back to its starting state for a retry without reloading the scene
        /// (side-quest arenas). Bosses fought in a normal arena reload the scene instead.
        /// </summary>
        public virtual void ResetFight() { }
    }
}
