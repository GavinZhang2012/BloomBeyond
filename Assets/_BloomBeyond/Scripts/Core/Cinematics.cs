using System;
using System.Collections;
using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>The big moments that get a One Piece-style camera cutscene.</summary>
    public enum CinematicKind
    {
        BossIntro,       // An arena boss's entrance: establishing wide, then a dramatic push-in on the boss.
        BossFinisher,    // The final hit on an arena boss: impact frame, slow-mo knockback, hero power pose.
        RivalIntro,      // A rival duel's opening stare-down.
        RivalDefeat,     // The final hit on a rival: impact frame, slow-mo, over-the-shoulder, hero's cocky pose.
        ChampionDown,    // A gauntlet champion falls (short; play carries on underneath).
        RescueArrival,   // Cold open: Corvus lands between the botanist and Mudjaw.
        RescueStandoff,  // Cold open: Mudjaw winds up to charge Corvus.
        RescueBlow,      // Cold open: Corvus's one blow sends Mudjaw flying.
    }

    /// <summary>Who's in the shot. Hero = our side (the player, or Corvus in the rescue); Target = the foe.</summary>
    public sealed class CinematicRequest
    {
        public CinematicKind Kind;
        public Transform Hero;
        public Transform Target;
        public CinematicRequest(CinematicKind kind, Transform hero, Transform target) { Kind = kind; Hero = hero; Target = target; }
    }

    /// <summary>
    /// Asks for a cutscene from gameplay code. The cutscene system itself lives in the BloomBeyond.Cutscenes
    /// assembly (Timeline + Cinemachine) and plugs itself in here at startup, so the game still works,
    /// just without the camera work, if it's missing or the player turned cinematics off in Settings.
    ///
    ///   yield return Cinematics.Play(req);   // wait for it to finish (boss finishers)
    ///   Cinematics.Start(req);               // fire and forget: the action carries on underneath (the rescue)
    /// </summary>
    public static class Cinematics
    {
        /// <summary>Set by the cutscene system: starts one and calls 'done' when it ends; false if it couldn't start.</summary>
        public static Func<CinematicRequest, Action, bool> Starter;

        public static bool Available => Starter != null && GameSettings.Cinematics && (!Application.isBatchMode || ForceInBatch);

        /// <summary>Probes and automated tests: allow cutscenes in batch mode (off by default so tests stay fast).</summary>
        public static bool ForceInBatch;

        /// <summary>Plays a cutscene and waits for it to end (returns at once if none can play).</summary>
        public static IEnumerator Play(CinematicRequest request)
        {
            bool done = false;
            if (!Begin(request, () => done = true)) yield break;
            float limit = Time.realtimeSinceStartup + 12f;   // Never hang the game on a broken cutscene.
            while (!done && Time.realtimeSinceStartup < limit) yield return null;
        }

        /// <summary>Starts a cutscene without waiting. Returns whether one started.</summary>
        public static bool Start(CinematicRequest request) => Begin(request, null);

        /// <summary>Whether the last Play/Start actually started a cutscene (so callers can fall back to their old effect).</summary>
        public static bool LastStarted { get; private set; }

        private static bool Begin(CinematicRequest request, Action done)
        {
            LastStarted = false;
            if (!Available || request == null || request.Hero == null) return false;
            try { LastStarted = Starter(request, done); }
            catch (Exception e) { Debug.LogException(e); }
            return LastStarted;
        }
    }
}
