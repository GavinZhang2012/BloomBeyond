using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A surprise rival on the way back out: an AmbushGate that stays asleep until the room's goal
    /// (or boss) is done, then springs when you walk back through its zone. Put its zone on the route
    /// between the goal and the exit, and leave 'startArmed' off.
    /// </summary>
    public class ExitChallenger : AmbushGate
    {
        [SerializeField] private LevelGoal goal;
        [SerializeField] private string challengerName = "A rival blocks the way home!";

        protected override void Start()
        {
            base.Start();
            if (goal != null) goal.Reached += Arm;
        }

        protected override void OnTriggered()
        {
            Hud.Banner("CHALLENGER!", challengerName, 1.8f, Hud.Coral);
            Sfx.Play(SfxType.Roar, 0.5f);
        }
    }
}
