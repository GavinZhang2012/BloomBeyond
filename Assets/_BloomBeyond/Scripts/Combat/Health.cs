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
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public float Fraction => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        /// <summary>Damage is multiplied by this (e.g. 2 while a boss is stunned).</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>Ignores all damage while true (dashing, cutscenes, dev god mode).</summary>
        public bool Invincible { get; set; }

        public bool IsInvulnerable => Invincible || Time.time < invulnerableUntil;

        private float invulnerableUntil;

        private void Awake() => Current = maxHealth;

        /// <summary>Returns true if the hit landed.</summary>
        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || IsInvulnerable || info.Source == team) return false;

            int amount = Mathf.Max(1, Mathf.CeilToInt(info.Amount * DamageMultiplier));
            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = Time.time + invulnerableSeconds;

            Damaged?.Invoke(info);   // "?." = only call if anyone is listening.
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
            TakeDamage(new DamageInfo { Amount = amount, Source = source, Direction = Vector2.up });
            Invincible = wasInvincible;
        }
    }
}
