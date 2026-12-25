using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Rivals
{
    /// <summary>
    /// RIVAL: BRAKKA THE FORGE-KNIGHT (Cinder-4, the Anvil Crater).
    ///
    /// Who: the last knight of the Ember Forge, the great smithy the rock nomads built inside Cinder-4's crater.
    /// The Forge went cold years ago. Corvus promised her he would relight it, if she brings him the hero's
    /// Power Cores. She isn't cruel, just desperate (and very, very strong).
    ///
    /// Her skill set (a heavy hitter: slow, huge, every swing telegraphed):
    ///   HAMMER COMBO   two side swings and an overhead smash (the smash sends low sparks along the floor: jump).
    ///   ANVIL LEAP     a huge jump onto you: a glowing ring shows the landing, then a shockwave both ways.
    ///   FORGE ERUPTION she plants the hammer and fire columns burst from the floor, marching toward you.
    ///   MOLTEN GUARD   (phase 2) she glows and BLOCKS everything... except the L heavy, which cracks the guard
    ///                  and leaves her dizzy. Hit her during the guard with J and it clanks off.
    ///   HAMMER THROW   (phase 3) the hammer spins out across the arena and comes back. Jump it twice.
    /// </summary>
    public class BrakkaForgeKnight : RivalBoss
    {
        private static readonly Color Ember = new Color(3f, 1.2f, 0.25f);
        private bool toldGuard;

        protected override int DefaultFightHealth => 30;

        protected override FolkStyle Style => new FolkStyle
        {
            Look = FolkLook.Forge, Gear = FolkGear.Hammer, Cape = true, Size = 1.3f, Bulk = 1.35f, Rim = 0.014f,
            Skin = new Color(0.55f, 0.36f, 0.28f), Cloth = new Color(0.45f, 0.14f, 0.1f), Trim = new Color(0.22f, 0.2f, 0.22f), Glow = Ember,
        };

        protected override string[] PhaseTexts => new[]
        {
            "THE FORGE BURNS!", "Brakka raises her MOLTEN GUARD: only L can crack it",
            "BRAKKA'S LAST STAND!", "She throws the hammer now: jump it on the way out AND back",
        };

        protected override void Awake()
        {
            base.Awake();
            if (bodyHurtbox != null)
            {
                bodyHurtbox.Blocked += () => { squash = new Vector2(1.05f, 0.96f); };
                bodyHurtbox.ArmorBroken += () => Stun(2.4f, "GUARD BROKEN! She's open!");
            }
        }

        protected override IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.4f);
            int cycle = 0;
            while (!Health.IsDead)
            {
                yield return HammerCombo();
                yield return new WaitForSeconds(Phase2 ? 0.35f : 0.6f);
                switch (cycle % 3)
                {
                    case 0: yield return AnvilLeap(); break;
                    case 1: yield return ForgeEruption(); break;
                    default:
                        if (Phase3) yield return HammerThrow();
                        else if (Phase2) yield return MoltenGuard();
                        else yield return AnvilLeap();
                        break;
                }
                if (Phase2 && cycle % 2 == 1) yield return MoltenGuard();
                yield return new WaitForSeconds(Phase2 ? 0.4f : 0.7f);
                cycle++;
            }
        }

        private IEnumerator HammerCombo()
        {
            yield return Approach(2.6f, Phase2 ? 4.2f : 3.4f);
            float warn = Phase2 ? 0.38f : 0.5f;
            yield return Swing(2.6f, 2.0f, warn, Ember);
            yield return Swing(2.6f, 2.0f, warn * 0.8f, Ember, "Windup", "Throw");
            // The smash: higher windup, a bigger area and sparks along the floor.
            FacePlayer();
            Move = "Cast";
            Vector2 c = (Vector2)transform.position + new Vector2(facing * 1.7f, 1.1f);
            BossKit.Zone(c, new Vector2(2.6f, 2.2f), warn + 0.15f, 0.2f, Ember, 1, 12f, null, ZoneLook.Burst);
            yield return new WaitForSeconds(warn + 0.15f);
            Move = "Slam";
            squash = new Vector2(1.2f, 0.8f);
            ArenaCamera.Shake(0.35f, 0.25f);
            Sfx.Play(SfxType.Break, 0.6f, 0.8f);
            BossKit.Wave(transform.position.x + facing * 2.6f, 0f, facing, 9f, 12.5f, 0.75f, Ember);
            yield return new WaitForSeconds(0.55f);
            Move = "Idle";
        }

        private IEnumerator AnvilLeap()
        {
            Move = "Brace";
            float x = Mathf.Clamp(PlayerX, -wallLimit, wallLimit);
            BossKit.Zone(new Vector2(x, 1.1f), new Vector2(3.0f, 2.2f), 0.95f, 0.22f, Ember, 1, 12f, null, ZoneLook.Burst);
            yield return new WaitForSeconds(0.3f);
            Move = "Cast";
            yield return Leap(x, 0f, 5.5f, 0.65f);
            Move = "Slam";
            squash = new Vector2(1.45f, 0.62f);
            ArenaCamera.Shake(0.55f, 0.35f);
            Sfx.Play(SfxType.Break, 0.8f, 0.6f);
            for (int s = -1; s <= 1; s += 2) BossKit.Wave(x + s * 1.4f, 0f, s, Phase3 ? 10f : 8.5f, 12.5f, 0.8f, Ember);
            yield return new WaitForSeconds(0.7f);   // Open after landing.
            Move = "Idle";
        }

        private IEnumerator ForgeEruption()
        {
            FacePlayer();
            Move = "Slam";
            Hud.Toast("Forge Eruption! Keep moving away from the fire!", Hud.Gold);
            ArenaCamera.Shake(0.3f, 0.2f);
            Sfx.Play(SfxType.Rumble, 0.7f);
            float x = transform.position.x + facing * 1.8f;
            int count = Phase2 ? 6 : 4;
            for (int i = 0; i < count && Mathf.Abs(x) < 12f; i++)
            {
                BossKit.Zone(new Vector2(x, 1.9f), new Vector2(1.4f, 3.8f), 0.6f, 0.35f, Ember, 1, 9f);
                x += facing * 2.1f;
                yield return new WaitForSeconds(0.18f);
            }
            if (Phase3)   // ...and a second line from the far wall toward her.
                for (int i = 0; i < 4; i++)
                {
                    BossKit.Zone(new Vector2(-facing * (11.5f - i * 2.3f), 1.9f), new Vector2(1.4f, 3.8f), 0.6f, 0.35f, Ember, 1, 9f);
                    yield return new WaitForSeconds(0.18f);
                }
            yield return new WaitForSeconds(0.8f);
            Move = "Idle";
        }

        private IEnumerator MoltenGuard()
        {
            if (bodyHurtbox == null) yield break;
            Move = "Brace";
            bodyHurtbox.Armored = true;
            bodyHurtbox.BreakableByHeavy = true;
            if (!toldGuard) { toldGuard = true; Hud.Toast("Molten Guard! J clanks off. Crack it with L (heavy)!", Hud.Coral); }
            Sfx.Play(SfxType.Roar, 0.4f, 0.8f);
            var flare = Rig != null ? Rig.Flare : null;
            if (Rig != null) Rig.Flare = () => 1f;
            // She advances slowly behind the guard.
            for (float t = 0f; t < (Phase3 ? 2.2f : 2.8f) && bodyHurtbox.Armored; t += Time.deltaTime)
            {
                FacePlayer();
                if (DistToPlayer > 1.5f) transform.position += Vector3.right * (facing * 1.4f * Time.deltaTime);
                yield return null;
            }
            bodyHurtbox.Armored = false;
            if (Rig != null) Rig.Flare = flare;
            Move = "Idle";
        }

        private IEnumerator HammerThrow()
        {
            FacePlayer();
            Move = "Windup";
            Vector3 from = transform.position + new Vector3(facing * 0.8f, 1.0f, 0f);
            Vector3 to = new Vector3(facing * 11.5f, 0.75f, 0f);
            BossKit.Zone(new Vector2((from.x + to.x) * 0.5f, 0.75f), new Vector2(Mathf.Abs(to.x - from.x), 0.9f), 0.55f, 0.05f, Ember * 0.6f, 0, 0f, null, ZoneLook.Beam);
            yield return new WaitForSeconds(0.55f);
            Move = "Throw";
            Boomerang.Throw(from + Vector3.down * 0.25f, to, 0.9f, true, Ember, new Vector2(0.9f, 0.9f));
            yield return new WaitForSeconds(1.9f);
            Move = "Idle";
        }

        protected override void OnStunStart()
        {
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
        }
    }
}
