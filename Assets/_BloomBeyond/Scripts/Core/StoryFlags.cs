namespace BloomBeyond.Core
{
    /// <summary>
    /// One-off story beats, saved in SaveData.storyFlags. Dialogue and PIP lines check these (and the
    /// Star-Seed count) so nobody repeats a finished beat or spoils the Corvus twist early.
    /// The order they're set in is the story order (see Docs/GameDesignDocument.md, "Story flow").
    /// </summary>
    public static class StoryFlags
    {
        public const string IntroSlidesSeen = "introSlidesSeen";
        public const string ColdOpenDone = "coldOpenDone";
        public const string CorvusMet = "corvusMet";
        public const string TrainingDone = "trainingDone";
        public const string FeatherSeen = "featherSeen";                 // Foreshadowing, Glimmermarsh.
        public const string SilhouetteSeen = "corvusSilhouetteSeen";     // Foreshadowing, Cinder-4 (needs 1 Star-Seed).
        public const string CorvusRevealed = "corvusRevealed";
        public const string LumenWarned = "lumenWarned";

        public static bool Has(string flag)
        {
            GameFlow flow = GameFlow.Instance;
            return flow != null && flow.Data.storyFlags.Contains(flag);
        }

        /// <summary>Sets and saves. Returns true the first time.</summary>
        public static bool Set(string flag)
        {
            GameFlow flow = GameFlow.Ensure();
            if (flow.Data.storyFlags.Contains(flag)) return false;
            flow.Data.storyFlags.Add(flag);
            flow.Save();
            return true;
        }

        /// <summary>Star-Seeds collected (today: main planets cleared; "Power Cores" in the v2 build).</summary>
        public static int StarSeeds => GameFlow.Instance != null ? GameFlow.Instance.PowerCores : 0;

        /// <summary>Is it safe to call Corvus a friend? False once he's unmasked.</summary>
        public static bool CorvusStillSecret => !Has(CorvusRevealed);
    }
}
