using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Core
{
    public enum SfxType
    {
        Jump, Land, Swing, Hit, Hurt, Reflect, BossHit, Stun, Spit, Dash, Coin, Victory, Defeat, Confirm, Error,
        Clank, Break, Shard, Chime, Gate, Talk, Select, Roar, Wave, Rumble, Pickup,
    }

    /// <summary>
    /// Placeholder sound effects, generated in code (little sine-wave blips), so the game has
    /// audio feedback before any real sounds exist. Swap for real AudioClips later.
    /// Usage from anywhere:  Sfx.Play(SfxType.Hit);   Sfx.Play(SfxType.Chime, 0.5f, 1.5f) = higher pitch.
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

        public static void Play(SfxType type, float volume = 0.5f) => Play(type, volume, 1f);

        /// <summary>Plays a sound at a pitch (1 = normal, 2 = one octave up).</summary>
        public static void Play(SfxType type, float volume, float pitch)
        {
            if (source == null) return;
            if (!clips.TryGetValue(type, out AudioClip clip) || clip == null)
            {
                clip = Generate(type);
                clips[type] = clip;
            }
            if (Mathf.Approximately(pitch, 1f))
            {
                source.PlayOneShot(clip, volume);
                return;
            }
            // PlayOneShot shares the source's pitch, so pitched sounds get their own short-lived source.
            var extra = source.gameObject.AddComponent<AudioSource>();
            extra.playOnAwake = false;
            extra.spatialBlend = 0f;
            extra.pitch = pitch;
            extra.PlayOneShot(clip, volume);
            Object.Destroy(extra, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        // Each sound is a little melody: (frequency in Hz, length in seconds). 0 Hz = silence.
        private static AudioClip Generate(SfxType type)
        {
            switch (type)
            {
                case SfxType.Jump:    return Tones(type, 0.5f, (440f, 0.04f), (660f, 0.06f));
                case SfxType.Land:    return Tones(type, 0.5f, (140f, 0.06f));
                case SfxType.Swing:   return Tones(type, 0.35f, (900f, 0.03f), (700f, 0.04f));
                case SfxType.Hit:     return Tones(type, 0.8f, (220f, 0.04f), (330f, 0.06f));
                case SfxType.Hurt:    return Tones(type, 0.9f, (300f, 0.06f), (180f, 0.14f));
                case SfxType.Reflect: return Tones(type, 0.7f, (784f, 0.05f), (1175f, 0.12f));
                case SfxType.BossHit: return Tones(type, 0.9f, (160f, 0.05f), (240f, 0.08f));
                case SfxType.Stun:    return Tones(type, 0.7f, (988f, 0.07f), (784f, 0.07f), (988f, 0.07f), (784f, 0.12f));
                case SfxType.Spit:    return Tones(type, 0.5f, (330f, 0.05f), (523f, 0.07f));
                case SfxType.Dash:    return Tones(type, 0.4f, (600f, 0.03f), (900f, 0.05f));
                case SfxType.Coin:    return Tones(type, 0.6f, (988f, 0.06f), (1319f, 0.18f));
                case SfxType.Victory: return Tones(type, 0.8f, (523f, 0.1f), (659f, 0.1f), (784f, 0.1f), (1047f, 0.45f));
                case SfxType.Defeat:  return Tones(type, 0.8f, (392f, 0.15f), (330f, 0.15f), (262f, 0.4f));
                case SfxType.Confirm: return Tones(type, 0.5f, (659f, 0.05f), (988f, 0.1f));
                case SfxType.Clank:   return Tones(type, 0.6f, (1400f, 0.02f), (1900f, 0.05f), (1250f, 0.06f));
                case SfxType.Break:   return Tones(type, 0.9f, (110f, 0.05f), (90f, 0.08f), (70f, 0.18f));
                case SfxType.Shard:   return Tones(type, 0.6f, (1047f, 0.07f), (1319f, 0.07f), (1568f, 0.07f), (2093f, 0.3f));
                case SfxType.Chime:   return Tones(type, 0.55f, (1047f, 0.5f));
                case SfxType.Gate:    return Tones(type, 0.7f, (262f, 0.12f), (392f, 0.12f), (523f, 0.12f), (784f, 0.4f));
                case SfxType.Talk:    return Tones(type, 0.3f, (520f, 0.035f), (0f, 0.02f), (600f, 0.035f));
                case SfxType.Select:  return Tones(type, 0.3f, (880f, 0.04f));
                case SfxType.Roar:    return Tones(type, 0.9f, (98f, 0.12f), (82f, 0.12f), (110f, 0.12f), (73f, 0.3f));
                case SfxType.Wave:    return Tones(type, 0.6f, (523f, 0.08f), (659f, 0.08f), (392f, 0.2f));
                case SfxType.Rumble:  return Tones(type, 0.8f, (60f, 0.1f), (55f, 0.1f), (65f, 0.1f), (50f, 0.2f));
                case SfxType.Pickup:  return Tones(type, 0.6f, (659f, 0.06f), (880f, 0.06f), (1175f, 0.2f));
                default:              return Tones(type, 0.5f, (196f, 0.12f), (165f, 0.16f));   // Error: soft "bonk"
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
                    float env = Mathf.Min(1f, i / 300f) * Mathf.Exp(-3.5f * t / length);   // Quick attack, soft decay.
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
