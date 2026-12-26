using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Rivals
{
    /// <summary>
    /// RIVAL: ZEPHYRA THE GALE DANCER (Whisper-Ring, the Festival Stage).
    ///
    /// Who: the star dancer of the Whisper-Ring sky festival, a masked bird-folk acrobat with twin wind fans.
    /// The Storm-Crow (Volt) was her dance partner until the Squall's song got into his head. She won't let
    /// anyone near him who can't keep up with her: if you can't win a dance, you can't save him.
    ///
    /// Her skill set (FAST and airy: never where you left her):
    ///   GALE FANS      flicks wind blades along the floor and at head height. Hit one back with J (rush):
    ///                  it blows her off her feet (dizzy).
    ///   DANCE DASH     a spinning dash straight through you, across the stage. Jump over her.
    ///   FEATHER RAIN   leaps high and rains feather columns where you stand (each spot glows first).
    ///   CYCLONE        (phase 2) spins into a whirlwind: get out of the ring before it bursts.
    ///   MIRROR DANCE   (phase 3) blades from BOTH walls while she dashes.
    /// </summary>
    public class ZephyraGaleDancer : RivalBoss
    {
        private static readonly Color Wind = new Color(1.4f, 2.8f, 2.6f);
        private Projectile blade;

        protected override int DefaultFightHealth => 32;

        protected override FolkStyle Style => new FolkStyle
        {
            Look = FolkLook.Gale, Gear = FolkGear.Fan, Cape = true, Size = 1.22f, Bulk = 0.9f, Rim = 0.012f,
            Skin = new Color(0.95f, 0.86f, 0.78f), Cloth = new Color(0.2f, 0.62f, 0.66f), Trim = new Color(0.92f, 0.92f, 1f), Glow = Wind,
        };

        protected override string[] PhaseTexts => new[]
        {
            "THE TEMPO RISES!", "Zephyra adds the CYCLONE: get out of the ring!",
            "THE MIRROR DANCE!", "Blades from both walls. Keep your rhythm!",
        };

        protected override void Awake()
        {
            base.Awake();
            blade = MakeShotTemplate("Wind Blade", Wind, 0.36f, true, 0f, 3.5f);
        }

        protected override IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.3f);
            int cycle = 0;
            while (!Health.IsDead)
            {
                yield return GaleFans(Phase2 ? 3 : 2);
                yield return new WaitForSeconds(Phase2 ? 0.3f : 0.5f);
                switch (cycle % 3)
                {
                    case 0: yield return DanceDash(); break;
                    case 1: yield return FeatherRain(); break;
                    default: if (Phase2) yield return Cyclone(); else yield return DanceDash(); break;
                }
                yield return new WaitForSeconds(Phase2 ? 0.35f : 0.6f);
                cycle++;
            }
        }

        private IEnumerator GaleFans(int count)
        {
            // Hop back to a good distance first.
            FacePlayer();
            if (DistToPlayer < 4f) { Move = "Spin"; yield return Leap(transform.position.x - facing * 3f, 0f, 1.6f, 0.4f); FacePlayer(); }
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                Move = "Windup";
                yield return new WaitForSeconds(Phase2 ? 0.32f : 0.45f);
                Move = "Throw";
                bool high = i % 2 == 1;
                Vector2 from = (Vector2)transform.position + new Vector2(facing * 0.9f, high ? 1.7f : 0.55f);
                BossKit.Shot(blade, from, new Vector2(facing * (Phase2 ? 10f : 8.5f), 0f), transform);
                if (Phase3) BossKit.Shot(blade, new Vector2(-facing * 12f, high ? 0.55f : 1.7f), new Vector2(facing * 7f, 0f), transform);
                Sfx.Play(SfxType.Swing, 0.5f, 1.4f);
                yield return new WaitForSeconds(0.3f);
            }
            Move = "Idle";
        }

        private IEnumerator DanceDash()
        {
            FacePlayer();
            float target = facing > 0 ? wallLimit - 0.5f : -wallLimit + 0.5f;
            Move = "Dance";
            BossKit.Zone(new Vector2((transform.position.x + target) * 0.5f, 0.8f), new Vector2(Mathf.Abs(target - transform.position.x), 1.6f), Phase2 ? 0.5f : 0.7f, 0.02f, Wind * 0.5f, 0, 0f, null, ZoneLook.Beam);
            yield return new WaitForSeconds(Phase2 ? 0.5f : 0.7f);
            Move = "Spin";
            Sfx.Play(SfxType.Dash, 0.6f, 1.3f);
            yield return DashTo(target, Phase2 ? 17f : 14f, true, Wind, 1.4f);
            if (Phase3)
            {
                yield return new WaitForSeconds(0.25f);
                BossKit.Shot(blade, new Vector2(-target, 0.55f), new Vector2(Mathf.Sign(target) * 8f, 0f), transform);
            }
            Move = "Bow";   // A flourish: open for a moment.
            yield return new WaitForSeconds(0.6f);
            Move = "Idle";
        }

        private IEnumerator FeatherRain()
        {
            Move = "Cast";
            yield return Leap(Mathf.Clamp(transform.position.x * 0.5f, -6f, 6f), 5.5f, 1.5f, 0.55f);
            Move = "Dance";
            int drops = Phase3 ? 5 : Phase2 ? 4 : 3;
            for (int i = 0; i < drops; i++)
            {
                BossKit.Zone(new Vector2(PlayerX, 2.5f), new Vector2(1.3f, 5f), 0.65f, 0.28f, Wind, 1, 8f);
                Sfx.Play(SfxType.Chime, 0.35f, 1.6f);
                yield return new WaitForSeconds(Phase2 ? 0.42f : 0.55f);
            }
            Move = "Spin";
            yield return Leap(transform.position.x, 0f, 0.4f, 0.4f);
            Move = "Pant";   // Landed hard: open.
            yield return new WaitForSeconds(0.7f);
            Move = "Idle";
        }

        private IEnumerator Cyclone()
        {
            Move = "Spin";
            Hud.Toast("Cyclone! Get out of the ring!", Hud.Gold);
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.5f;
            BossKit.Zone(c, new Vector2(6f, 3.2f), 1.0f, 0.35f, Wind, 1, 13f, null, ZoneLook.Burst);
            yield return new WaitForSeconds(1.0f);
            ArenaCamera.Shake(0.35f, 0.3f);
            for (int s = -1; s <= 1; s += 2) BossKit.Wave(transform.position.x + s * 3.2f, 0f, s, 9f, 12.5f, 0.7f, Wind);
            yield return new WaitForSeconds(0.5f);
            Move = "Idle";
        }
    }
}
