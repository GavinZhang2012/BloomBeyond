using System.Collections;
using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// WORLD 2-1 BOSS: Captain Clawdette, the hermit-crab pirate of Coralume (on her wrecked flagship's deck).
    ///   BUBBLE VOLLEY  lobs glowing bubbles. Punch one back (J): she's STUNNED.
    ///   CLAW SNAP      her big claw snaps down where you stand (a pulsing column first). Two or three in a row.
    ///   SHELL SPIN     tucks into her shell and spins across the deck, ARMORED. Jump over! Dazed at the wall.
    ///   RIPTIDE (50%+) leaps to the middle and slams: tide waves roll both ways, then a low wave sweeps the deck.
    /// Below a third she chains: bubbles, then a snap; spin, then the riptide.
    /// </summary>
    public class CaptainClawdette : VerdantBoss
    {
        protected override int DefaultFightHealth => 44;
        protected override Color Hdr => new Color(0.6f, 2.0f, 2.8f);
        protected override string ArmorHint => "Her shell is armored while she spins! Jump over, then hit her while she's dizzy!";
        protected override string[] PhaseTitles => new[]
        {
            "ALL HANDS ON DECK!", "Clawdette calls the tide: watch for waves",
            "THE CAPTAIN'S FURY!", "She chains her attacks now!",
        };

        protected override IEnumerator Brain()
        {
            int attack = Phase2 ? Random.Range(0, 4) : step % 3;
            step++;
            switch (attack)
            {
                case 0:
                    move = "Bubbles"; yield return Bubbles();
                    if (Phase3) { move = "Snap"; yield return Snaps(); }
                    break;
                case 1: move = "Snap"; yield return Snaps(); break;
                case 2:
                    move = "Spin"; yield return Charge(Phase2 ? 15f : 12.5f, Phase2 ? 0.5f : 0.8f, "Shell spin! JUMP over her!");
                    if (Phase3) { move = "Riptide"; yield return Riptide(); }
                    break;
                default: move = "Riptide"; yield return Riptide(); break;
            }
        }

        private IEnumerator Bubbles()
        {
            yield return MoveTo(new Vector3(Mathf.Clamp(-PlayerX * 0.6f, -7f, 7f), 0f, 0f));
            int count = Phase3 ? 4 : Phase2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                FacePlayer();
                yield return WindUp(Phase2 ? 0.4f : 0.6f, new Vector2(1.15f, 1.15f), false);
                LobAtPlayer(1.3f - i * 0.1f);
                squash = new Vector2(0.85f, 1.1f);
                yield return new WaitForSeconds(0.45f);
            }
            if (step <= 2) Hud.Toast("Punch her bubbles back with J!", Hud.Gold);
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Snaps()
        {
            int count = Phase3 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float x = PlayerX;
                yield return MoveTo(new Vector3(Mathf.Clamp(x - Mathf.Sign(x - transform.position.x) * 2.4f, -wallLimit, wallLimit), 0f, 0f), 1.6f);
                FacePlayer();
                Mood(true);
                Strike(x, 2.2f, 3.4f, Phase2 ? 0.55f : 0.75f);
                yield return WindUp(Phase2 ? 0.55f : 0.75f, new Vector2(0.9f, 1.25f));
                squash = new Vector2(1.3f, 0.75f);
                Mood(false);
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator Riptide()
        {
            yield return Leap(0f, 5f, 0.8f);
            SendWave(-1f, Phase3 ? 9.5f : 8f);
            SendWave(1f, Phase3 ? 9.5f : 8f);
            if (step <= 4) Hud.Toast("Tide waves! Jump or flash-step through!", Hud.Gold);
            yield return new WaitForSeconds(1.0f);
            Beam(true, 0.8f);
            yield return new WaitForSeconds(1.2f);
        }
    }
}
