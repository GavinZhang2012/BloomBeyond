using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// An AmbushGate for a mini-boss: walk in, the barriers rise, the boss bar appears and the fight
    /// starts. Beat it and the barriers sink. If the player loses, call ResetGate() and the boss resets.
    /// Leave 'startArmed' off and call Arm() once the quest has been accepted.
    /// </summary>
    public class BossArenaGate : AmbushGate
    {
        [SerializeField] private Boss boss;
        [SerializeField] private string bannerTitle = "MINI-BOSS";
        [SerializeField] private float introSeconds = 1.2f;

        public Boss Boss => boss;

        protected override Health[] ExtraFoes() => boss != null ? new[] { boss.GetComponent<Health>() } : new Health[0];

        protected override void OnTriggered()
        {
            if (boss == null) return;
            Hud.Banner(bannerTitle, boss.DisplayName, introSeconds, Hud.Coral);
            Hud.TrackBoss(boss.Health, boss.DisplayName);
            Sfx.Play(SfxType.Roar, 0.55f);
            Invoke(nameof(StartBoss), introSeconds);
        }

        private void StartBoss()
        {
            if (State == GateState.Fighting && boss != null && !boss.Health.IsDead) boss.BeginFight();
        }

        public override void ResetGate()
        {
            CancelInvoke(nameof(StartBoss));
            base.ResetGate();
            Hud.TrackBoss(null, null);
        }
    }
}
