using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// "This area hurts." While active, every physics step it checks which Hurtboxes (and
    /// Projectiles) overlap its collider and hits the ones on the other team.
    ///
    /// Each activation hits a target only once (a sword swing = one hit), unless 'continuous'
    /// is on (touching a boss's body): then the target's i-frames decide how often it can hurt.
    ///
    /// We ask the physics engine "what overlaps me?" (Collider2D.Overlap) instead of relying on
    /// OnTriggerEnter2D, so it works for any mix of moving/static objects.
    /// Godot equivalent: an Area2D + get_overlapping_areas().
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField, Min(0)] private int damage = 1;
        [SerializeField, Min(0f)] private float knockback = 8f;
        [SerializeField] private bool activeOnStart;
        [Tooltip("Keep hitting while overlapping (contact damage). The target's i-frames limit it.")]
        [SerializeField] private bool continuous;
        [Tooltip("A heavy hit (L Vanish Strike): cracks armor that is breakable (Cinder Crab shells, cracked rocks).")]
        [SerializeField] private bool heavy;

        /// <summary>Fired when this hitbox damages a hurtbox.</summary>
        public event Action<Hurtbox> HitHurtbox;
        /// <summary>Fired when this hitbox touches an enemy-team projectile (e.g. to reflect it).</summary>
        public event Action<Projectile> HitProjectile;
        /// <summary>Fired when this hitbox bounces off an armored hurtbox.</summary>
        public event Action<Hurtbox> HitBlocked;
        /// <summary>This (heavy) hit just cracked a target's armor or shield open.</summary>
        public event Action<Hurtbox> BrokeArmor;

        public bool Active { get; private set; }
        public bool MarksReflected { get; set; }
        public Team Team { get => team; set => team = value; }
        public int Damage { get => damage; set => damage = value; }
        public float Knockback { get => knockback; set => knockback = value; }
        public bool Heavy { get => heavy; set => heavy = value; }

        private Collider2D col;
        private bool? isShotCached;
        // Worked out on first use, NOT in Awake: a shot adds its Hitbox before its Projectile, so in Awake the
        // Projectile isn't there yet (that bug made seed shots clank off seed pods and cracked walls like J does).
        private bool IsShot => isShotCached ??= GetComponent<Projectile>() != null;
        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private readonly HashSet<UnityEngine.Object> alreadyHit = new HashSet<UnityEngine.Object>();
        private ContactFilter2D filter;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            col.isTrigger = true;
            filter = ContactFilter2D.noFilter;   // Everything, on every layer...
            filter.useTriggers = true;           // ...including trigger colliders.
            if (activeOnStart) Activate();
        }

        public void Activate()
        {
            Active = true;
            alreadyHit.Clear();
        }

        public void Deactivate() => Active = false;

        /// <summary>Lets the same activation hit everything again (used after a reflect).</summary>
        public void ResetHits() => alreadyHit.Clear();

        private void FixedUpdate()
        {
            if (Active) Check();
        }

        private void Check()
        {
            if (!col.enabled) return;
            Physics2D.SyncTransforms();   // Objects moved by script: make physics see where they are NOW.
            overlaps.Clear();
            col.Overlap(filter, overlaps);

            foreach (Collider2D other in overlaps)
            {
                if (other == null || !Active) continue;

                var hurtbox = other.GetComponent<Hurtbox>();
                if (hurtbox != null && hurtbox.Health != null && hurtbox.Team != team)
                {
                    if (!continuous && alreadyHit.Contains(hurtbox.Health)) continue;
                    if (hurtbox.Armored && !MarksReflected && heavy && hurtbox.BreakableByHeavy)
                    {
                        hurtbox.BreakArmor();   // Crack! The armor is gone and this hit goes through.
                        BrokeArmor?.Invoke(hurtbox);
                    }
                    bool tough = hurtbox.OnlyHeavyOrShots && !heavy && !IsShot;   // Cracked walls: J clanks off.
                    if ((hurtbox.Armored || tough) && !MarksReflected)
                    {
                        // Clank! No damage, but the attacker reacts (and a down-strike bounces).
                        if (continuous) continue;
                        alreadyHit.Add(hurtbox.Health);
                        hurtbox.NotifyBlocked();
                        HitBlocked?.Invoke(hurtbox);
                        continue;
                    }
                    Vector2 delta = other.bounds.center - col.bounds.center;
                    var info = new DamageInfo
                    {
                        Amount = damage,
                        Direction = new Vector2(Mathf.Sign(delta.x == 0f ? 1f : delta.x), 0.6f).normalized,
                        Knockback = knockback,
                        Source = team,
                        Instigator = gameObject,
                        Reflected = MarksReflected,
                        Heavy = heavy,
                    };
                    if (hurtbox.Health.TakeDamage(info))
                    {
                        alreadyHit.Add(hurtbox.Health);
                        HitHurtbox?.Invoke(hurtbox);
                    }
                    else if (!continuous && hurtbox.Health.Invincible)
                    {
                        // The target dodged this one (a dash): it doesn't get to hit them later.
                        alreadyHit.Add(hurtbox.Health);
                    }
                    continue;
                }

                var projectile = other.GetComponentInParent<Projectile>();
                if (projectile != null && projectile.Team != team && !alreadyHit.Contains(projectile))
                {
                    alreadyHit.Add(projectile);
                    HitProjectile?.Invoke(projectile);
                }
            }
        }
    }
}
