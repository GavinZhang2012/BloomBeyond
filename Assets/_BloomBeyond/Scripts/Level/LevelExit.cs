using System;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// The way out (the ship's landing pad). Walk onto it once the goal is done and the room is
    /// complete; before that, PIP reminds you what's left.
    /// </summary>
    public class LevelExit : PlayerZone
    {
        [SerializeField] private LevelGoal goal;
        [SerializeField] private string notYet = "Not yet! We still need the Star-Seed.";

        public event Action Completed;
        public bool IsCompleted { get; private set; }

        private float nextNagAt;

        protected override void OnPlayerEnter()
        {
            if (IsCompleted) return;
            if (goal != null && !goal.IsReached)
            {
                if (Time.time < nextNagAt) return;
                nextNagAt = Time.time + 5f;
                Hud.Pip(notYet, 3f);
                return;
            }
            IsCompleted = true;
            Sfx.Play(SfxType.Victory, 0.6f);
            Completed?.Invoke();
        }
    }
}
