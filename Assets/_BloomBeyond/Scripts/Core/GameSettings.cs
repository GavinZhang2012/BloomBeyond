using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Player preferences that aren't progress: sound on/off, music and effects volume, cinematic cutscenes
    /// on/off and reduced flashing (no impact frames, light pops or speed lines).
    /// Kept in PlayerPrefs (not the save file), so starting a new game doesn't reset them.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Volume steps the settings menu cycles through (index 0 = 100%).</summary>
        public static readonly float[] Steps = { 1f, 0.75f, 0.5f, 0.25f, 0f };

        private const string SoundKey = "bb_sound_on", MusicKey = "bb_music_step", SfxKey = "bb_sfx_step";
        private const string CinematicsKey = "bb_cinematics", FlashKey = "bb_reduce_flash";

        private static bool loaded;
        private static bool soundOn = true, cinematics = true, reduceFlashing;
        private static int musicStep, sfxStep;

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            soundOn = PlayerPrefs.GetInt(SoundKey, 1) != 0;
            musicStep = Mathf.Clamp(PlayerPrefs.GetInt(MusicKey, 0), 0, Steps.Length - 1);
            sfxStep = Mathf.Clamp(PlayerPrefs.GetInt(SfxKey, 0), 0, Steps.Length - 1);
            cinematics = PlayerPrefs.GetInt(CinematicsKey, 1) != 0;
            reduceFlashing = PlayerPrefs.GetInt(FlashKey, 0) != 0;
        }

        /// <summary>Master switch: off silences everything (music, effects, cutscenes).</summary>
        public static bool SoundOn { get { Load(); return soundOn; } }
        public static int MusicStep { get { Load(); return musicStep; } }
        public static int SfxStep { get { Load(); return sfxStep; } }
        /// <summary>One Piece-style camera cutscenes for big moments (boss intros and finishers, the rescue...).</summary>
        public static bool Cinematics { get { Load(); return cinematics; } }
        /// <summary>Photosensitivity: no black-and-white impact frames, bright light pops or speed lines.</summary>
        public static bool ReduceFlashing { get { Load(); return reduceFlashing; } }

        /// <summary>0..1 multipliers, with the master switch already applied.</summary>
        public static float MusicLevel => SoundOn ? Steps[MusicStep] : 0f;
        public static float SfxLevel => SoundOn ? Steps[SfxStep] : 0f;

        public static void ToggleSound() { Load(); soundOn = !soundOn; Save(); }
        public static void CycleMusic() { Load(); musicStep = (musicStep + 1) % Steps.Length; Save(); }
        public static void CycleSfx() { Load(); sfxStep = (sfxStep + 1) % Steps.Length; Save(); }
        public static void ToggleCinematics() { Load(); cinematics = !cinematics; Save(); }
        public static void ToggleReduceFlashing() { Load(); reduceFlashing = !reduceFlashing; Save(); }

        public static string Percent(int step) => Steps[step] <= 0f ? "OFF" : Mathf.RoundToInt(Steps[step] * 100f) + "%";

        private static void Save()
        {
            PlayerPrefs.SetInt(SoundKey, soundOn ? 1 : 0);
            PlayerPrefs.SetInt(MusicKey, musicStep);
            PlayerPrefs.SetInt(SfxKey, sfxStep);
            PlayerPrefs.SetInt(CinematicsKey, cinematics ? 1 : 0);
            PlayerPrefs.SetInt(FlashKey, reduceFlashing ? 1 : 0);
            PlayerPrefs.Save();
            Music.Refresh();
            Ambience.Refresh();
        }
    }
}
