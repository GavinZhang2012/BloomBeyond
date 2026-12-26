using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// WORLD 2-3 BOSS: Tick-Tock, the Wilt King's clockwork mantis (inside Clockwood's great clock tower).
    /// It flies on brass wings and fights in rhythm: everything it does goes "tick... tock".
    ///   GEAR TOSS     flings spinning gears in an arc. Hit one back (J): it jams and crashes, STUNNED.
    ///   PENDULUM      swings its scythes: beams across the tower, LOW, HIGH, LOW... on the beat.
    ///   SCYTHE DIVE   dives to the floor, ARMORED, and skates across. Jump over! It's dazed at the wall.
    ///   CLOCK HANDS (50%+) the clock face's hands sweep the floor: columns march across, tick by tick.
    ///                 Stay ahead of them (or flash-step back through).
    /// </summary>
    public class TickTockMantis : VerdantBoss
    {
        protected override int DefaultFightHealth => 56;
        protected override Color Hdr => new Color(3f, 2.1f, 0.6f);
        protected override string ArmorHint => "Its brass plating is armored while it dives! Jump over, then strike!";
        protected override string[] PhaseTitles => new[]
        {
            "OVERWOUND!", "Tick-Tock speeds up. The clock hands start moving",
            "MIDNIGHT STRIKES!", "It chains its attacks, faster and faster!",
        };

        private float Beat => Phase3 ? 0.55f : Phase2 ? 0.7f : 0.85f;

        protected override IEnumerator Brain()
        {
            int attack = Phase2 ? Random.Range(0, 4) : step % 3;
            step++;
            switch (attack)
            {
                case 0:
                    move = "Gears"; yield return Gears();
                    if (Phase3) { move = "Pendulum"; yield return Pendulum(); }
                    break;
                case 1: move = "Pendulum"; yield return Pendulum(); break;
                case 2:
                    move = "Dive"; yield return Charge(Phase2 ? 16f : 13f, Phase2 ? 0.45f : 0.7f, "Scythe dive! JUMP over it!");
                    if (Phase3) { move = "Hands"; yield return ClockHands(); }
                    break;
                default: move = "Hands"; yield return ClockHands(); break;
            }
        }

        private IEnumerator Gears()
        {
            yield return MoveTo(new Vector3(Mathf.Clamp(-PlayerX * 0.5f, -6f, 6f), hoverY, 0f));
            int count = Phase3 ? 4 : Phase2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                Sfx.Play(SfxType.Select, 0.4f, 1.6f);   // tick
                yield return WindUp(Beat * 0.6f, new Vector2(1.15f, 1.1f), false);
                LobAtPlayer(1.2f);
                Sfx.Play(SfxType.Select, 0.4f, 1.1f);   // tock
                yield return new WaitForSeconds(Beat * 0.6f);
            }
            if (step <= 2) Hud.Toast("Knock its gears back with J!", Hud.Gold);
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator Pendulum()
        {
            yield return MoveTo(new Vector3(0f, hoverY + 0.8f, 0f));
            bool low = true;
            int count = Phase3 ? 6 : Phase2 ? 5 : 4;
            if (step <= 3) Hud.Toast("Pendulum! LOW swing: jump. HIGH swing: stay down. Keep the rhythm!", Hud.Gold);
            for (int i = 0; i < count; i++)
            {
                tiltTarget = low ? 25f : -25f;
                Beam(low, Beat);
                Sfx.Play(SfxType.Select, 0.45f, low ? 1.5f : 1.0f);
                yield return new WaitForSeconds(Beat + 0.35f);
                low = !low;
            }
            tiltTarget = 0f;
        }

        private IEnumerator ClockHands()
        {
            yield return MoveTo(new Vector3(0f, hoverY + 1f, 0f));
            Mood(true);
            // The hands sweep from the far side toward you. One tick is skipped (no column): stand there,
            // or flash-step back through the hands.
            float dir = PlayerX > 0f ? 1f : -1f;
            int safe = Random.Range(3, 8);
            if (step <= 5) Hud.Toast("The clock hands sweep! Find the skipped tick, or flash-step through!", Hud.Gold);
            float start = -dir * 11f;
            for (int i = 0; i < 11; i++)
            {
                float x = start + dir * i * 2.2f;
                if (i == safe)
                {
                    BossKit.Zone(new Vector2(x, 2.1f), new Vector2(2.2f, 4.2f), Beat * 0.9f, 0.2f, new Color(0.6f, 2.6f, 1.2f), 0);   // A green "safe" marker (no damage).
                    yield return new WaitForSeconds(Beat * 0.45f);
                    continue;
                }
                Strike(x, 2.2f, 4.2f, Beat * 0.9f);
                Sfx.Play(SfxType.Select, 0.35f, i % 2 == 0 ? 1.5f : 1.1f);
                yield return new WaitForSeconds(Beat * 0.45f);
            }
            Mood(false);
            yield return new WaitForSeconds(0.8f);
        }
    }
}
