using UnityEngine;

namespace BloomBeyond.Cutscenes
{
    /// <summary>
    /// The Mixamo clips the runtime cutscenes play on the hero through Timeline (they live outside Resources, so this
    /// asset holds the references). Made by the editor at Resources/Cutscenes/CinematicLibrary.asset; swap any clip in
    /// the Inspector to change a pose.
    /// </summary>
    [CreateAssetMenu(menuName = "Bloom Beyond/Cinematic Library", fileName = "CinematicLibrary")]
    public class CinematicLibrary : ScriptableObject
    {
        public const string ResourcePath = "Cutscenes/CinematicLibrary";

        [Tooltip("Boss finisher: the hero's power pose after the final hit.")]
        public AnimationClip victoryPose;
        [Tooltip("Rival defeat: the hero's cocky turn-away.")]
        public AnimationClip cockyPose;
        [Tooltip("Boss / rival intro: the hero squares up.")]
        public AnimationClip squareUp;

        private static CinematicLibrary cached;
        public static CinematicLibrary Get() => cached != null ? cached : (cached = Resources.Load<CinematicLibrary>(ResourcePath));
    }
}
