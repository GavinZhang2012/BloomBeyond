using System;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Hit points for anything that can be hurt (player, bosses, enemies).
    /// After a hit it is briefly invulnerable ("i-frames"), so one attack can't hit five times.
    /// Other scripts listen to its events instead of checking every frame
    /// (C# events = Godot signals: health.Damaged += OnDamaged  is like  connect("damaged", ...)).
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField, Min(1)] private int maxHealth = 5;
        [Tooltip("Seconds of invulnerability after taking a hit.")]
        [SerializeField, Min(0f)] private float invulnerableSeconds = 0.8f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;
        public event Action Changed;   // Any change to Current (damage, heal, reset).

        public Team Team => team;
        public int Max => maxHealth;
        /// <summary>
        /// Hit points left. Before Awake has run (an enemy a gate switched off before it ever woke up) this reads
        /// as full, not 0, or the gate would think the enemy was already beaten and never spawn it.
        /// </summary>
        public int Current { get => started ? current : maxHealth; private set { current = value; started = true; } }
        private int current;
        private bool started;
        public bool IsDead => Current <= 0;
        public float Fraction => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        /// <summary>Damage is multiplied by this (e.g. 2 while a boss is stunned).</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>
        /// Everything the player hits takes this share of the hit (0.8 = the player deals 20% less damage).
        /// Hits are whole numbers, so the leftover fraction carries to the next hit: five 1-damage hits deal 4.
        /// </summary>
        public const float PlayerDamageScale = 0.8f;
        private float playerCarry = 0.5f;   // Starts at a half, so the very first hit always deals at least 1.
        private bool forced;

        /// <summary>Ignores all damage while true (dashing, cutscenes, dev god mode).</summary>
        public bool Invincible { get; set; }

        public bool IsInvulnerable => Invincible || Time.time < invulnerableUntil;

        /// <summary>Seconds of i-frames after a hit (the Iron Bark upgrade makes the player's longer).</summary>
        public float InvulnerableSeconds { get => invulnerableSeconds; set => invulnerableSeconds = Mathf.Max(0f, value); }

        /// <summary>
        /// Asked when a hit would knock this out. Return true to survive (the callback heals: a Revive Seed).
        /// </summary>
        public Func<bool> LastChance;

        private float invulnerableUntil;

        private void Awake() { if (!started) Current = maxHealth; }

        /// <summary>Returns true if the hit landed.</summary>
        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || IsInvulnerable || info.Source == team) return false;

            int amount;
            if (info.Source == Team.Player && !forced)
            {
                float raw = info.Amount * DamageMultiplier * PlayerDamageScale + playerCarry;
                amount = Mathf.FloorToInt(raw);
                playerCarry = raw - amount;
            }
            else amount = Mathf.Max(1, Mathf.CeilToInt(info.Amount * DamageMultiplier));
            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = Time.time + invulnerableSeconds;

            Damaged?.Invoke(info);   // "?." = only call if anyone is listening.
            if (Current == 0 && LastChance != null && LastChance())
            {
                invulnerableUntil = Time.time + Mathf.Max(invulnerableSeconds, 1.5f);   // A moment to recover.
                Changed?.Invoke();
                return true;
            }
            Changed?.Invoke();
            if (Current == 0) Died?.Invoke();
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke();
        }

        /// <summary>Brings it back from 0 (a Revive Seed, from inside LastChance).</summary>
        public void Revive(int amount)
        {
            Current = Mathf.Clamp(amount, 1, maxHealth);
            Changed?.Invoke();
        }

        /// <summary>Changes the maximum (heart upgrades) and refills to it.</summary>
        public void SetMax(int max)
        {
            maxHealth = Mathf.Max(1, max);
            Current = maxHealth;
            Changed?.Invoke();
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            invulnerableUntil = 0f;
            Changed?.Invoke();
        }

        /// <summary>Dev cheat / scripted damage that ignores i-frames.</summary>
        public void ForceDamage(int amount, Team source)
        {
            invulnerableUntil = 0f;
            bool wasInvincible = Invincible;
            Invincible = false;
            forced = true;   // Scripted / dev damage is exact: the player damage scale doesn't apply.
            TakeDamage(new DamageInfo { Amount = amount, Source = source, Direction = Vector2.up });
            forced = false;
            Invincible = wasInvincible;
        }
    }
}
