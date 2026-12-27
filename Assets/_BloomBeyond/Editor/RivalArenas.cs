using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rivals;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// The three RIVAL duel scenes (entered from FightDoors on Cinder-4 and Whisper-Ring, see PlanetExtras):
    ///   Brakka, Forge Knight      - inside the cold Ember Forge.
    ///   Zephyra, Gale Dancer      - on the Sky Festival stage.
    ///   K-7 "Kestrel", scout droid - in the wreck of a sky barge.
    /// Each rival is a RivalBoss (animated FolkRig built at runtime) run by a RivalDuel director (talk, fight, talk, return).
    /// </summary>
    internal static class RivalArenas
    {
        public const string PathBrakka = Root + "/Scenes/Arenas/" + PlanetExtras.BrakkaScene + ".unity";
        public const string PathZephyra = Root + "/Scenes/Arenas/" + PlanetExtras.ZephyraScene + ".unity";
        public const string PathKestrel = Root + "/Scenes/Arenas/" + PlanetExtras.KestrelScene + ".unity";

        private static T Rival<T>(string name, PlayerController2D player, int hp) where T : RivalBoss
        {
            ArenaKit.BossBody body = ArenaKit.Boss(name, new Vector3(6f, 0f, 0f), hp, 0.15f,
                new Vector2(0f, 1.1f), new Vector2(1.1f, 2.0f), new Vector2(0f, 1.0f), new Vector2(0.9f, 1.7f), 0f, 2.6f);
            var rival = Add<T>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = name;
                Ref(so, "player", player.transform);
                Ref(so, "visual", body.Visual);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "bodyHurtbox", body.Hurtbox);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "dizzyStars", body.Stars);
            });
            ArenaKit.FinishBoss(body.Root);
            return rival;
        }

        private static void Director(PlayerController2D player, RivalBoss rival, Color color, string flag, string level, string title, string subtitle,
                                     string[] intro, string[] victory, string returnScene, string returnSpawn, string returnLabel)
        {
            Add<RivalDuel>(new GameObject("Rival Duel"), so =>
            {
                Prop(so, "doneFlag").stringValue = flag;
                Prop(so, "levelId").stringValue = level;
                Prop(so, "title").stringValue = title;
                Prop(so, "subtitle").stringValue = subtitle;
                Strings(so, "introLines", intro);
                Strings(so, "victoryLines", victory);
                Prop(so, "coinReward").intValue = 40;
                Ref(so, "player", player);
                Ref(so, "rival", rival);
                Prop(so, "rivalColor").colorValue = color;
                Prop(so, "returnScene").stringValue = returnScene;
                Prop(so, "returnSpawn").stringValue = returnSpawn;
                Prop(so, "returnLabel").stringValue = returnLabel;
            });
        }

        private static void Strings(UnityEditor.SerializedObject so, string field, string[] values)
        {
            var p = Prop(so, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        // =====================================================================
        // BRAKKA, inside the cold Ember Forge
        // =====================================================================

        public static void BuildBrakka()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.16f, 0.07f, 0.06f);
            ArenaKit.Lighting(sky, new Color(0.7f, 0.42f, 0.36f), new Color(0.4f, 0.22f, 0.18f), new Color(0.12f, 0.06f, 0.05f),
                              new Color(1f, 0.75f, 0.55f), 1.1f, new Vector3(40f, -25f, 0f), 30f, 100f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material slag = Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f);
            Material iron = Mat("Forge_Iron", new Color(0.3f, 0.3f, 0.33f), 0.6f, null, 0.8f);
            Material brick = Mat("Forge_Brick", new Color(0.26f, 0.15f, 0.13f), 0.15f);
            Material ember = Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f));
            Material coal = Glow("Forge_Coal", new Color(0.9f, 0.2f, 0.05f));
            Prim(PrimitiveType.Cube, "Forge Floor", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), slag);
            Prim(PrimitiveType.Cube, "Iron Plates", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), iron);
            for (int i = 0; i < 14; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Plate Seam", t, new Vector3(-13f + i * 2f, 0.01f, -1.95f), new Vector3(0.05f, 0.02f, 0.1f), ember));
            for (int s = -1; s <= 1; s += 2)
            {
                var ledge = ArenaKit.OneWay(t, s < 0 ? "Anvil Ledge Left" : "Anvil Ledge Right", new Vector3(s * 7.5f, 2.8f, 0f), 3f);
                Prim(PrimitiveType.Cube, "Anvil Top", ledge.transform, new Vector3(0f, -0.3f, 0.2f), new Vector3(3.2f, 0.6f, 2f), iron);
                Prim(PrimitiveType.Cube, "Anvil Waist", ledge.transform, new Vector3(0f, -1.5f, 0.6f), new Vector3(1.4f, 1.8f, 1.2f), slag);
                NoShadow(Prim(PrimitiveType.Cube, "Hot Edge", ledge.transform, new Vector3(0f, -0.3f, -0.81f), new Vector3(3f, 0.08f, 0.02f), ember));
                Prim(PrimitiveType.Cube, "Forge Pillar", t, new Vector3(s * 13.6f, 4f, 1f), new Vector3(2f, 8f, 2f), brick);
            }
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 97, new Color(1f, 0.45f, 0.15f), 0f, 6, 0.09f, 9f, true);   // Heat rising off the forge pits.
            Prim(PrimitiveType.Cube, "Forge Back Wall", b, new Vector3(0f, 6f, 9f), new Vector3(40f, 14f, 1f), brick);
            NoShadow(Prim(PrimitiveType.Cylinder, "Great Furnace", b, new Vector3(0f, 4f, 7.5f), new Vector3(8f, 4f, 3f), slag));
            NoShadow(Prim(PrimitiveType.Cube, "Furnace Mouth (cold)", b, new Vector3(0f, 2.6f, 5.95f), new Vector3(3.2f, 1.8f, 0.1f), coal));
            for (int i = 0; i < 6; i++)
                Prim(PrimitiveType.Cube, "Furnace Grill", b, new Vector3(-1.35f + i * 0.54f, 2.6f, 5.85f), new Vector3(0.14f, 1.9f, 0.14f), iron);
            Prim(PrimitiveType.Cube, "Furnace Arch", b, new Vector3(0f, 3.7f, 5.8f), new Vector3(3.8f, 0.5f, 0.4f), iron);
            for (int i = 0; i < 5; i++)
            {
                float x = -12f + i * 6f;
                NoShadow(Prim(PrimitiveType.Cube, "Hanging Chain", b, new Vector3(x, 8f, 5f), new Vector3(0.1f, 4f, 0.1f), iron));
                NoShadow(Prim(PrimitiveType.Cube, "Hanging Hammer", b, new Vector3(x, 5.9f, 5f), new Vector3(1.1f, 0.45f, 0.45f), iron));
                NoShadow(Prim(PrimitiveType.Cube, "Weapon Rack", b, new Vector3(x + 3f, 1.4f, 7.6f), new Vector3(1.8f, 2.8f, 0.3f), slag));
                NoShadow(Prim(PrimitiveType.Cube, "Rack Glow", b, new Vector3(x + 3f, 2.6f, 7.4f), new Vector3(1.4f, 0.05f, 0.05f), ember));
            }
            for (int i = 0; i < 8; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Shield Mark", b, new Vector3(-16f + i * 0.4f, 9f + (i % 2) * 0.3f, 8.45f), new Vector3(0.06f, 1f, 0.02f), ember));
            Particles("Forge Embers", b, new Vector3(0f, 1f, 1f), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(28f, 1f, 6f), 10f, 5f, 0.12f, 1.4f, true);
            CreateLight("Furnace Glow", b, new Vector3(0f, 3f, 3f), LightType.Point, new Color(1f, 0.45f, 0.2f), 3f, 18f);
            Models.BuildAlien(Models.Species.Nomad, b, new Vector3(-11.4f, 0f, 1.8f), 160f, 0.8f, "Smith Cobble");
            Models.BuildAlien(Models.Species.Nomad, b, new Vector3(11.6f, 0f, 1.8f), 200f, 0.75f, "Rock Nomad");

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            var rival = Rival<BrakkaForgeKnight>("Brakka, Forge Knight", player, 30);
            Director(player, rival, new Color(1f, 0.6f, 0.3f), PlanetExtras.BrakkaFlag, "1-2", "BRAKKA, LAST KNIGHT OF THE EMBER FORGE", "Watch the hammer glow  ·  L breaks her Molten Guard",
                new[]
                {
                    "Brakka|So. The little star-sprout with the Power Cores.",
                    "Brakka|For three thousand days I've guarded a cold forge. Corvus says that if I bring him your Cores, he'll light it again.",
                    "You|The Cores aren't his! They make the worlds bloom. Without them Cinder-4 will crumble, forge and all!",
                    "Brakka|Words. A knight answers with the hammer. Show me your strength, and maybe I'll listen.",
                },
                new[]
                {
                    "Brakka|...Ha. HA! I haven't been knocked down since the forge was warm.",
                    "Brakka|You fight like the old smiths hammered: fast, honest, never giving up.",
                    "Brakka|Corvus wanted me to steal fire. You'd rather bring it back to everyone. I choose your way.",
                    "Brakka|Go. If you see that crow, tell him the Ember Forge stands with the sprout.",
                }, "Planet_1-2_Cinder4", PlanetExtras.BrakkaSpawn, "Cinder-4");
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Duel_Brakka", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 8f, Contrast = 12f, PostExposure = 0.05f, Vignette = 0.32f });
            ArenaKit.Save(scene, PathBrakka);
        }

        // =====================================================================
        // ZEPHYRA, on the Sky Festival stage
        // =====================================================================

        public static void BuildZephyra()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.45f, 0.55f, 0.85f);
            ArenaKit.Lighting(sky, new Color(0.85f, 0.85f, 1f), new Color(0.6f, 0.6f, 0.75f), new Color(0.35f, 0.35f, 0.45f),
                              new Color(1f, 0.92f, 0.85f), 1.3f, new Vector3(35f, -30f, 0f), 30f, 120f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material wood = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            Material cloud = Mat("Cloud_White", new Color(0.97f, 0.97f, 1f), 0.1f);
            Material gold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            Material wind = Glow("Festival_Wind", new Color(1.4f, 2.8f, 2.6f));
            Material pink = Glow("Festival_Pink", new Color(2.8f, 1.2f, 2.2f));
            Prim(PrimitiveType.Cube, "Stage Planks", t, new Vector3(0f, -0.5f, 0.5f), new Vector3(30f, 1f, 5f), wood);
            for (int i = 0; i < 10; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Cloud Skirt", t, new Vector3(-14f + i * 3.1f, -1.6f, 0.5f), new Vector3(4f, 2f, 5f), cloud));
            for (int s = -1; s <= 1; s += 2)
            {
                var ledge = ArenaKit.OneWay(t, s < 0 ? "Cloud Ledge Left" : "Cloud Ledge Right", new Vector3(s * 7.5f, 2.8f, 0f), 3f);
                Prim(PrimitiveType.Cube, "Cloud Deck", ledge.transform, new Vector3(0f, -0.15f, 0.3f), new Vector3(3.1f, 0.3f, 1.4f), wood);
                NoShadow(Prim(PrimitiveType.Sphere, "Cloud", ledge.transform, new Vector3(0f, -0.45f, 1.1f), new Vector3(3.8f, 0.9f, 1.6f), cloud));
                Prim(PrimitiveType.Cylinder, "Stage Pole", t, new Vector3(s * 12.5f, 4f, 1.5f), new Vector3(0.3f, 4f, 0.3f), gold);
                NoShadow(Prim(PrimitiveType.Sphere, "Stage Lamp", t, new Vector3(s * 12.5f, 8.2f, 1.5f), Vector3.one * 0.7f, wind));
            }
            for (int i = 0; i < 16; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Ribbon", t, new Vector3(-12f + i * 1.6f, 8f - Mathf.Sin(i / 15f * Mathf.PI) * 1.4f, 1.5f), new Vector3(1f, 0.1f, 0.05f), i % 2 == 0 ? wind : pink));
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 171, new Color(1f, 0.97f, 0.88f), 18f, 6, 0.15f, 12f);   // Sunbeams through the high clouds.
            var rng = new System.Random(33);
            for (int i = 0; i < 18; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Far Cloud", b, new Vector3(-50f + i * 6f, -2f + (float)rng.NextDouble() * 6f, 20f + (float)rng.NextDouble() * 20f), new Vector3(9f, 4f, 6f), cloud));
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI;
                NoShadow(Prim(PrimitiveType.Sphere, "Ring Bead", b, new Vector3(Mathf.Cos(a) * 30f, Mathf.Sin(a) * 18f - 2f, 60f), Vector3.one * 1.4f, i % 3 == 0 ? pink : wind));
            }
            // The audience: bird-folk who came hoping the festival would start.
            for (int i = 0; i < 4; i++)
                Models.BuildAlien(Models.Species.Bird, b, new Vector3(-13f + (i % 2) * 1.6f + (i / 2) * 24.4f, 0f, 2f), 180f, 0.7f, "Festival Fan");
            Particles("Petals", b, new Vector3(0f, 6f, 1f), ParticleGlow("FX_Petal", new Color(2.6f, 1.4f, 2f)), new Vector3(28f, 2f, 6f), 8f, 4f, 0.1f, 0.6f, true);

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            var rival = Rival<ZephyraGaleDancer>("Zephyra, Gale Dancer", player, 28);
            Director(player, rival, new Color(0.6f, 1f, 0.95f), PlanetExtras.ZephyraFlag, "1-3", "ZEPHYRA, THE GALE DANCER", "J hits her wind blades back  ·  jump the cyclone",
                new[]
                {
                    "Zephyra|Nobody climbs onto my stage without dancing. Those are the rules of the festival.",
                    "Zephyra|You're going to the Storm-Crow, aren't you? Volt. He was my partner, the best dancer in the sky...",
                    "Zephyra|...until Corvus gave him that Core. Now his song only makes storms.",
                    "You|Then let me help him! Taking the Core back is the only way to break the storm.",
                    "Zephyra|If you can't keep up with me, you'll never get near him. Let's see your steps!",
                },
                new[]
                {
                    "Zephyra|Whew! You don't dance pretty... but you never miss a beat.",
                    "Zephyra|Volt's song still has a little of the old melody in it. I can hear it. Free him, please.",
                    "Zephyra|And when you do, come back. The festival will need a guest of honor.",
                }, "Planet_1-3_WhisperRing", PlanetExtras.ZephyraSpawn, "Whisper-Ring");
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Duel_Zephyra", new Look { Bloom = 0.8f, BloomThreshold = 1f, Saturation = 12f, Contrast = 6f, PostExposure = 0.1f, Vignette = 0.22f });
            ArenaKit.Save(scene, PathZephyra);
        }

        // =====================================================================
        // K-7 "KESTREL", in the sky barge wreck
        // =====================================================================

        public static void BuildKestrel()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.55f, 0.36f, 0.45f);
            ArenaKit.Lighting(sky, new Color(0.7f, 0.7f, 0.9f), new Color(0.45f, 0.45f, 0.6f), new Color(0.2f, 0.2f, 0.28f),
                              new Color(1f, 0.85f, 0.75f), 1.15f, new Vector3(30f, -40f, 0f), 30f, 120f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material hull = Mat("Barge_Hull", new Color(0.38f, 0.3f, 0.26f), 0.3f);
            Material metal = Mat("Barge_Metal", new Color(0.4f, 0.42f, 0.48f), 0.6f, null, 0.7f);
            Material wood = Mat("Barge_Deck", new Color(0.3f, 0.22f, 0.17f), 0.3f);
            Material cloud = Mat("Cloud_White", new Color(0.97f, 0.97f, 1f), 0.1f);
            Material red = Glow("Barge_Red", new Color(3f, 0.5f, 0.35f));
            Material cyan = Glow("Barge_Cyan", new Color(0.4f, 2.4f, 3f));
            Prim(PrimitiveType.Cube, "Deck", t, new Vector3(0f, -0.5f, 0.5f), new Vector3(30f, 1f, 5f), wood);
            Rot(Prim(PrimitiveType.Cube, "Hull", t, new Vector3(0f, -2.2f, 0.5f), new Vector3(28f, 2.6f, 5.5f), hull), 0f, 0f, 2f);
            for (int i = 0; i < 15; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Deck Rivets", t, new Vector3(-14f + i * 2f, 0.01f, -1.95f), new Vector3(0.1f, 0.02f, 0.1f), metal));
            for (int s = -1; s <= 1; s += 2)
            {
                var ledge = ArenaKit.OneWay(t, s < 0 ? "Crate Ledge Left" : "Crate Ledge Right", new Vector3(s * 7.5f, 2.8f, 0f), 3f);
                Prim(PrimitiveType.Cube, "Crate Lid", ledge.transform, new Vector3(0f, -0.2f, 0.4f), new Vector3(3.1f, 0.4f, 1.6f), metal);
                Prim(PrimitiveType.Cube, "Cargo Crate", ledge.transform, new Vector3(0f, -1.6f, 1.6f), new Vector3(2.6f, 2.4f, 1.2f), wood);
                Prim(PrimitiveType.Cube, "Crate Strut", ledge.transform, new Vector3(-1.2f, -1.4f, 0.6f), new Vector3(0.2f, 2.8f, 0.2f), metal);
                Prim(PrimitiveType.Cube, "Crate Strut", ledge.transform, new Vector3(1.2f, -1.4f, 0.6f), new Vector3(0.2f, 2.8f, 0.2f), metal);
                NoShadow(Prim(PrimitiveType.Cube, "Crate Light", ledge.transform, new Vector3(0f, -0.2f, -0.41f), new Vector3(2.8f, 0.06f, 0.02f), cyan));
            }
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 238, new Color(1f, 0.75f, 0.55f), 25f, 6, 0.15f, 12f);   // Low sunset rays.
            Rot(Prim(PrimitiveType.Cylinder, "Broken Mast", b, new Vector3(-7f, 5f, 9f), new Vector3(0.5f, 6f, 0.5f), wood), 0f, 0f, 16f);
            Rot(Prim(PrimitiveType.Cylinder, "Yard Arm", b, new Vector3(-6.2f, 8.2f, 8.9f), new Vector3(0.25f, 2.6f, 0.25f), wood), 0f, 0f, 100f);
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Torn Sail", b, new Vector3(-6.3f, 6.6f, 8.7f), new Vector3(3.6f, 2.8f, 0.05f), Mat("Barge_Sail", new Color(0.82f, 0.78f, 0.7f), 0.1f)), 0f, 0f, 10f));
            Prim(PrimitiveType.Cube, "Wheelhouse", b, new Vector3(8f, 2f, 9f), new Vector3(4.5f, 4f, 3f), hull);
            Prim(PrimitiveType.Cube, "Wheelhouse Roof", b, new Vector3(8f, 4.15f, 9f), new Vector3(5f, 0.3f, 3.4f), metal);
            for (int i = 0; i < 3; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Wheelhouse Window", b, new Vector3(6.6f + i * 1.4f, 2.6f, 7.48f), new Vector3(1f, 0.8f, 0.02f), cyan));
            NoShadow(Prim(PrimitiveType.Sphere, "Scanner Eye", b, new Vector3(8f, 4.7f, 9f), Vector3.one * 0.6f, red));
            for (int i = 0; i < 14; i++)
                Prim(PrimitiveType.Cube, "Railing Post", b, new Vector3(-13f + i * 2f, 0.6f, 3.2f), new Vector3(0.12f, 1.2f, 0.12f), metal);
            Prim(PrimitiveType.Cube, "Railing", b, new Vector3(0f, 1.2f, 3.2f), new Vector3(28f, 0.1f, 0.1f), metal);
            var rng = new System.Random(77);
            for (int i = 0; i < 16; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Cloud Sea", b, new Vector3(-48f + i * 6.5f, -5f + (float)rng.NextDouble() * 2f, 12f + (float)rng.NextDouble() * 30f), new Vector3(10f, 4f, 8f), cloud));
            for (int i = 0; i < 6; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Floating Debris", b, new Vector3(-20f + i * 8f, 5f + (float)rng.NextDouble() * 6f, 20f), new Vector3(1.5f, 0.4f, 1f), metal), 0f, 0f, (float)rng.NextDouble() * 60f));
            Particles("Sparks", b, new Vector3(9f, 6f, 4f), ParticleGlow("FX_Spark", new Color(3f, 1.2f, 0.6f)), new Vector3(2f, 1f, 1f), 6f, 3f, 0.08f, 1.2f, true);
            CreateLight("Scanner Glow", b, new Vector3(9f, 6f, 2f), LightType.Point, new Color(1f, 0.3f, 0.25f), 2f, 12f);
            Models.BuildAlien(Models.Species.Bird, b, new Vector3(-12f, 0f, 2f), 160f, 0.7f, "Salvager Rivet");

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            var rival = Rival<KestrelK7>("K-7 \"Kestrel\"", player, 28);
            Director(player, rival, new Color(1f, 0.45f, 0.4f), PlanetExtras.KestrelFlag, "1-3", "K-7 \"KESTREL\", HOLLOW SCOUT", "J reflects its missiles  ·  stand in the laser gaps",
                new[]
                {
                    "K-7|TARGET ACQUIRED. Power Core energy signature: confirmed.",
                    "K-7|I am K-7, scout unit of the Hollow. Directive: recover all Core energy and return it to the Hollow Core.",
                    "K-7|I have tracked your vessel since Glimmermarsh. 412 days. You are very hard to catch.",
                    "You|The Hollow is broken! The Warden locked the Star-Heart away. The Cores belong out here, with the worlds!",
                    "K-7|...Query not understood. Directive overrides. Engaging.",
                },
                new[]
                {
                    "K-7|Systems... critical. Directive... cannot be completed.",
                    "K-7|Re-scanning. Your Cores... the worlds near them are growing. The Hollow's data did not predict this.",
                    "K-7|New directive under consideration: observe. Learn. ...Thank you, small gardener.",
                    "K-7|Warning: the Warden waits in the Hollow Core. It does not consider new data. Be careful.",
                }, "Planet_1-3_WhisperRing", PlanetExtras.KestrelSpawn, "Whisper-Ring");
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Duel_Kestrel", new Look { Bloom = 0.85f, BloomThreshold = 0.95f, Saturation = 4f, Contrast = 12f, PostExposure = 0.05f, Vignette = 0.3f });
            ArenaKit.Save(scene, PathKestrel);
        }
    }
}
