using System;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The Bloom Gauge ("Bloom Energy"): an energy bar (0-100) under the hearts. Landing J / L hits fills
    /// it, and holding I (Charge Aura) fills it too. A K Bloom Beam costs 25 (the tick on the bar).
    /// When it's full, tapping I spends all of it on Star-Bloom Burst. It resets each scene (for now).
    /// </summary>
    public class BloomGauge : MonoBehaviour
    {
        public const float Max = 100f;
        /// <summary>The cost of a K Bloom Beam (marked on the HUD bar).</summary>
        public const float MinToFire = 25f;

        public float Value { get; private set; }
        public float Fraction => Value / Max;
        public bool CanFire => Value >= MinToFire;
        public bool Full => Value >= Max;

        public event Action Changed;

        public void Add(float amount)
        {
            float before = Value;
            Value = Mathf.Clamp(Value + amount, 0f, Max);
            if (!Mathf.Approximately(before, Value)) Changed?.Invoke();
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
