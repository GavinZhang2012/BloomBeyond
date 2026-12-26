using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// CHAPTER 2 FINALE BOSS: the Wilt King, the self-crowned "gardener" draining the Evergreen Heart.
    /// He floats on a throne of thorns and tests everything the Reach taught you:
    ///   SPORE PODS    (Coralume)   lobs glowing spore pods. Hit one back (J): he crashes down, STUNNED.
    ///   THORN SLAM    (Frostveil)  rises and slams: thorn waves roll both ways. Flash-step through.
    ///   ROOT ERUPTION (Clockwood)  roots burst up in a marching line from him toward you, tick by tick.
    ///   BRAMBLE RUSH               drops down, ARMORED, and rushes across. Jump over! Dazed at the wall.
    ///   VINE CAGE (50%+)           vines slam down everywhere except one gap. Get in the gap; then it moves.
    /// Below a third THE HEART FIGHTS BACK: he chains attacks with no rest, and his roots come twice.
    /// </summary>
    public class WiltKing : VerdantBoss
    {
        protected override int DefaultFightHealth => 96;
        protected override Color Hdr => new Color(1.6f, 2.8f, 0.7f);
        protected override string ArmorHint => "His bramble armor blocks hits while he rushes! Jump over, then strike!";
        protected override string[] PhaseTitles => new[]
        {
            "THE THORNS AWAKEN!", "The Wilt King's vines start to cage the arena",
            "THE HEART FIGHTS BACK!", "He chains every attack now. Hold on!",
        };

        protected override IEnumerator Brain()
        {
            int attack = Phase2 ? Random.Range(0, 5) : step % 4;
            step++;
            switch (attack)
            {
                case 0:
                    move = "Spores"; yield return Spores();
                    if (Phase3) { move = "Slam"; yield return Slam(); }
                    break;
                case 1: move = "Slam"; yield return Slam(); break;
                case 2:
                    move = "Roots"; yield return Roots();
                    if (Phase3) { yield return Roots(); }
                    break;
                case 3:
                    move = "Rush"; yield return Charge(Phase2 ? 16.5f : 14f, Phase2 ? 0.5f : 0.75f, "Bramble rush! JUMP over him!");
                    if (Phase3) { move = "Slam"; yield return Slam(); }
                    break;
                default: move = "Cage"; yield return Cage(); break;
            }
        }

        private IEnumerator Spores()
        {
            yield return MoveTo(new Vector3(Mathf.Clamp(-PlayerX * 0.5f, -6f, 6f), hoverY, 0f));
            int count = Phase3 ? 5 : Phase2 ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                yield return WindUp(Phase2 ? 0.4f : 0.6f, new Vector2(1.2f, 1.2f), false);
                // Every third pod is a heavy thorn pod (can't be hit back): dodge that one.
                bool heavy = i % 3 == 2;
                LobAtPlayer(1.4f - i * 0.1f, heavy);
                yield return new WaitForSeconds(0.4f);
            }
            if (step <= 2) Hud.Toast("Hit the glowing spore pods back with J! (Dodge the thorny ones.)", Hud.Gold);
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Slam()
        {
            float x = Mathf.Clamp(PlayerX * 0.3f, -3f, 3f);
            yield return MoveTo(new Vector3(x, hoverY + 1.5f, 0f), 1.3f);
            yield return WindUp(Phase2 ? 0.45f : 0.65f, new Vector2(0.85f, 1.2f));
            Vector3 from = transform.position, to = new Vector3(x, 0f, 0f);
            for (float t = 0f; t < 0.28f; t += Time.deltaTime)
            {
                float k = t / 0.28f;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            transform.position = to;
            squash = new Vector2(1.4f, 0.65f);
            ArenaCamera.Shake(0.5f, 0.4f);
            Sfx.Play(SfxType.Break, 0.8f);
            SendWave(-1f, Phase2 ? 9.5f : 8f);
            SendWave(1f, Phase2 ? 9.5f : 8f);
            if (Phase2)
            {
                yield return new WaitForSeconds(0.7f);
                SendWave(-1f, 9.5f);
                SendWave(1f, 9.5f);
            }
            Mood(false);
            yield return new WaitForSeconds(0.9f);
            yield return MoveTo(new Vector3(x, hoverY, 0f), 0.8f);
        }

        private IEnumerator Roots()
        {
            yield return MoveTo(new Vector3(AwaySide * (wallLimit - 1f), hoverY, 0f), 1.4f);
            FacePlayer();
            yield return WindUp(0.5f, new Vector2(1.1f, 0.9f));
            if (step <= 4) Hud.Toast("Roots burst toward you! Keep moving, or jump past them!", Hud.Gold);
            float dir = -Mathf.Sign(transform.position.x);
            for (int i = 0; i < 10; i++)
            {
                float x = transform.position.x + dir * (1.8f + i * 2.2f);
                if (Mathf.Abs(x) > 12f) break;
                Strike(x, 1.8f, 2.6f, Phase2 ? 0.5f : 0.65f);
                yield return new WaitForSeconds(Phase3 ? 0.16f : 0.22f);
            }
            Mood(false);
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Cage()
        {
            yield return MoveTo(new Vector3(0f, hoverY + 1f, 0f), 1.2f);
            if (step <= 6) Hud.Toast("Vine cage! Find the gap and get in it!", Hud.Gold);
            int rounds = Phase3 ? 3 : 2;
            float gap = Mathf.Clamp(-PlayerX * 0.6f, -8f, 8f);
            Mood(true);
            for (int r = 0; r < rounds; r++)
            {
                const float half = 12.5f, gapW = 3.2f;
                float leftW = gap - gapW * 0.5f + half, rightW = half - (gap + gapW * 0.5f);
                if (leftW > 0.2f) BossKit.Zone(new Vector2(-half + leftW * 0.5f, 2.2f), new Vector2(leftW, 4.4f), 1.15f, 0.4f, Hdr, Phase3 ? 2 : 1, 9f);
                if (rightW > 0.2f) BossKit.Zone(new Vector2(half - rightW * 0.5f, 2.2f), new Vector2(rightW, 4.4f), 1.15f, 0.4f, Hdr, Phase3 ? 2 : 1, 9f);
                yield return new WaitForSeconds(1.6f);
                gap = Mathf.Clamp(-gap + Random.Range(-2f, 2f), -8f, 8f);
            }
            Mood(false);
            yield return MoveTo(new Vector3(0f, hoverY, 0f));
        }
    }
}
