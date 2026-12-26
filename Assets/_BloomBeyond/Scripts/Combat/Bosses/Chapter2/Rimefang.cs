using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// WORLD 2-2 BOSS: Rimefang, the Wilt King's frost wolf (a frozen lake under the aurora).
    ///   POUNCE        crouches, then leaps where you stand, two or three times. Each landing cracks the ice.
    ///   SNOWBALL      flings a packed snowball in an arc. Hit it back (J): it's STUNNED.
    ///   ICICLE RAIN   howls at the sky: icicles fall in a row of columns. One gap is safe (it moves).
    ///   FROST BREATH  breathes a beam across the lake: LOW (jump) or HIGH (stay down), alternating.
    ///   BLIZZARD HOWL (50%+) a howl so loud it sends tall ice waves both ways. Flash-step through them.
    /// </summary>
    public class Rimefang : VerdantBoss
    {
        protected override int DefaultFightHealth => 50;
        protected override Color Hdr => new Color(1.4f, 2.2f, 3.2f);
        protected override string[] PhaseTitles => new[]
        {
            "THE BLIZZARD RISES!", "Rimefang howls up ice waves",
            "WHITEOUT!", "Faster pounces, no breathers!",
        };

        protected override IEnumerator Brain()
        {
            int attack = Phase2 ? Random.Range(0, 5) : step % 4;
            step++;
            switch (attack)
            {
                case 0: move = "Pounce"; yield return Pounces(); break;
                case 1:
                    move = "Snowball"; yield return Snowballs();
                    if (Phase3) { move = "Pounce"; yield return Pounces(); }
                    break;
                case 2: move = "Icicles"; yield return Icicles(); break;
                case 3: move = "Breath"; yield return Breath(); break;
                default:
                    move = "Howl"; yield return Howl();
                    if (Phase3) { move = "Icicles"; yield return Icicles(); }
                    break;
            }
        }

        private IEnumerator Pounces()
        {
            int count = Phase3 ? 4 : Phase2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                yield return WindUp(Phase2 ? 0.35f : 0.55f, new Vector2(1.25f, 0.75f));
                float x = PlayerX;
                Strike(x, 2.6f, 1.2f, Phase2 ? 0.45f : 0.6f, 1, ZoneLook.Burst);
                yield return Leap(x, 4.2f, Phase2 ? 0.5f : 0.6f);
                Mood(false);
                yield return new WaitForSeconds(Phase3 ? 0.15f : 0.35f);
            }
            if (!Phase3)
            {
                // Out of breath: the opening.
                yield return Daze(dazeTime * 0.7f);
            }
        }

        private IEnumerator Snowballs()
        {
            yield return MoveTo(new Vector3(AwaySide * 7f, 0f, 0f), 1.3f);
            int count = Phase2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                yield return WindUp(0.5f, new Vector2(0.9f, 1.15f), false);
                LobAtPlayer(1.25f);
                yield return new WaitForSeconds(0.5f);
            }
            if (step <= 3) Hud.Toast("Hit the snowball back at him with J!", Hud.Gold);
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Icicles()
        {
            yield return MoveTo(new Vector3(AwaySide * (wallLimit - 0.5f), 0f, 0f), 1.4f);
            FacePlayer();
            yield return WindUp(0.6f, new Vector2(0.85f, 1.3f));
            Sfx.Play(SfxType.Roar, 0.6f, 1.3f);
            int rounds = Phase3 ? 3 : 2;
            float gap = Mathf.Clamp(-PlayerX * 0.5f + Random.Range(-3f, 3f), -9f, 9f);
            for (int r = 0; r < rounds; r++)
            {
                for (float x = -11f; x <= 11f; x += 2.2f)
                    if (Mathf.Abs(x - gap) > 1.8f) Strike(x, 1.6f, 7f, Phase2 ? 0.9f : 1.1f);
                if (r == 0 && step <= 4) Hud.Toast("Icicles! Stand in the gap!", Hud.Gold);
                yield return new WaitForSeconds(Phase2 ? 1.35f : 1.6f);
                gap = Mathf.Clamp(-gap + Random.Range(-2f, 2f), -9f, 9f);
            }
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator Breath()
        {
            yield return MoveTo(new Vector3(AwaySide * (wallLimit - 0.5f), 0f, 0f), 1.4f);
            FacePlayer();
            bool low = Random.value < 0.5f;
            int count = Phase3 ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                yield return WindUp(0.35f, new Vector2(1.1f, 0.9f));
                Beam(low, Phase2 ? 0.6f : 0.8f);
                if (i == 0 && step <= 4) Hud.Toast(low ? "LOW breath: jump it!" : "HIGH breath: stay on the ice!", Hud.Gold);
                yield return new WaitForSeconds(Phase2 ? 1.0f : 1.25f);
                low = !low;
            }
        }

        private IEnumerator Howl()
        {
            yield return Leap(Mathf.Clamp(-PlayerX * 0.3f, -4f, 4f), 3.5f, 0.6f);
            yield return WindUp(0.6f, new Vector2(0.85f, 1.3f));
            Sfx.Play(SfxType.Roar, 0.7f, 0.9f);
            ArenaCamera.Shake(0.4f, 0.3f);
            SendWave(-1f, 9f);
            SendWave(1f, 9f);
            if (step <= 5) Hud.Toast("Ice waves! FLASH-STEP through them (Shift)!", Hud.Gold);
            yield return new WaitForSeconds(0.9f);
            if (Phase3) { SendWave(-1f, 10f); SendWave(1f, 10f); yield return new WaitForSeconds(0.9f); }
            yield return Daze(dazeTime * 0.6f);
        }
    }
}
