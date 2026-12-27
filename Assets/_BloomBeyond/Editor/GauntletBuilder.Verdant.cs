using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Chapter 2's tougher story-fight foes (the Verdant Reach). Used through the same Foe/Kind data as the others:
    ///   Bomber   a thrower whose shots are HEAVY: they can't be punched back. Dodge.          (SpitFrog brain)
    ///   Mender   a healer: hangs back and heals the others. Hit it mid-spell to stop it.       (Mender)
    ///   Burster  a spore bomb: runs at you, swells, bursts. Pop it from range or get clear.    (Burster)
    ///   Knight   full plate: J and K clank off ALL the time until an L breaks the armor.       (Duelist + heavyArmor)
    ///   Lancer   a long reach and a fast lunge: keep your distance, then punish the recovery.  (Duelist, tuned)
    /// </summary>
    internal static partial class GauntletBuilder
    {
        private static SpitFrog MakeBomber(Vector3 pos, int hp, string name, Theme th)
        {
            Folk look = name.StartsWith("Echo") ? Folk.Echo : th.People;
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, hp, new Vector2(0f, 0.85f), new Vector2(0.9f, 1.7f), false);
            Transform person = Person(body.Visual, look, th, 1.0f);
            Material dark = Mat(th.Prefix + "_BombDark", new Color(0.12f, 0.1f, 0.1f), 0.4f);
            Prim(PrimitiveType.Cube, "Bomb Satchel", person, new Vector3(0f, 0.85f, -0.38f), new Vector3(0.6f, 0.55f, 0.3f), dark);
            NoShadow(Prim(PrimitiveType.Sphere, "Lit Fuse", person, new Vector3(0.32f, 1.25f, 0.25f), Vector3.one * 0.18f, Glow("FX_BombFuse", new Color(3f, 1.2f, 0.3f))));
            var mouth = Empty("Mouth", body.Root.transform, new Vector3(0f, 1.3f, 0f));
            GameObject pop = ArenaKit.Pop(th.Prefix + "BombPop", new Color(3f, 1.3f, 0.4f), 16, 5f, 0.3f);
            Projectile bomb = ArenaKit.Shot(th.Prefix + "Bomb", 0.42f, 6f, false, Mat("FX_ThornBomb", new Color(0.2f, 0.16f, 0.12f), 0.4f, new Color(0.6f, 0.2f, 0.05f)),
                                            null, pop, 9f, false, PrimitiveType.Cube);
            var bomber = Add<SpitFrog>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.45f);
                Ref(so, "bubblePrefab", bomb);
                Ref(so, "mouth", mouth.transform);
                Prop(so, "spitInterval").floatValue = 2.3f;
                Prop(so, "spitRange").floatValue = 13f;
            });
            ArenaKit.FinishBoss(body.Root);
            return bomber;
        }

        private static Mender MakeMender(Vector3 pos, int hp, string name, Theme th)
        {
            Folk look = name.StartsWith("Echo") ? Folk.Echo : th.People;
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, hp, new Vector2(0f, 0.85f), new Vector2(0.9f, 1.7f), false);
            Transform person = Person(body.Visual, look, th, 0.95f);
            Material wood = Mat(th.Prefix + "_Staff", new Color(0.4f, 0.28f, 0.18f), 0.3f);
            Material leafy = Glow("FX_MenderLeaf", new Color(0.8f, 2.6f, 0.9f));
            Prim(PrimitiveType.Cylinder, "Staff", person, new Vector3(0.45f, 1.0f, 0.15f), new Vector3(0.08f, 0.9f, 0.08f), wood);
            NoShadow(Prim(PrimitiveType.Sphere, "Staff Bud", person, new Vector3(0.45f, 1.95f, 0.15f), Vector3.one * 0.22f, leafy));
            NoShadow(Prim(PrimitiveType.Sphere, "Healer Hood", person, new Vector3(0f, 1.48f, -0.05f), new Vector3(0.66f, 0.5f, 0.66f), Mat(th.Prefix + "_Hood", new Color(0.35f, 0.6f, 0.35f), 0.2f)));
            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: heal (green)", body.Root.transform, new Vector3(0.45f, 2.1f, 0f), Vector3.one, leafy)).transform;
            var pulse = NoShadow(Prim(PrimitiveType.Cylinder, "Heal Pulse", body.Root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.01f, 1f), Glow("FX_HealPulse", new Color(0.6f, 2.2f, 0.8f)))).transform;
            var mender = Add<Mender>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.45f);
                Ref(so, "tell", tell);
                Ref(so, "pulse", pulse);
                Prop(so, "wakeRange").floatValue = 16f;
            });
            ArenaKit.FinishBoss(body.Root);
            return mender;
        }

        private static Burster MakeBurster(Vector3 pos, int hp, float size, string name, Theme th)
        {
            size = Mathf.Max(0.6f, size);
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, hp, new Vector2(0f, 0.45f) * size, new Vector2(0.9f, 0.9f) * size, false);
            body.Visual.localScale = Vector3.one * size;
            Material bulb = Mat(th.Prefix + "_SporeBulb", Color.Lerp(th.Wall, new Color(0.55f, 0.35f, 0.2f), 0.5f), 0.35f);
            Material leafM = Mat("Burster_Leaf", new Color(0.3f, 0.5f, 0.2f), 0.2f);
            Material spot = Glow("FX_BursterSpot", new Color(2.4f, 2.6f, 0.6f));
            Material eye = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Prim(PrimitiveType.Sphere, "Bulb", body.Visual, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.85f, 0.9f), bulb);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                NoShadow(Prim(PrimitiveType.Sphere, "Glow Spot", body.Visual, new Vector3(Mathf.Cos(a) * 0.4f, 0.55f + (i % 2) * 0.15f, Mathf.Sin(a) * 0.4f), Vector3.one * 0.14f, spot));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Rot(Prim(PrimitiveType.Sphere, "Leaf", body.Visual, new Vector3(0.2f * s, 0.95f, 0f), new Vector3(0.45f, 0.08f, 0.22f), leafM), 0f, 0f, 30f * s);
                Prim(PrimitiveType.Sphere, "Eye", body.Visual, new Vector3(0.15f * s, 0.55f, 0.4f), new Vector3(0.12f, 0.16f, 0.06f), eye);
                Prim(PrimitiveType.Capsule, "Leg", body.Visual, new Vector3(0.22f * s, 0.08f, 0f), new Vector3(0.12f, 0.1f, 0.12f), leafM);
            }
            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: burst (flash)", body.Root.transform, new Vector3(0f, 0.5f * size, -0.3f), Vector3.one * size, Glow("FX_BursterTell", new Color(3f, 2.4f, 0.5f)))).transform;
            var burster = Add<Burster>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.4f * size);
                Ref(so, "tell", tell);
                Prop(so, "wakeRange").floatValue = 15f;
                Prop(so, "blastColor").colorValue = th.Glow;
            });
            ArenaKit.FinishBoss(body.Root);
            return burster;
        }

        private static Duelist MakeKnight(Vector3 pos, Foe f, string name, Theme th)
        {
            var asGuard = new Foe { Kind = Kind.Guard, Dx = f.Dx, Hp = f.Hp, Name = f.Name, Size = Mathf.Max(1.1f, f.Size), Combo = Mathf.Max(2, f.Combo), Dodger = f.Dodger };
            Duelist d = MakeDuelist(pos, asGuard, name, th);
            TestRoomBuilder.Set(d, so =>
            {
                Prop(so, "heavyArmor").boolValue = true;
                Prop(so, "walkSpeed").floatValue = 1.8f;
                Prop(so, "knockbackTaken").floatValue = 0.25f;
            });
            return d;
        }

        private static Duelist MakeLancer(Vector3 pos, Foe f, string name, Theme th)
        {
            var asFighter = new Foe { Kind = Kind.Fighter, Dx = f.Dx, Hp = f.Hp, Name = f.Name, Size = f.Size, Combo = f.Combo, Dodger = f.Dodger };
            Duelist d = MakeDuelist(pos, asFighter, name, th);
            TestRoomBuilder.Set(d, so =>
            {
                Prop(so, "attackRange").floatValue = 3.6f * Mathf.Max(1f, f.Size * 0.9f);
                Prop(so, "lungeSpeed").floatValue = 12f;
                Prop(so, "windupTime").floatValue = 0.38f;
                Prop(so, "recoverTime").floatValue = 0.65f;
                Prop(so, "walkSpeed").floatValue = 3.2f;
            });
            return d;
        }
    }
}
