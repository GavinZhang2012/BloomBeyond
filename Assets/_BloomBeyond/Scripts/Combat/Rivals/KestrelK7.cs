using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Rivals
{
    /// <summary>
    /// RIVAL: K-7 "KESTREL" (Whisper-Ring, the Wreck of the Sky Barge).
    ///
    /// Who: a scout android built long ago by the Hollow (the same makers as the Warden). Its one directive:
    /// find Power Core energy and bring it to the Hollow Core. It has been tracking the hero's ship since
    /// Glimmermarsh, and it has finally cornered you in an old sky barge wreck.
    ///
    /// Its skill set (ranged, precise, mechanical):
    ///   SEEKER MISSILES  little red missiles that curve toward you for a second, then fly straight.
    ///                    REFLECT one with J: it overloads K-7 (dizzy).
    ///   LASER GRID       target lines sweep the floor, then fire: stand in the gaps.
    ///   JET DASH         it lifts off on its jets and rams across the arena at waist height: jump it.
    ///   ORBITAL STRIKE   (phase 2) a red reticle chases you, locks... and a beam drops from orbit.
    ///   OVERCLOCK        (phase 3) everything fires faster, and missiles come in bigger swarms.
    /// </summary>
    public class KestrelK7 : RivalBoss
    {
        private static readonly Color Laser = new Color(3f, 0.5f, 0.35f);
        private Projectile missile;

        protected override int DefaultFightHealth => 28;

        protected override FolkStyle Style => new FolkStyle
        {
            Look = FolkLook.Android, Gear = FolkGear.Blaster, Size = 1.25f, Bulk = 1.05f, Rim = 0.014f,
            Skin = new Color(0.2f, 0.21f, 0.25f), Cloth = new Color(0.25f, 0.26f, 0.3f), Trim = new Color(0.86f, 0.88f, 0.92f), Glow = Laser,
        };

        protected override string[] PhaseTexts => new[]
        {
            "WARNING: COMBAT MODE 2", "K-7 unlocks the ORBITAL STRIKE: keep moving under the reticle",
            "OVERCLOCK!", "K-7 pushes past its limits: bigger swarms, faster lasers",
        };

        protected override void Awake()
        {
            base.Awake();
            missile = MakeShotTemplate("Seeker Missile", Laser, 0.3f, true, 0f, 4f);
        }

        protected override IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.3f);
            int cycle = 0;
            while (!Health.IsDead)
            {
                yield return SeekerMissiles(Phase3 ? 5 : Phase2 ? 4 : 3);
                yield return new WaitForSeconds(Phase3 ? 0.25f : 0.5f);
                switch (cycle % 3)
                {
                    case 0: yield return LaserGrid(); break;
                    case 1: yield return JetDash(); break;
                    default: if (Phase2) yield return OrbitalStrike(); else yield return LaserGrid(); break;
                }
                if (Phase3 && cycle % 2 == 0) yield return OrbitalStrike();
                yield return new WaitForSeconds(Phase3 ? 0.3f : 0.6f);
                cycle++;
            }
        }

        private IEnumerator SeekerMissiles(int count)
        {
            FacePlayer();
            Move = "Aim";
            yield return new WaitForSeconds(Phase3 ? 0.35f : 0.5f);
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                Vector2 from = (Vector2)transform.position + new Vector2(facing * 0.8f, 1.5f);
                float up = (i - (count - 1) * 0.5f) * 2.2f;
                Projectile p = BossKit.Shot(missile, from, new Vector2(facing * 5f, 3f + up), transform);
                if (p != null)
                {
                    var h = p.gameObject.AddComponent<ShotHoming>();
                    h.Target = player; h.Seconds = 1.0f; h.Speed = Phase3 ? 9f : 7.5f; h.DegreesPerSecond = 220f;
                }
                Sfx.Play(SfxType.Spit, 0.4f, 1.6f);
                if (Rig != null) Rig.Play(FolkAct.Throw, 0.05f);
                yield return new WaitForSeconds(Phase3 ? 0.18f : 0.28f);
            }
            Move = "Idle";
            yield return new WaitForSeconds(0.4f);
        }

        private IEnumerator LaserGrid()
        {
            Move = "Cast";
            Hud.Toast("Laser grid! Stand in a gap!", Hud.Gold);
            float warn = Phase3 ? 0.6f : 0.85f;
            for (int pass = 0; pass < 2; pass++)
            {
                float start = -11.5f + pass * 2.3f;
                for (float x = start; x <= 11.5f; x += 4.6f)
                    BossKit.Zone(new Vector2(x, 4f), new Vector2(1.1f, 8f), warn, 0.3f, Laser, 1, 8f, null, ZoneLook.Column);
                Sfx.Play(SfxType.Chime, 0.4f, 0.5f);
                yield return new WaitForSeconds(warn + 0.45f);
            }
            if (Phase2)   // ...then a low sweep across everything: jump!
            {
                BossKit.Zone(new Vector2(0f, 0.45f), new Vector2(25f, 0.6f), warn, 0.3f, Laser, 1, 8f, null, ZoneLook.Beam);
                yield return new WaitForSeconds(warn + 0.4f);
            }
            Move = "Idle";
        }

        private IEnumerator JetDash()
        {
            FacePlayer();
            Move = "Brace";
            float target = facing > 0 ? wallLimit - 0.5f : -wallLimit + 0.5f;
            yield return Leap(transform.position.x, 0.4f, 0.4f, 0.3f);
            BossKit.Zone(new Vector2((transform.position.x + target) * 0.5f, 1.15f), new Vector2(Mathf.Abs(target - transform.position.x), 1.1f), Phase3 ? 0.45f : 0.65f, 0.02f, Laser * 0.6f, 0, 0f, null, ZoneLook.Beam);
            yield return new WaitForSeconds(Phase3 ? 0.45f : 0.65f);
            Move = "Charge";
            Sfx.Play(SfxType.Dash, 0.7f, 0.8f);
            yield return DashTo(target, Phase3 ? 20f : 16f, true, Laser, 1.5f);
            ArenaCamera.Shake(0.3f, 0.2f);
            yield return Leap(transform.position.x, 0f, 0.2f, 0.25f);
            Move = "Pant";   // Venting heat: open.
            yield return new WaitForSeconds(0.75f);
            Move = "Idle";
        }

        private IEnumerator OrbitalStrike()
        {
            Move = "Point";
            Hud.Toast("ORBITAL STRIKE: keep moving!", Hud.Coral);
            var reticle = new GameObject("Reticle").transform;
            reticle.position = new Vector3(PlayerX, 0.05f, 0f);
            RigKit.GlowPart("Ring", reticle, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.6f, 0.02f, 1.6f), Laser);
            RigKit.GlowPart("Dot", reticle, PrimitiveType.Sphere, Vector3.up * 0.1f, Vector3.one * 0.25f, Laser);
            int strikes = Phase3 ? 3 : 2;
            for (int s = 0; s < strikes; s++)
            {
                for (float t = 0f; t < (Phase3 ? 0.8f : 1.1f); t += Time.deltaTime)
                {
                    reticle.position = Vector3.MoveTowards(reticle.position, new Vector3(PlayerX, 0.05f, 0f), 7f * Time.deltaTime);
                    reticle.Rotate(0f, 400f * Time.deltaTime, 0f);
                    yield return null;
                }
                BossKit.Zone(new Vector2(reticle.position.x, 4.5f), new Vector2(1.8f, 9f), 0.4f, 0.35f, Laser, 1, 10f);
                yield return new WaitForSeconds(0.55f);
            }
            Destroy(reticle.gameObject);
            Move = "Idle";
        }
    }
}
