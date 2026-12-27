using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Bosses;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds Chapter 2's four boss arenas (the Verdant Reach). Same layout rules as every arena (ArenaKit):
    /// floor top at y = 0, walls at x = +/-12.5, the camera looking down +Z. Each one wires a VerdantBoss.
    /// </summary>
    internal static class Chapter2Arenas
    {
        public const string Path21 = Root + "/Scenes/Arenas/Arena_2-1_Clawdette.unity";
        public const string Path22 = Root + "/Scenes/Arenas/Arena_2-2_Rimefang.unity";
        public const string Path23 = Root + "/Scenes/Arenas/Arena_2-3_TickTock.unity";
        public const string Path2F = Root + "/Scenes/Arenas/Arena_2F_WiltKing.unity";

        /// <summary>Everything a Verdant boss needs, created the same way for each arena.</summary>
        private static T Wire<T>(ArenaKit.BossBody body, string name, PlayerController2D player, Chapter2Models.BossParts parts,
                                 Projectile shot, Projectile heavy, Shockwave wave, float hoverY, float bodyHeight, float speed) where T : VerdantBoss
        {
            var boss = Add<T>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = name;
                Ref(so, "player", player.transform);
                Prop(so, "hoverY").floatValue = hoverY;
                Prop(so, "bodyHeight").floatValue = bodyHeight;
                Prop(so, "moveSpeed").floatValue = speed;
                Ref(so, "visual", body.Visual);
                Refs(so, "moodRenderers", new List<Object>(parts.Mood));
                Ref(so, "moodCalm", parts.Calm);
                Ref(so, "moodAngry", parts.Angry);
                Ref(so, "dizzyStars", body.Stars);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "bodyHurtbox", body.Hurtbox);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "shotPrefab", shot);
                Ref(so, "heavyPrefab", heavy);
                Ref(so, "wavePrefab", wave);
            });
            ArenaKit.FinishBoss(body.Root);
            return boss;
        }

        private static void Floor(Transform t, Material floor, Material top)
        {
            ArenaKit.FloorAndWalls(t);
            Prim(PrimitiveType.Cube, "Floor", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), floor);
            Prim(PrimitiveType.Cube, "Floor Top", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), top);
        }

        private static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        // =====================================================================
        // 2-1  Coralume: the deck of Clawdette's wrecked flagship, on a glowing lagoon at night
        // =====================================================================

        public static void BuildClawdette()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.04f, 0.1f, 0.2f);
            ArenaKit.Lighting(sky, new Color(0.4f, 0.65f, 0.85f), new Color(0.25f, 0.4f, 0.55f), new Color(0.08f, 0.14f, 0.2f),
                              new Color(0.75f, 0.9f, 1f), 1.0f, new Vector3(40f, -20f, 0f), 30f, 100f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            Material plank = Mat("Reef_DeckPlank", new Color(0.45f, 0.3f, 0.2f), 0.2f);
            Material plankTop = Mat("Reef_DeckTop", new Color(0.62f, 0.45f, 0.3f), 0.3f);
            Material rope = Mat("Reef_Rope", new Color(0.75f, 0.65f, 0.45f), 0.15f);
            Material coral = Mat("Reef_CoralPink", new Color(1f, 0.45f, 0.55f), 0.4f, new Color(0.35f, 0.08f, 0.12f));
            Material coralBlue = Mat("Reef_CoralBlue", new Color(0.3f, 0.75f, 0.95f), 0.4f, new Color(0.05f, 0.25f, 0.4f));
            Material sail = Mat("Reef_Sail", new Color(0.85f, 0.8f, 0.7f), 0.1f);
            Material water = Water("Reef_Lagoon", new Color(0.04f, 0.2f, 0.3f), new Color(0.14f, 0.45f, 0.58f), new Color(0.5f, 1.4f, 1.7f), 0.6f, 2.6f, 0.3f);
            Material jelly = Glow("Reef_Jelly", new Color(1.2f, 0.8f, 2.4f));
            Floor(t, plank, plankTop);
            for (int i = 0; i < 15; i++)   // Plank seams.
                NoShadow(Prim(PrimitiveType.Cube, "Plank Seam", t, new Vector3(-14f + i * 2f, 0.01f, 0.5f), new Vector3(0.05f, 0.02f, 5f), plank));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Crate Ledge Left" : "Crate Ledge Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                Prim(PrimitiveType.Cube, "Rigging Plank", p.transform, new Vector3(0f, -0.15f, 0.2f), new Vector3(3.3f, 0.3f, 2f), plankTop);
                for (int k = -1; k <= 1; k += 2)
                    Prim(PrimitiveType.Cylinder, "Rope", p.transform, new Vector3(k * 1.5f, 2f, 0.2f), new Vector3(0.05f, 2f, 0.05f), rope);
                // Railings and barnacled coral growing over the wreck's edges.
                Prim(PrimitiveType.Cube, "Rail", t, new Vector3(s * 13.2f, 1.2f, 0.5f), new Vector3(0.3f, 2.4f, 5f), plank);
                for (int k = 0; k < 4; k++)
                    Rot(Prim(PrimitiveType.Capsule, "Coral Branch", t, new Vector3(s * (13.6f + k * 0.4f), 0.8f + k * 0.9f, -0.5f + k * 0.8f), new Vector3(0.4f, 1.2f, 0.4f), k % 2 == 0 ? coral : coralBlue), 0f, 0f, s * (15f + k * 10f));
            }
            // ---- Backdrop: mast and sail, the lagoon, glowing jellyfish ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            Prim(PrimitiveType.Cylinder, "Mast", b, new Vector3(-2f, 8f, 5f), new Vector3(0.7f, 9f, 0.7f), plank);
            Rot(Prim(PrimitiveType.Cube, "Torn Sail", b, new Vector3(-0.5f, 11f, 5.3f), new Vector3(6f, 5f, 0.05f), sail), 0f, 0f, -6f);
            Prim(PrimitiveType.Cube, "Lagoon", b, new Vector3(0f, -2.5f, 40f), new Vector3(200f, 0.2f, 80f), water);
            NoShadow(Prim(PrimitiveType.Sphere, "Moon", b, new Vector3(20f, 22f, 90f), Vector3.one * 14f, Glow("Reef_Moon", new Color(1.6f, 1.8f, 2.2f))));
            // Moonbeams slanting down from the upper right onto the lagoon and the wreck's deck.
            Color moonbeam = new Color(0.6f, 0.85f, 1f);
            ArenaKit.LightShaft(b, new Vector3(14f, 14f, 12f), 3.4f, 20f, -24f, moonbeam, 0.12f);
            ArenaKit.LightShaft(b, new Vector3(9f, 14f, 13f), 2.2f, 18f, -22f, moonbeam, 0.09f);
            ArenaKit.LightShaft(b, new Vector3(4f, 14f, 12.5f), 4.2f, 19f, -25f, moonbeam, 0.1f);
            var rng = new System.Random(21);
            for (int i = 0; i < 16; i++)
            {
                var j = Empty("Jellyfish", b, new Vector3(Rnd(rng, -30f, 30f), Rnd(rng, 4f, 16f), Rnd(rng, 8f, 30f)));
                NoShadow(Prim(PrimitiveType.Sphere, "Bell", j.transform, Vector3.zero, new Vector3(1f, 0.6f, 1f) * Rnd(rng, 0.5f, 1.3f), jelly));
                for (int k = 0; k < 3; k++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "Tendril", j.transform, new Vector3((k - 1) * 0.2f, -0.6f, 0f), new Vector3(0.04f, 0.5f, 0.04f), jelly));
            }
            for (int i = 0; i < 10; i++)   // Coral reefs poking out of the lagoon.
            {
                float x = Rnd(rng, -40f, 40f);
                if (Mathf.Abs(x) < 15f) continue;
                Rot(Prim(PrimitiveType.Capsule, "Reef Spire", b, new Vector3(x, 0f, Rnd(rng, 12f, 35f)), new Vector3(1.5f, Rnd(rng, 2f, 5f), 1.5f), i % 2 == 0 ? coral : coralBlue), 0f, 0f, Rnd(rng, -15f, 15f));
            }
            // Dressed by its own chapter 2 kit (EnvironmentDresser.Recipes), not a chapter 1 arena set.
            Particles("Bubbles", b, new Vector3(0f, 3f, 2f), ParticleGlow("FX_ReefBubble", new Color(0.8f, 1.6f, 2.4f)), new Vector3(28f, 6f, 6f), 5f, 4f, 0.08f, 0.2f, true);
            Models.BuildAlien(Models.Species.Frog, b, new Vector3(-12f, 0f, 2.5f), 160f, 0.8f, "Queen Nacre");
            CreateLight("Lagoon Glow L", b, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(0.4f, 0.8f, 1f), 3f, 14f);
            CreateLight("Lagoon Glow R", b, new Vector3(8f, 4f, -3f), LightType.Point, new Color(1f, 0.6f, 0.8f), 2.5f, 14f);

            // ---- Player, boss ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Captain Clawdette", new Vector3(6f, 0f, 0f), 14, 0.15f,
                new Vector2(0f, 1.1f), new Vector2(2.4f, 2.2f), new Vector2(0f, 1f), new Vector2(2.0f, 1.8f), 0f, 2.6f, 180f);
            Chapter2Models.BossParts parts = Chapter2Models.BuildClawdette(body.Visual);
            GameObject pop = ArenaKit.Pop("BubblePop", new Color(0.8f, 1.8f, 2.6f), 16);
            Projectile bubble = ArenaKit.Shot("ClawBubble", 0.45f, 6f, true, Glow("FX_ClawBubble", new Color(0.9f, 1.9f, 2.8f)), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            Shockwave tide = ArenaKit.Wave("TideWave", 1.4f, Glow("FX_TideWave", new Color(0.6f, 1.6f, 2.6f)), Glow("FX_TideWaveRim", new Color(0.3f, 0.8f, 1.4f)));
            var boss = Wire<CaptainClawdette>(body, "Captain Clawdette", player, parts, bubble, null, tide, 0f, 0f, 7f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_2-1", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 12f, Contrast = 8f, PostExposure = 0.25f, Vignette = 0.3f });
            ArenaKit.Manager("2-1", player, boss, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, Path21);
        }

        // =====================================================================
        // 2-2  Frostveil: a frozen lake in a pine forest, under the aurora
        // =====================================================================

        public static void BuildRimefang()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.06f, 0.08f, 0.16f);
            ArenaKit.Lighting(sky, new Color(0.6f, 0.7f, 0.9f), new Color(0.45f, 0.5f, 0.65f), new Color(0.3f, 0.32f, 0.4f),
                              new Color(0.85f, 0.9f, 1f), 1.1f, new Vector3(35f, 25f, 0f), 30f, 100f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            Material ice = Mat("Frost_LakeIce", new Color(0.55f, 0.72f, 0.85f), 0.95f, new Color(0.04f, 0.08f, 0.14f));
            Material iceTop = Mat("Frost_LakeIceTop", new Color(0.75f, 0.88f, 0.96f), 0.95f);
            Material snow = Mat("Frost_Snow", new Color(0.92f, 0.94f, 0.98f), 0.15f);
            Material pine = Mat("Frost_Pine", new Color(0.12f, 0.3f, 0.28f), 0.2f);
            Material bark = Mat("Frost_Bark", new Color(0.3f, 0.22f, 0.18f), 0.15f);
            Material lamp = Glow("Frost_MothLamp", new Color(2.6f, 2.0f, 1.0f));
            Floor(t, ice, iceTop);
            var rng = new System.Random(22);
            for (int i = 0; i < 9; i++)   // Cracks in the ice.
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Ice Crack", t, new Vector3(-12f + i * 3f, 0.01f, Rnd(rng, -1f, 2f)), new Vector3(Rnd(rng, 1f, 2.5f), 0.02f, 0.05f), Glow("Frost_Crack", new Color(0.8f, 1.6f, 2.6f))), 0f, Rnd(rng, -40f, 40f), 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Snow Ledge Left" : "Snow Ledge Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                Prim(PrimitiveType.Cube, "Snow Shelf", p.transform, new Vector3(0f, -0.2f, 0.2f), new Vector3(3.3f, 0.4f, 2.2f), snow);
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Icicle", p.transform, new Vector3(-0.8f, -0.8f, 0.2f), new Vector3(0.25f, 0.9f, 0.25f), iceTop), 0f, 45f, 0f));
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Icicle", p.transform, new Vector3(0.7f, -0.7f, 0.2f), new Vector3(0.2f, 0.7f, 0.2f), iceTop), 0f, 45f, 0f));
                Prim(PrimitiveType.Sphere, "Snowbank", t, new Vector3(s * 14f, 0f, 0.5f), new Vector3(4f, 3f, 6f), snow);
            }
            // ---- Backdrop: pines, snowy hills, the aurora, moth lamps ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            for (int i = 0; i < 22; i++)
            {
                float x = Rnd(rng, -45f, 45f), z = Rnd(rng, 8f, 30f);
                if (Mathf.Abs(x) < 6f && z < 12f) continue;
                float h = Rnd(rng, 4f, 9f);
                // The modeled frosted pine (Kit_Frost Prop, 3 m tall); stacked cubes only if the kit is missing.
                if (EnvironmentDresser.PlaceKitPiece("Frost", "Prop", i, b, new Vector3(x, 0f, z), i * 53f, h / 3f, z < 16f) != null) continue;
                var tree = Empty("Pine", b, new Vector3(x, 0f, z));
                Prim(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.4f, 0.8f, 0.4f), bark);
                for (int k = 0; k < 3; k++)
                {
                    float w = h * (0.55f - k * 0.13f);
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Boughs", tree.transform, new Vector3(0f, 1.5f + k * h * 0.25f, 0f), new Vector3(w, h * 0.3f, w), pine), 0f, 45f + k * 20f, 0f));
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Snowcap", tree.transform, new Vector3(0f, 1.5f + k * h * 0.25f + h * 0.15f, 0f), new Vector3(w * 0.7f, 0.15f, w * 0.7f), snow), 0f, 45f + k * 20f, 0f));
                }
            }
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Sphere, "Snow Hill", b, new Vector3(-50f + i * 25f, -4f, 45f), new Vector3(40f, 14f, 20f), snow);
            // The aurora: soft curtains hanging from just above the view (the camera shows about y -3..12), fading
            // downward, overlapping in green and violet. (They used to be hard glowing cubes at y 20+, off-screen.)
            var arng = new System.Random(2222);
            for (int i = 0; i < 11; i++)
            {
                float x = -30f + i * 6f + Rnd(arng, -1.5f, 1.5f);
                Color c = i % 3 == 2 ? new Color(0.75f, 0.45f, 1f) : new Color(0.35f, 1f, 0.7f);
                ArenaKit.LightShaft(b, new Vector3(x, 14f + Rnd(arng, -0.5f, 1f), 60f), Rnd(arng, 4f, 8f), Rnd(arng, 7f, 11f), Rnd(arng, -8f, 8f), c, Rnd(arng, 0.14f, 0.24f));
            }
            for (int i = 0; i < 6; i++)
            {
                var post = Empty("Moth Lamp", b, new Vector3(-15f + i * 6f, 0f, 6f + (i % 2) * 3f));
                Prim(PrimitiveType.Cylinder, "Post", post.transform, new Vector3(0f, 1f, 0f), new Vector3(0.12f, 1f, 0.12f), bark);
                NoShadow(Prim(PrimitiveType.Sphere, "Lamp", post.transform, new Vector3(0f, 2.2f, 0f), Vector3.one * 0.4f, lamp));
            }
            // Dressed by its own chapter 2 kit (EnvironmentDresser.Recipes), not a chapter 1 arena set.
            Particles("Snowfall", b, new Vector3(0f, 10f, 3f), ParticleGlow("FX_Snowflake", new Color(1.4f, 1.5f, 1.7f)), new Vector3(30f, 2f, 10f), 14f, 6f, 0.08f, 0.16f, false);
            Models.BuildAlien(Models.Species.Moth, b, new Vector3(-12f, 0f, 2f), 160f, 0.8f, "Lumen the Moth");
            // Warm lamp light from the left, cold aurora from the right: Rimefang (pale ice) reads against the dark pines.
            CreateLight("Lamp Glow L", b, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(1f, 0.78f, 0.5f), 3.2f, 16f);
            CreateLight("Aurora Glow R", b, new Vector3(8f, 5f, -3f), LightType.Point, new Color(0.45f, 1f, 0.75f), 3f, 16f);
            CreateLight("Aurora Wash", b, new Vector3(0f, 14f, 20f), LightType.Point, new Color(0.5f, 0.9f, 1f), 2f, 40f);

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Rimefang", new Vector3(6f, 0f, 0f), 14, 0.15f,
                new Vector2(0f, 1.2f), new Vector2(2.2f, 2.4f), new Vector2(0f, 1.1f), new Vector2(1.9f, 2.0f), 0f, 2.8f, 180f);
            Chapter2Models.BossParts parts = Chapter2Models.BuildRimefang(body.Visual);
            GameObject pop = ArenaKit.Pop("SnowPop", new Color(1.6f, 1.8f, 2.4f), 18);
            Projectile snowball = ArenaKit.Shot("Snowball", 0.48f, 9f, true, Mat("FX_Snowball", new Color(0.95f, 0.97f, 1f), 0.3f, new Color(0.3f, 0.35f, 0.45f)), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            Shockwave iceWave = ArenaKit.Wave("IceWave", 3.4f, Glow("FX_IceWave", new Color(1.2f, 2f, 3f)), Glow("FX_IceWaveRim", new Color(0.6f, 1f, 1.6f)));
            var boss = Wire<Rimefang>(body, "Rimefang", player, parts, snowball, null, iceWave, 0f, 0f, 9f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_2-2", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 4f, Contrast = 10f, PostExposure = 0.2f, Vignette = 0.3f });
            ArenaKit.Manager("2-2", player, boss, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, Path22);
        }

        // =====================================================================
        // 2-3  Clockwood: inside the great clock tower, gears turning behind glass
        // =====================================================================

        public static void BuildTickTock()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.16f, 0.1f, 0.06f);
            ArenaKit.Lighting(sky, new Color(0.8f, 0.6f, 0.4f), new Color(0.5f, 0.38f, 0.25f), new Color(0.16f, 0.1f, 0.06f),
                              new Color(1f, 0.85f, 0.6f), 1.15f, new Vector3(40f, -25f, 0f), 30f, 90f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            Material wood = Mat("Clock_Wood", new Color(0.4f, 0.25f, 0.15f), 0.35f);
            Material woodTop = Mat("Clock_WoodTop", new Color(0.55f, 0.36f, 0.22f), 0.45f);
            Material brass = Mat("Mantis_Brass", new Color(0.85f, 0.62f, 0.25f), 0.85f, null, 0.9f);
            Material copper = Mat("Mantis_Copper", new Color(0.62f, 0.32f, 0.2f), 0.75f, null, 0.8f);
            Material face = Mat("Mantis_ClockFace", new Color(0.96f, 0.93f, 0.82f), 0.4f);
            Material leaf = Mat("Clock_Leaf", new Color(0.4f, 0.6f, 0.25f), 0.2f);
            Floor(t, wood, woodTop);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Gear Ledge Left" : "Gear Ledge Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                Rot(Prim(PrimitiveType.Cylinder, "Gear Platform", p.transform, new Vector3(0f, -0.2f, 0.2f), new Vector3(3.4f, 0.2f, 2.2f), brass), 0f, 0f, 0f);
                Prim(PrimitiveType.Cylinder, "Axle", p.transform, new Vector3(0f, -1.6f, 0.2f), new Vector3(0.3f, 1.4f, 0.3f), copper);
                Prim(PrimitiveType.Cube, "Tower Wall", t, new Vector3(s * 14f, 6f, 0.5f), new Vector3(2.5f, 14f, 6f), wood);
            }
            // ---- Backdrop: the giant clock face, turning gears, vines creeping through ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            var clock = Empty("Great Clock", b, new Vector3(0f, 9f, 14f));
            Rot(Prim(PrimitiveType.Cylinder, "Face", clock.transform, Vector3.zero, new Vector3(16f, 0.2f, 16f), face), 90f, 0f, 0f);
            // The rim sits BEHIND the face (it used to share the face's front plane and z-fight it into a flat brass disc).
            Rot(Prim(PrimitiveType.Cylinder, "Rim", clock.transform, new Vector3(0f, 0f, 0.35f), new Vector3(17.4f, 0.3f, 17.4f), brass), 90f, 0f, 0f);
            Material ink = Mat("Mantis_ClockInk", new Color(0.22f, 0.14f, 0.1f), 0.3f);
            Material faceShade = Mat("Mantis_ClockFaceShade", new Color(0.84f, 0.76f, 0.6f), 0.35f);
            // A slightly darker chapter ring (where the marks sit) and an inner sun-burst disc, so the face has depth.
            Rot(Prim(PrimitiveType.Cylinder, "Chapter Ring", clock.transform, new Vector3(0f, 0f, -0.21f), new Vector3(15.2f, 0.01f, 15.2f), faceShade), 90f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Inner Face", clock.transform, new Vector3(0f, 0f, -0.22f), new Vector3(12f, 0.01f, 12f), face), 90f, 0f, 0f);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                NoShadow(Prim(PrimitiveType.Cube, "Sunburst Ray", clock.transform, new Vector3(Mathf.Sin(a) * 3.4f, Mathf.Cos(a) * 3.4f, -0.23f), new Vector3(0.12f, 2.6f, 0.01f), faceShade)).transform.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
            }
            for (int i = 0; i < 60; i++)
            {
                float a = i / 60f * Mathf.PI * 2f;
                bool hour = i % 5 == 0, quarter = i % 15 == 0;
                Vector3 size = quarter ? new Vector3(0.55f, 1.4f, 0.12f) : hour ? new Vector3(0.35f, 1.0f, 0.1f) : new Vector3(0.1f, 0.35f, 0.06f);
                float rr = hour ? 6.7f : 7.15f;
                NoShadow(Prim(PrimitiveType.Cube, hour ? "Hour Mark" : "Minute Tick", clock.transform, new Vector3(Mathf.Sin(a) * rr, Mathf.Cos(a) * rr, -0.27f), size, hour ? copper : ink)).transform.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
                if (quarter)   // a brass stud beside each quarter mark
                    NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Quarter Stud", clock.transform, new Vector3(Mathf.Sin(a) * 5.6f, Mathf.Cos(a) * 5.6f, -0.28f), new Vector3(0.55f, 0.06f, 0.55f), brass), 90f, 0f, 0f));
            }
            // Spade-tipped hands on a brass hub with a glowing tick-gem.
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Hour Hand", clock.transform, new Vector3(1.2f, 1.4f, -0.36f), new Vector3(0.5f, 4f, 0.1f), copper), 0f, 0f, -40f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Hour Hand Tip", clock.transform, new Vector3(2.45f, 2.9f, -0.36f), new Vector3(0.9f, 0.9f, 0.1f), copper), 0f, 0f, 5f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Minute Hand", clock.transform, new Vector3(-1.6f, 2.2f, -0.42f), new Vector3(0.35f, 6f, 0.1f), copper), 0f, 0f, 35f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Minute Hand Tip", clock.transform, new Vector3(-3.3f, 4.6f, -0.42f), new Vector3(0.7f, 0.7f, 0.1f), copper), 0f, 0f, 80f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Hub", clock.transform, new Vector3(0f, 0f, -0.48f), new Vector3(1.3f, 0.1f, 1.3f), brass), 90f, 0f, 0f));
            NoShadow(Prim(PrimitiveType.Sphere, "Tick Gem", clock.transform, new Vector3(0f, 0f, -0.6f), new Vector3(0.55f, 0.55f, 0.3f), Glow("Mantis_TickGem", new Color(3f, 1.8f, 0.5f))));
            var rng = new System.Random(23);
            for (int i = 0; i < 10; i++)
            {
                var cog = Empty("Gear", b, new Vector3(Rnd(rng, -26f, 26f), Rnd(rng, 1f, 18f), Rnd(rng, 16f, 26f)));
                float r = Rnd(rng, 1.5f, 4f);
                Rot(Prim(PrimitiveType.Cylinder, "Wheel", cog.transform, Vector3.zero, new Vector3(r * 2f, 0.25f, r * 2f), i % 2 == 0 ? brass : copper), 90f, 0f, 0f);
                for (int k = 0; k < 10; k++)
                {
                    float a = k / 10f * Mathf.PI * 2f;
                    NoShadow(Prim(PrimitiveType.Cube, "Tooth", cog.transform, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), new Vector3(0.5f, 0.5f, 0.4f), i % 2 == 0 ? brass : copper));
                }
            }
            for (int i = 0; i < 12; i++)
                NoShadow(Rot(Prim(PrimitiveType.Capsule, "Creeping Vine", b, new Vector3(Rnd(rng, -14f, 14f), Rnd(rng, 4f, 16f), 12.5f), new Vector3(0.25f, Rnd(rng, 1.5f, 3f), 0.25f), leaf), 0f, 0f, Rnd(rng, -60f, 60f)));
            // The inside of the clock tower: a curved wall of the Clockwood kit's stone/brick walls behind the clock,
            // pierced by tall glowing windows that throw warm shafts down across the stage.
            var trng = new System.Random(2323);
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 11f);
                Vector3 at = new Vector3(Mathf.Sin(a) * 36f, -1f, 26f + Mathf.Cos(a) * 8f - 8f);
                GameObject kw = EnvironmentDresser.PlaceKitPiece("Clock", "Wall", i, b, at, a * Mathf.Rad2Deg + Rnd(trng, -5f, 5f), 1.8f, false);
                if (kw != null) kw.name = "Tower Wall";
                else Prim(PrimitiveType.Cube, "Tower Wall", b, at + Vector3.up * 15f, new Vector3(7f, 32f, 3f), wood).transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            }
            Material pane = Glow("Clock_WindowGlow", new Color(2.2f, 1.6f, 0.8f));
            Color warm = new Color(1f, 0.8f, 0.5f);
            // In view (the arena camera shows about y -3..12, x -13..13), either side of the clock.
            foreach (Vector2 wp in new[] { new Vector2(-11.5f, 6.5f), new Vector2(-18f, 9f), new Vector2(11.5f, 6.5f), new Vector2(18f, 9f) })
            {
                float wx = wp.x, wy = wp.y;
                NoShadow(Prim(PrimitiveType.Cube, "Tower Window", b, new Vector3(wx, wy, 22.4f), new Vector3(2.2f, 5f, 0.2f), pane));
                NoShadow(Prim(PrimitiveType.Sphere, "Window Arch", b, new Vector3(wx, wy + 2.5f, 22.4f), new Vector3(2.2f, 2.2f, 0.2f), pane));
                Prim(PrimitiveType.Cube, "Window Mullion", b, new Vector3(wx, wy + 0.4f, 22.25f), new Vector3(0.18f, 6f, 0.1f), copper);
                Prim(PrimitiveType.Cube, "Window Transom", b, new Vector3(wx, wy + 0.6f, 22.25f), new Vector3(2.3f, 0.18f, 0.1f), copper);
                float lean = wx < 0 ? 22f : -22f;   // + leans the bottom right: the shafts lean in toward the stage's middle.
                ArenaKit.LightShaft(b, new Vector3(wx, wy + 3.4f, 10f), 2.6f, 16f, lean, warm, 0.13f);
            }
            // Dressed by its own chapter 2 kit (EnvironmentDresser.Recipes), not a chapter 1 arena set.
            Particles("Dust Motes", b, new Vector3(0f, 6f, 2f), ParticleGlow("FX_ClockDust", new Color(2f, 1.6f, 0.8f)), new Vector3(26f, 10f, 6f), 6f, 6f, 0.06f, 0.14f, true);
            Models.BuildAlien(Models.Species.Bird, b, new Vector3(-12f, 0f, 2f), 160f, 0.8f, "Master Cogsworth");
            CreateLight("Brass Glow L", b, new Vector3(-8f, 5f, -3f), LightType.Point, new Color(1f, 0.75f, 0.45f), 2.8f, 14f);
            CreateLight("Brass Glow R", b, new Vector3(8f, 5f, -3f), LightType.Point, new Color(1f, 0.8f, 0.5f), 2.8f, 14f);

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Tick-Tock Mantis", new Vector3(4f, 5.5f, 0f), 14, 0.15f,
                new Vector2(0f, 1.3f), new Vector2(1.8f, 2.6f), new Vector2(0f, 1.3f), new Vector2(1.4f, 2.2f), 0f, 3.0f, 180f);
            Chapter2Models.BossParts parts = Chapter2Models.BuildTickTock(body.Visual);
            GameObject pop = ArenaKit.Pop("GearPop", new Color(2.6f, 2f, 0.7f), 16);
            Projectile gear = ArenaKit.Shot("SpinGear", 0.45f, 7f, true, Mat("FX_SpinGear", new Color(0.9f, 0.7f, 0.3f), 0.8f, new Color(0.5f, 0.35f, 0.05f), 0.9f), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop, 7f, true, PrimitiveType.Cylinder);
            Shockwave wave = ArenaKit.Wave("TickWave", 1.4f, Glow("FX_TickWave", new Color(2.6f, 1.8f, 0.6f)), Glow("FX_TickWaveRim", new Color(1.3f, 0.9f, 0.3f)));
            var boss = Wire<TickTockMantis>(body, "Tick-Tock Mantis", player, parts, gear, null, wave, 5.5f, 0f, 8f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_2-3", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 10f, PostExposure = 0.15f, Vignette = 0.32f });
            ArenaKit.Manager("2-3", player, boss, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, Path23);
        }

        // =====================================================================
        // Finale  The Withered Crown: the hollow heart of the world-tree, around the fading Evergreen Heart
        // =====================================================================

        public static void BuildWiltKing()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.06f, 0.08f, 0.04f);
            ArenaKit.Lighting(sky, new Color(0.5f, 0.6f, 0.4f), new Color(0.3f, 0.35f, 0.22f), new Color(0.1f, 0.08f, 0.05f),
                              new Color(0.9f, 1f, 0.75f), 1.0f, new Vector3(45f, 10f, 0f), 30f, 100f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            Material bark = Mat("Wilt_Bark", new Color(0.35f, 0.26f, 0.2f), 0.2f);
            Material heartwood = Mat("Crown_Heartwood", new Color(0.5f, 0.36f, 0.24f), 0.35f);
            Material thorn = Mat("Wilt_Thorn", new Color(0.2f, 0.16f, 0.12f), 0.3f);
            Material leaf = Mat("Wilt_DeadLeaf", new Color(0.62f, 0.45f, 0.2f), 0.2f);
            Material sap = Glow("Crown_Sap", new Color(1.2f, 2.6f, 0.7f));
            Floor(t, bark, heartwood);
            var rng = new System.Random(24);
            for (int i = 0; i < 10; i++)   // Glowing sap veins in the floor.
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Sap Vein", t, new Vector3(-13f + i * 2.9f, -0.8f, -2.0f), new Vector3(2f, 0.06f, 0.05f), sap), 0f, 0f, Rnd(rng, -30f, 30f)));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Branch Ledge Left" : "Branch Ledge Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                Rot(Prim(PrimitiveType.Capsule, "Branch", p.transform, new Vector3(0f, -0.25f, 0.2f), new Vector3(0.6f, 1.8f, 1.4f), heartwood), 0f, 0f, 90f);
                for (int k = 0; k < 3; k++)
                    Rot(Prim(PrimitiveType.Cube, "Ledge Thorn", p.transform, new Vector3(-1f + k, -0.7f, 0.2f), new Vector3(0.08f, 0.5f, 0.08f), thorn), 0f, 0f, 180f + (k - 1) * 20f);
                for (int k = 0; k < 4; k++)   // Twisted root walls.
                    Rot(Prim(PrimitiveType.Capsule, "Root Wall", t, new Vector3(s * (13.5f + k * 0.5f), 1f + k * 2.2f, 0.5f + k * 0.6f), new Vector3(1.6f, 3f, 1.6f), bark), 0f, 0f, s * (10f + k * 12f));
            }
            // ---- Backdrop: the hollow trunk, the fading Evergreen Heart, the three planted seeds ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            NoShadow(Prim(PrimitiveType.Sphere, "Evergreen Heart (fading)", b, new Vector3(0f, 9f, 60f), Vector3.one * 26f, Glow("Crown_Heart", new Color(0.6f, 1.2f, 0.35f))));
            NoShadow(Prim(PrimitiveType.Sphere, "Evergreen Heart Glow", b, new Vector3(0f, 9f, 59f), Vector3.one * 16f, Glow("Crown_HeartInner", new Color(1.4f, 2.4f, 0.8f))));
            for (int i = 0; i < 18; i++)   // The inside of the trunk: a ring of sculpted bark walls (cubes if the kit is missing).
            {
                float a = Mathf.Lerp(-1.3f, 1.3f, i / 17f);
                Vector3 at = new Vector3(Mathf.Sin(a) * 34f, 0f, 20f + Mathf.Cos(a) * 14f);
                GameObject kw = EnvironmentDresser.PlaceKitPiece("Crown", "Wall", i, b, at + Vector3.down * 1f, a * Mathf.Rad2Deg + Rnd(rng, -6f, 6f), 1.9f, false);
                if (kw != null) { kw.name = "Trunk Wall"; continue; }
                Prim(PrimitiveType.Cube, "Trunk Wall", b, at + Vector3.up * 10f, new Vector3(6f, 30f, 3f), bark).transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            }
            // Pale light pouring down through the hollow trunk's crown, onto the stage.
            Color shaft = new Color(0.75f, 1f, 0.55f);
            ArenaKit.LightShaft(b, new Vector3(-6f, 17f, 6f), 3.2f, 20f, 8f, shaft, 0.16f);
            ArenaKit.LightShaft(b, new Vector3(-2.5f, 17f, 7f), 2.2f, 19f, 6f, shaft, 0.12f);
            ArenaKit.LightShaft(b, new Vector3(3f, 17f, 6.5f), 4f, 21f, 10f, shaft, 0.14f);
            ArenaKit.LightShaft(b, new Vector3(8f, 17f, 8f), 2.6f, 18f, 7f, shaft, 0.1f);
            for (int i = 0; i < 14; i++)
                NoShadow(Rot(Prim(PrimitiveType.Sphere, "Falling Leaf", b, new Vector3(Rnd(rng, -20f, 20f), Rnd(rng, 3f, 16f), Rnd(rng, 6f, 18f)), new Vector3(0.5f, 0.05f, 0.3f), leaf), Rnd(rng, 0f, 90f), Rnd(rng, 0f, 180f), Rnd(rng, 0f, 90f)));
            for (int i = 0; i < 3; i++)
            {
                var bed = Empty("Seed Bed", b, new Vector3(-8f + i * 8f, 0f, 9f));
                Prim(PrimitiveType.Cylinder, "Root Bed", bed.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 0.5f, 1.6f), heartwood);
                Chapter2Models.BuildVerdantSeed(bed.transform, new Vector3(0f, 1.6f, 0f), 1.2f);
            }
            // Dressed by its own chapter 2 kit (EnvironmentDresser.Recipes), not a chapter 1 arena set.
            Particles("Spores", b, new Vector3(0f, 5f, 2f), ParticleGlow("FX_Spore", new Color(1.2f, 2.4f, 0.8f)), new Vector3(28f, 10f, 6f), 6f, 6f, 0.12f, 0.26f, true);
            Chapter2Models.BuildCorvus(b, new Vector3(-12f, 0f, 2f), 160f, 0.9f);
            CreateLight("Sap Glow L", b, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(0.6f, 1f, 0.5f), 3f, 14f);
            CreateLight("Sap Glow R", b, new Vector3(8f, 4f, -3f), LightType.Point, new Color(0.8f, 1f, 0.5f), 3f, 14f);

            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Wilt King", new Vector3(3f, 5.5f, 0f), 18, 0.15f,
                new Vector2(0f, 1.6f), new Vector2(2.0f, 3.0f), new Vector2(0f, 1.5f), new Vector2(1.6f, 2.6f), 0f, 3.6f, 180f);
            Chapter2Models.BossParts parts = Chapter2Models.BuildWiltKing(body.Visual);
            GameObject pop = ArenaKit.Pop("SporePop", new Color(1.2f, 2.6f, 0.8f), 18);
            GameObject thornPop = ArenaKit.Pop("ThornPop", new Color(1.6f, 0.9f, 0.4f), 14);
            Projectile spore = ArenaKit.Shot("SporePod", 0.42f, 4f, true, Glow("FX_SporePod", new Color(1.3f, 2.8f, 0.8f)), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            Projectile thornPod = ArenaKit.Shot("ThornPod", 0.5f, 6f, false, Mat("FX_ThornPod", new Color(0.3f, 0.2f, 0.12f), 0.3f, new Color(0.4f, 0.15f, 0.05f)), null, thornPop, 7f, false, PrimitiveType.Cube);
            Shockwave wave = ArenaKit.Wave("ThornWave", 3.6f, Glow("FX_ThornWave", new Color(1.4f, 2.4f, 0.6f)), Glow("FX_ThornWaveRim", new Color(0.7f, 1.2f, 0.3f)));
            var boss = Wire<WiltKing>(body, "Wilt King", player, parts, spore, thornPod, wave, 5.5f, 0f, 7f);
            CreateLight("Heart-Light", parts.Mood[0].transform, Vector3.back, LightType.Point, new Color(0.6f, 1f, 0.5f), 2.5f, 6f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_2F", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 8f, Contrast = 12f, PostExposure = 0.2f, Vignette = 0.34f });
            ArenaKit.Manager("2F", player, boss, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, Path2F);
        }
    }
}
