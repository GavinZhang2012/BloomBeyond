using System;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// The room's main objective pickup (a Star-Seed, a lantern...). Touch it to complete the goal.
    /// An ExitChallenger and a LevelExit can point at it: they wake up once it's reached.
    /// </summary>
    public class LevelGoal : PlayerZone
    {
        [SerializeField] private string title = "STAR-SEED GET!";
        [SerializeField] private string subtitle = "Now head back to the ship";
        [SerializeField] private Transform visual;
        [SerializeField] private string pipLine = "We got it! Let's get back to the ship.";

        public event Action Reached;
        public bool IsReached { get; private set; }

        private Vector3 basePos;

        protected override void Awake()
        {
            base.Awake();
            if (visual != null) basePos = visual.localPosition;
        }

        private void Update()
        {
            if (visual == null || IsReached) return;
            visual.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.2f;
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }

        protected override void OnPlayerEnter()
        {
            if (IsReached) return;
            IsReached = true;
            if (visual != null) visual.gameObject.SetActive(false);
            Sfx.Play(SfxType.Pickup, 0.7f);
            Hud.Banner(title, subtitle, 2.5f, Hud.Gold);
            if (!string.IsNullOrEmpty(pipLine)) Hud.Pip(pipLine, 4f);
            Reached?.Invoke();
        }
    }
}
