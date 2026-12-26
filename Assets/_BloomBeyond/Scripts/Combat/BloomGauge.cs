using System;
using BloomBeyond.Core;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The Bloom Gauge ("Bloom Energy"): an energy bar (0-100) under the hearts. Landing J / L hits fills
    /// it, and holding I (Charge Aura) fills it too. A K Bloom Beam costs 25 (the tick on the bar).
    /// When it's full, tapping I spends 100 on Star-Bloom Burst. It resets each scene (for now).
    /// With the Golden Seed Core upgrade it holds a second burst: energy past 100 fills a reserve bar
    /// (up to 200 in all), so two bursts can go off back to back.
    /// </summary>
    public class BloomGauge : MonoBehaviour
    {
        /// <summary>One full bar: what a burst costs.</summary>
        public const float Max = 100f;
        /// <summary>The cost of a K Bloom Beam (marked on the HUD bar).</summary>
        public const float MinToFire = 25f;

        /// <summary>How much it can hold: one bar, or two with the Golden Seed Core.</summary>
        public static float Capacity => PlayerUpgrades.HasGoldenSeedCore ? Max * 2f : Max;

        public float Value { get; private set; }
        /// <summary>How full the main bar is (0-1).</summary>
        public float Fraction => Mathf.Min(Value, Max) / Max;
        /// <summary>How full the Golden Seed Core's reserve bar is (0-1; always 0 without it).</summary>
        public float ReserveFraction => Mathf.Clamp01((Value - Max) / Max);
        public bool CanFire => Value >= MinToFire;
        /// <summary>Enough for a burst.</summary>
        public bool Ready => Value >= Max;
        /// <summary>Can't hold any more (charging stops).</summary>
        public bool Full => Value >= Capacity;

        public event Action Changed;

        public void Add(float amount)
        {
            float before = Value;
            Value = Mathf.Clamp(Value + amount, 0f, Mathf.Max(Capacity, Value));
            if (!Mathf.Approximately(before, Value)) Changed?.Invoke();
        }

        /// <summary>Spends one burst's worth (100); a stored reserve slides down into the main bar.</summary>
        public void SpendBurst()
        {
            Value = Mathf.Max(0f, Value - Max);
            Changed?.Invoke();
        }

        /// <summary>Empties the gauge and returns how much was in it.</summary>
        public float SpendAll()
        {
            float v = Value;
            Value = 0f;
            Changed?.Invoke();
            return v;
        }
    }
}
