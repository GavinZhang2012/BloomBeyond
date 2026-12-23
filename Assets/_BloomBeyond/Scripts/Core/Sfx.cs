using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Core
{
    public enum SfxType { Plant, Water, Harvest, Coin, Discovery, LevelUp, Splice, Travel, Error, Leaf, Mail }

    /// <summary>
    /// Placeholder sound effects, generated in code (little sine-wave chimes), so the game has
    /// audio feedback before any real sounds exist. Swap for real AudioClips later.
    /// Usage from anywhere:  Sfx.Play(SfxType.Coin);
    /// </summary>
    public static class Sfx
    {
        private static AudioSource source;
        private static readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();
        private const int SampleRate = 44100;

        public static void Init(AudioSource audioSource)
        {
            source = audioSource;
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // 2D sound (not positioned in the world).
        }

        public static void Play(SfxType type, float volume = 0.5f)
        {
            if (source == null) return;
            if (!clips.TryGetValue(type, out AudioClip clip))
            {
                clip = Generate(type);
                clips[type] = clip;
            }
            source.PlayOneShot(clip, volume);
        }

        // Each sound is a little melody: (frequency in Hz, length in seconds). 0 Hz = silence.
        private static AudioClip Generate(SfxType type)
        {
            switch (type)
            {
                case SfxType.Plant:     return Tones(type, 0.9f, (392f, 0.07f), (523f, 0.12f));
                case SfxType.Water:     return Tones(type, 0.5f, (880f, 0.05f), (740f, 0.05f), (988f, 0.08f));
                case SfxType.Harvest:   return Tones(type, 0.8f, (523f, 0.08f), (659f, 0.08f), (784f, 0.16f));
                case SfxType.Coin:      return Tones(type, 0.6f, (988f, 0.06f), (1319f, 0.18f));
                case SfxType.Discovery: return Tones(type, 0.8f, (659f, 0.1f), (784f, 0.1f), (988f, 0.1f), (1319f, 0.35f));
                case SfxType.LevelUp:   return Tones(type, 0.8f, (523f, 0.09f), (659f, 0.09f), (784f, 0.09f), (1047f, 0.3f));
                case SfxType.Splice:    return Tones(type, 0.7f, (330f, 0.12f), (494f, 0.12f), (740f, 0.12f), (988f, 0.3f));
                case SfxType.Travel:    return Tones(type, 0.6f, (220f, 0.2f), (330f, 0.2f), (440f, 0.35f));
                case SfxType.Leaf:      return Tones(type, 0.8f, (587f, 0.1f), (740f, 0.1f), (880f, 0.1f), (1175f, 0.4f));
                case SfxType.Mail:      return Tones(type, 0.6f, (784f, 0.1f), (0f, 0.04f), (784f, 0.14f));
                default:                return Tones(type, 0.5f, (196f, 0.12f), (165f, 0.16f));   // Error: soft "bonk"
            }
        }

        private static AudioClip Tones(SfxType type, float gain, params (float freq, float length)[] notes)
        {
            var samples = new List<float>();
            foreach (var (freq, length) in notes)
            {
                int n = Mathf.RoundToInt(length * SampleRate);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Min(1f, i / 400f) * Mathf.Exp(-3.5f * t / length);   // Quick attack, soft decay.
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t);
                    samples.Add(freq <= 0f ? 0f : wave * env * 0.35f * gain);
                }
            }
            var clip = AudioClip.Create("Sfx_" + type, samples.Count, 1, SampleRate, false);
            clip.SetData(samples.ToArray(), 0);
            return clip;
        }
    }
}
