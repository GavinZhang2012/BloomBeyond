using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// THE ROYAL COLLECTOR: the Marsh-Toad Bandit from chapter 1, back again, now working for the Wilt King
    /// (he collects the Reach's light as "taxes"). Same warty bandit (the Toad King rig), now with a crown of thorns.
    /// A rematch duel on Frostveil's western floe (60 HP, three phases):
    ///   Bubble Volley   3-5 glowing bubbles: punch them back to stun him (his old weakness).
    ///   Tongue Lash     a long low lash along the floor (red streak first): jump it.
    ///   Tax Sacks       heavy gold sacks lobbed at you: you CAN'T punch these back. Dodge.
    ///   Royal Rush      an armored belly-slide to the far wall (jump it), then he's dazed: the opening.
    ///   Phase 2         he hops and slams: waves both ways. Bigger volleys, three sacks.
    ///   Phase 3 "The King's Due"  a sky-high belly flop where you stand (watch the column), waves, bubble ring.
    /// </summary>
    public class RoyalCollector : VerdantBoss
    {
        protected override int DefaultFightHealth => 60;
        protected override string[] PhaseTitles => new[]
        {
            "PAY UP!", "The Collector hops and slams the floor!",
            "THE KING'S DUE", "Belly flops from the sky! Watch the column!",
        };
        protected override Color Hdr => new Color(2.6f, 1.6f, 0.4f);
        protected override string ArmorHint => "His belly-slide is armored! Jump it, then hit him while he's dazed!";

        private float sac = 1f;
        private int lastAttack = -1;

        protected override void Awake()
        {
            base.Awake();
            var rig = Rigs.ToadBossRig.Build(visual);
            if (rig == null) return;
            rig.Move = () => move;
            rig.Stunned = () => stunned || Health.IsDead;
            rig.Sac = () => sac;
            // His new look: a crown of the Wilt King's thorns over the old bandit hat, and a thorny sash.
            Material thorn = Rigs.RigKit.Lit(new Color(0.22f, 0.16f, 0.1f), 0.05f, 0.3f);
            Transform crown = Rigs.RigKit.Joint("Thorn Crown", rig.transform, new Vector3(0f, 2.28f, -0.05f));
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                Rigs.RigKit.Part("Crown Thorn", crown, PrimitiveType.Capsule, new Vector3(Mathf.Cos(a) * 0.38f, 0.12f, Mathf.Sin(a) * 0.33f),
                                 new Vector3(0.07f, 0.22f, 0.07f), thorn, new Vector3(Mathf.Sin(a) * 25f, 0f, -Mathf.Cos(a) * 25f));
            }
            Rigs.RigKit.Part("Crown Band", crown, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.82f, 0.05f, 0.72f), thorn);
            Rigs.RigKit.GlowPart("Crown Sap Gem", crown, PrimitiveType.Sphere, new Vector3(0f, 0.08f, 0.38f), Vector3.one * 0.14f, new Color(1.2f, 2.6f, 0.6f));
            Rigs.RigKit.Part("Thorn Sash", rig.transform, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.84f), new Vector3(0.16f, 1.3f, 0.06f), thorn, new Vector3(0f, 0f, -35f));
        }

        protected override IEnumerator Brain()
        {
            step++;
            int pick;
            if (Phase3 && step % 3 == 0) pick = 5;
            else if (Phase2 && step % 4 == 1) pick = 4;
            else
            {
                pick = Random.Range(0, 4);
                if (pick == lastAttack) pick = (pick + 1) % 4;
            }
            lastAttack = pick;
            switch (pick)
            {
                case 0: yield return Volley(); break;
                case 1: yield return TongueLash(); break;
                case 2: yield return TaxSacks(); break;
                case 3: yield return RoyalRush(); break;
                case 4: yield return HopSlam(); break;
                default: yield return KingsDue(); break;
            }
        }

        // ---------------- Attacks ----------------

        private IEnumerator Volley()
        {
            move = "Idle";
            yield return MoveTo(new Vector3(Mathf.Clamp(-PlayerX * 0.7f, -8f, 8f), 0f, 0f));
            FacePlayer();
            int count = Phase3 ? 5 : Phase2 ? 4 : 3;
            if (step <= 2) Hud.Toast("Bubbles! Punch them right back at him (J)!", Hud.Gold);
            for (int i = 0; i < count; i++)
            {
                for (float t = 0f; t < 0.4f; t += Time.deltaTime) { sac = Mathf.Lerp(1f, 1.9f, t / 0.4f); yield return null; }
                move = "Spit";
                LobAtPlayer(Phase2 ? 0.8f : 0.95f);
                sac = 1f;
                yield return BossKit.Wait(0.2f);
                move = "Idle";
                yield return BossKit.Wait(Phase2 ? 0.25f : 0.4f);
            }
        }

        private IEnumerator TongueLash()
        {
            FacePlayer();
            move = "TongueWind";
            Mood(true);
            float dir = facing;
            float len = 10f;
            Vector2 c = new Vector2(transform.position.x + dir * (len * 0.5f + 0.8f), 0.6f);
            BossKit.Zone(c, new Vector2(len, 1.0f), Phase2 ? 0.55f : 0.75f, 0.3f, new Color(3f, 0.8f, 1.2f), 1, 9f, null, ZoneLook.Beam);
            yield return BossKit.Wait(Phase2 ? 0.55f : 0.75f);
            move = "Tongue";
            Sfx.Play(SfxType.Swing, 0.6f, 0.6f);
            yield return BossKit.Wait(0.45f);
            move = "Idle";
            if (Phase2)
            {
                // A second lash the other way.
                yield return BossKit.Wait(0.25f);
                facing = -facing;
                move = "TongueWind";
                c = new Vector2(transform.position.x - dir * (len * 0.5f + 0.8f), 0.6f);
                BossKit.Zone(c, new Vector2(len, 1.0f), 0.5f, 0.3f, new Color(3f, 0.8f, 1.2f), 1, 9f, null, ZoneLook.Beam);
                yield return BossKit.Wait(0.5f);
                move = "Tongue";
                yield return BossKit.Wait(0.4f);
                move = "Idle";
            }
        }

        private IEnumerator TaxSacks()
        {
            FacePlayer();
            if (step <= 4) Hud.Toast("Gold sacks! Too heavy to punch back: dodge them!", Hud.Coral);
            int count = Phase2 ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                move = "Throw";
                yield return BossKit.Wait(0.35f);
                float spread = count == 1 ? 0f : (i - 1) * 2.6f;
                Lob(1.0f, new Vector2(Mathf.Clamp(PlayerX + spread, -11f, 11f), 0.4f), heavy: true);
                yield return BossKit.Wait(0.3f);
                move = "Idle";
            }
            yield return BossKit.Wait(0.5f);
        }

        private IEnumerator RoyalRush()
        {
            move = "Crouch";
            yield return Charge(Phase2 ? 17f : 14f, Phase2 ? 0.6f : 0.8f, "The belly-slide is coming! JUMP over it!");
            move = "Idle";
        }

        private IEnumerator HopSlam()
        {
            int hops = Phase3 ? 3 : 2;
            for (int i = 0; i < hops; i++)
            {
                move = "Hop";
                yield return Leap(Mathf.Clamp(PlayerX, -wallLimit, wallLimit), 4.5f, 0.6f);
                move = "Flop";
                SendWave(1f, 8f);
                SendWave(-1f, 8f);
                yield return BossKit.Wait(0.45f);
            }
            move = "Idle";
        }

        private IEnumerator KingsDue()
        {
            Hud.Toast("THE KING'S DUE! Get out from under him!", Hud.Coral);
            float x = Mathf.Clamp(PlayerX, -wallLimit, wallLimit);
            move = "Hop";
            Vector3 from = transform.position, high = new Vector3(x, 9f, 0f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, high, t / 0.5f);
                yield return null;
            }
            Strike(x, 3.2f, 6f, 0.7f, 2, ZoneLook.Column);
            yield return BossKit.Wait(0.7f);
            move = "Flop";
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(high, new Vector3(x, 0f, 0f), t / 0.15f);
                yield return null;
            }
            transform.position = new Vector3(x, 0f, 0f);
            ArenaCamera.Shake(0.6f, 0.45f);
            Sfx.Play(SfxType.Land, 0.8f, 0.6f);
            SendWave(1f, 9f);
            SendWave(-1f, 9f);
            for (int i = 0; i < 4; i++)
                Fire(new Vector2(Mathf.Cos((30f + i * 40f) * Mathf.Deg2Rad), Mathf.Sin((30f + i * 40f) * Mathf.Deg2Rad)) * 7f);
            yield return BossKit.Wait(0.9f);
            move = "Idle";
        }
    }
}
