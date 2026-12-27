using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Bosses;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds the boss arenas for 1-2 (Magma Beetle), 1-3 (Storm-Crow Rival) and the finale
    /// (Hollow Warden). Same layout rules as Arena 1-1 (see ArenaKit): floor top at y = 0,
    /// walls at x = +/-12.5, the camera looking down +Z.
    /// </summary>
    internal static class BossArenas
    {
        public const string Path12 = Root + "/Scenes/Arenas/Arena_1-2_MagmaBeetle.unity";
        public const string Path13 = Root + "/Scenes/Arenas/Arena_1-3_StormCrow.unity";
        public const string PathF = Root + "/Scenes/Arenas/Arena_F_HollowWarden.unity";

        // =====================================================================
        // 1-2  Cinder-4: a volcanic canyon at dusk
        // =====================================================================

        public static void BuildMagmaBeetle()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.22f, 0.09f, 0.12f);
            ArenaKit.Lighting(sky, new Color(0.75f, 0.45f, 0.4f), new Color(0.45f, 0.25f, 0.22f), new Color(0.15f, 0.08f, 0.07f),
                              new Color(1f, 0.78f, 0.6f), 1.2f, new Vector3(35f, -30f, 0f), 30f, 100f);

            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material basalt = Mat("Cinder_Basalt", new Color(0.18f, 0.14f, 0.14f), 0.3f);
            Material ash = Mat("Cinder_Ash", new Color(0.42f, 0.3f, 0.26f), 0.15f);
            Material crack = Glow("Cinder_Crack", new Color(3f, 1f, 0.2f));
            Material rock = Mat("Cinder_Rock", new Color(0.35f, 0.22f, 0.18f), 0.2f);
            Prim(PrimitiveType.Cube, "Basalt", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), basalt);
            Prim(PrimitiveType.Cube, "Ash Top", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), ash);
            var rng = new System.Random(21);
            for (int i = 0; i < 12; i++)
            {
                float x = -14f + i * 2.5f + (float)rng.NextDouble();
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Lava Crack", t, new Vector3(x, -0.6f - (float)rng.NextDouble() * 1.2f, -2.0f),
                    new Vector3(1.2f + (float)rng.NextDouble(), 0.07f, 0.05f), crack), 0f, 0f, (float)rng.NextDouble() * 50f - 25f));
            }

            // Two rock ledges to escape onto (one-way).
            for (int s = -1; s <= 1; s += 2)
            {
                var ledge = ArenaKit.OneWay(t, s < 0 ? "Ledge Left" : "Ledge Right", new Vector3(s * 7.5f, 2.8f, 0f), 3f);
                Prim(PrimitiveType.Cube, "Slab", ledge.transform, new Vector3(0f, -0.25f, 0.2f), new Vector3(3.2f, 0.5f, 2.4f), rock);
                Prim(PrimitiveType.Cylinder, "Column", ledge.transform, new Vector3(0f, -1.6f, 0.9f), new Vector3(0.7f, 1.4f, 0.7f), basalt);
                NoShadow(Prim(PrimitiveType.Cube, "Glow Seam", ledge.transform, new Vector3(0f, -0.25f, -1.01f), new Vector3(2.6f, 0.06f, 0.02f), crack));
                // Basalt columns framing the walls.
                for (int k = 0; k < 3; k++)
                    Prim(PrimitiveType.Cylinder, "Basalt Column", t, new Vector3(s * (13.4f + k * 0.9f), 2f + k, 0.8f + k * 0.5f), new Vector3(1.1f, 4f + k, 1.1f), k % 2 == 0 ? basalt : rock);
            }

            // ---- Backdrop ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 59, new Color(1f, 0.5f, 0.2f), 0f, 6, 0.1f, 9f, true);   // Heat shimmering up off the lava.
            Material lava = Glow("Cinder_Lava", new Color(2.6f, 0.8f, 0.15f));
            NoShadow(Prim(PrimitiveType.Cube, "Lava River", b, new Vector3(0f, -0.5f, 30f), new Vector3(220f, 0.1f, 50f), lava));
            Material[] cliffs = { Mat("Cinder_Cliff1", new Color(0.45f, 0.26f, 0.2f), 0.1f), Mat("Cinder_Cliff2", new Color(0.32f, 0.18f, 0.16f), 0.1f) };
            // The Blender set (canyon, volcano, organ pipes, shrines...) if it has been exported; else simple blocks.
            bool envSet = EnvironmentKit.Place("CinderArena", b);
            if (!envSet)
            {
                for (int i = 0; i < 12; i++)
                {
                    float x = -48f + i * 8.5f + (float)rng.NextDouble() * 3f;
                    float w = 7f + (float)rng.NextDouble() * 4f;
                    float h = 8f + (float)rng.NextDouble() * 10f;
                    float z = 14f + (float)rng.NextDouble() * 14f;
                    // Keep the middle open so the volcano shows (test the wall's inner EDGE, not its center:
                    // a wide wall just off-center used to cover the whole view in a flat dark slab).
                    if (Mathf.Abs(x) - w / 2f < 9f) continue;
                    NoShadow(Prim(PrimitiveType.Cube, "Canyon Wall", b, new Vector3(x, h / 2f - 0.5f, z), new Vector3(w, h, 6f), cliffs[i % 2]));
                    if (i % 3 == 0) NoShadow(Prim(PrimitiveType.Cube, "Lava Fall", b, new Vector3(x + 1f, h / 2f - 0.5f, z - 3.05f), new Vector3(0.6f, h, 0.05f), lava));
                }
                // The volcano: stacked, narrowing cylinders with a glowing crater.
                for (int i = 0; i < 6; i++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "Volcano", b, new Vector3(0f, i * 3f, 70f), new Vector3(36f - i * 5.5f, 1.6f, 20f - i * 3f), cliffs[1]));
                NoShadow(Prim(PrimitiveType.Sphere, "Crater Glow", b, new Vector3(0f, 17f, 70f), new Vector3(6f, 2f, 4f), lava));
            }
            Particles("Volcano Smoke", b, envSet ? new Vector3(2f, 10.5f, 58f) : new Vector3(0f, 19f, 70f), ParticleGlow("FX_Smoke", new Color(0.5f, 0.3f, 0.3f, 0.5f)), new Vector3(4f, 1f, 2f), 4f, 6f, 6f, 2f, true);
            Particles("Embers", b, new Vector3(0f, 1f, 1f), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(28f, 1f, 6f), 10f, 5f, 0.12f, 1.4f, true);

            // Rock nomads watching from a safe distance.
            Models.BuildAlien(Models.Species.Nomad, b, new Vector3(-11.4f, 0f, 1.8f), 160f, 0.8f, "Rock Nomad");
            Models.BuildAlien(Models.Species.Nomad, b, new Vector3(11.6f, 0f, 1.8f), 200f, 0.75f, "Rock Nomad");
            Models.BuildAlien(Models.Species.Nomad, b, new Vector3(14.4f, 5.6f, 1.8f), 200f, 0.7f, "Rock Nomad");
            CreateLight("Lava Glow L", b, new Vector3(-8f, 2f, -3f), LightType.Point, new Color(1f, 0.5f, 0.25f), 3f, 14f);
            CreateLight("Lava Glow R", b, new Vector3(8f, 2f, -3f), LightType.Point, new Color(1f, 0.45f, 0.2f), 3f, 14f);

            // ---- Player, boss ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Magma Beetle", new Vector3(6f, 0f, 0f), 12, 0.15f,
                new Vector2(0f, 0.75f), new Vector2(2.1f, 1.5f), new Vector2(0f, 0.7f), new Vector2(1.9f, 1.3f), 0.75f, 2.0f);
            Material tailDim = Mat("Beetle_TailDim", new Color(0.45f, 0.2f, 0.12f), 0.3f, new Color(0.4f, 0.1f, 0.02f));
            Material tailBright = Glow("Beetle_TailBright", new Color(3.5f, 1.6f, 0.4f));
            Models.BeetleParts parts = Models.BuildMagmaBeetle(body.Visual, tailDim);

            ParticleSystem smoke = Particles("Rev Smoke", body.Root.transform, new Vector3(0f, 0.2f, 0f), ParticleGlow("FX_Dust", new Color(0.6f, 0.5f, 0.45f, 0.6f)),
                new Vector3(1.8f, 0.2f, 1f), 40f, 0.8f, 0.6f, 1.5f, true);
            var smokeMain = smoke.main;
            smokeMain.playOnAwake = false;

            GameObject rockPop = ArenaKit.Pop("RockPop", new Color(2.6f, 1f, 0.3f), 14, 5f, 0.3f);
            Projectile lavaRock = ArenaKit.Shot("LavaRock", 0.45f, 22f, false, Glow("Cinder_LavaRock", new Color(2.2f, 0.7f, 0.15f)), null, rockPop, 7f, false, PrimitiveType.Cube);
            GameObject warning = ArenaKit.Warning("LavaWarning", new Color(2.4f, 0.7f, 0.15f));

            var beetle = Add<MagmaBeetle>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = "Magma Beetle";
                Ref(so, "player", player.transform);
                Ref(so, "visual", body.Visual);
                Ref(so, "shell", parts.Shell);
                Ref(so, "tailGlow", parts.Tail);
                Ref(so, "tailDim", tailDim);
                Ref(so, "tailBright", tailBright);
                Ref(so, "dizzyStars", body.Stars);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "bodyHurtbox", body.Hurtbox);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "rockPrefab", lavaRock);
                Ref(so, "warningPrefab", warning);
                Ref(so, "smoke", smoke);
            });
            ArenaKit.FinishBoss(body.Root);
            CreateLight("Tail Glow", parts.Tail.transform, Vector3.back * 0.4f, LightType.Point, new Color(1f, 0.55f, 0.2f), 1.5f, 4f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_1-2", new Look { Bloom = 0.85f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 10f, PostExposure = 0.1f, Vignette = 0.3f });
            ArenaKit.Manager("1-2", player, beetle, core, new Vector3(0f, 6f, 0f));
            ArenaKit.Save(scene, Path12);
        }

        // =====================================================================
        // 1-3  Whisper-Ring: above the clouds, a giant ring of light in the sky
        // =====================================================================

        public static void BuildStormCrow()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.5f, 0.72f, 0.95f);
            ArenaKit.Lighting(sky, new Color(0.85f, 0.9f, 1f), new Color(0.7f, 0.75f, 0.85f), new Color(0.55f, 0.55f, 0.65f),
                              new Color(1f, 0.96f, 0.88f), 1.3f, new Vector3(45f, 20f, 0f), 35f, 140f);

            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material cloud = Mat("Cloud_White", new Color(0.97f, 0.97f, 1f), 0.1f);
            Material cloudShade = Mat("Cloud_Shade", new Color(0.82f, 0.86f, 0.97f), 0.1f);
            Material stone = Mat("Ring_Stone", new Color(0.78f, 0.76f, 0.85f), 0.3f);
            Material gold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            var rng = new System.Random(31);
            Prim(PrimitiveType.Cube, "Cloud Top", t, new Vector3(0f, -0.12f, 0.5f), new Vector3(30f, 0.24f, 4.4f), cloud);
            for (int i = 0; i < 15; i++)
            {
                float x = -15f + i * 2.15f;
                Prim(PrimitiveType.Sphere, "Cloud Puff", t, new Vector3(x, -0.7f - (float)rng.NextDouble() * 0.3f, -1.2f + (float)rng.NextDouble() * 0.5f),
                     new Vector3(3.2f, 1.8f + (float)rng.NextDouble() * 0.6f, 2.4f), i % 3 == 0 ? cloudShade : cloud);
                Prim(PrimitiveType.Sphere, "Cloud Puff", t, new Vector3(x + 1f, -0.9f, 1.8f), new Vector3(3.6f, 2.2f, 3f), cloudShade);
            }

            // Two floating cloud platforms (one-way).
            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Cloud Left" : "Cloud Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                for (int k = 0; k < 3; k++)
                    Prim(PrimitiveType.Sphere, "Puff", p.transform, new Vector3(-1.1f + k * 1.1f, -0.3f, 0.1f), new Vector3(1.6f, 0.8f, 1.6f), k == 1 ? cloud : cloudShade);
                // A little wind chime hanging below.
                var chime = Empty("Chime", p.transform, new Vector3(s * 0.9f, -0.6f, -0.6f));
                for (int k = 0; k < 3; k++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "Bell", chime.transform, new Vector3(-0.15f + k * 0.15f, -0.3f - k * 0.1f, 0f), new Vector3(0.08f, 0.25f + k * 0.08f, 0.08f), gold));
            }

            // Perches: stone plinths at the edges where the crow lands to sing.
            var perches = new Transform[2];
            for (int s = -1; s <= 1; s += 2)
            {
                var perch = Empty(s < 0 ? "Perch Left" : "Perch Right", t, new Vector3(s * 10.5f, 0f, 0f));
                Prim(PrimitiveType.Cylinder, "Plinth", perch.transform, new Vector3(0f, -0.05f, 0.6f), new Vector3(1.6f, 0.12f, 1.6f), stone);
                Prim(PrimitiveType.Cylinder, "Pillar", t, new Vector3(s * 13.8f, 2.5f, 0.8f), new Vector3(1.2f, 4f, 1.2f), stone);
                Prim(PrimitiveType.Sphere, "Pillar Cap", t, new Vector3(s * 13.8f, 6.6f, 0.8f), new Vector3(1.6f, 0.5f, 1.6f), gold);
                perches[s < 0 ? 0 : 1] = perch.transform;
            }

            // ---- Backdrop ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 189, new Color(1f, 0.95f, 0.8f), 20f, 7, 0.16f, 14f);   // Sunbeams breaking through the clouds.
            Material grass = Mat("Ring_Grass", new Color(0.5f, 0.8f, 0.55f), 0.2f);
            Material leaves = Mat("Ring_Leaves", new Color(0.95f, 0.6f, 0.75f), 0.2f);
            Material trunk = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            bool envSet = EnvironmentKit.Place("SkyArena", b);   // Marble ruins on floating islands, if exported.
            if (!envSet)
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = -40f + i * 13f + (float)rng.NextDouble() * 4f;
                    float y = 2f + (float)rng.NextDouble() * 8f;
                    float z = 30f + (float)rng.NextDouble() * 20f;
                    var isl = Empty("Floating Island", b, new Vector3(x, y, z));
                    float r = 3f + (float)rng.NextDouble() * 3f;
                    NoShadow(Prim(PrimitiveType.Sphere, "Rock", isl.transform, new Vector3(0f, -r * 0.4f, 0f), new Vector3(r * 2f, r * 1.3f, r * 2f), stone));
                    NoShadow(Prim(PrimitiveType.Cylinder, "Grass", isl.transform, Vector3.zero, new Vector3(r * 2f, 0.2f, r * 2f), grass));
                    // A modeled blossom tree on each island (Kit_Sky Prop); the sphere-on-a-stick only as a fallback.
                    if (EnvironmentDresser.PlaceKitPiece("Sky", "Prop", 0, isl.transform, isl.transform.position + new Vector3(0.5f, 0f, 0f), i * 61f, 0.8f, false) == null)
                    {
                        NoShadow(Prim(PrimitiveType.Cylinder, "Trunk", isl.transform, new Vector3(0.5f, 1f, 0f), new Vector3(0.3f, 1f, 0.3f), trunk));
                        NoShadow(Prim(PrimitiveType.Sphere, "Leaves", isl.transform, new Vector3(0.5f, 2.4f, 0f), new Vector3(2.2f, 1.8f, 2.2f), leaves));
                    }
                }
            }
            // The Whisper-Ring itself: a giant ring of glowing beads across the sky.
            Material bead = Glow("Ring_Bead", new Color(2.4f, 2.2f, 2.8f));
            for (int i = 0; i < 64; i++)
            {
                float a = i / 64f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 46f, 10f + Mathf.Sin(a) * 8f, 85f + Mathf.Sin(a) * 30f);
                NoShadow(Prim(PrimitiveType.Sphere, "Ring Bead", b, p, Vector3.one * 0.9f, bead));
            }
            for (int i = 0; i < (envSet ? 0 : 10); i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Far Cloud", b, new Vector3(-50f + i * 11f, -2f + (float)rng.NextDouble() * 3f, 20f + (float)rng.NextDouble() * 20f),
                    new Vector3(14f, 5f, 8f), i % 2 == 0 ? cloud : cloudShade));
            Particles("Sparkles", b, new Vector3(0f, 5f, 2f), ParticleGlow("FX_Sparkle", new Color(1.6f, 1.6f, 2.4f)), new Vector3(28f, 10f, 4f), 5f, 5f, 0.14f, 0.2f, true);

            // Bird artists in the audience.
            Models.BuildAlien(Models.Species.Bird, b, new Vector3(-12f, 0f, 2f), 160f, 0.8f, "Bird Artist");
            Models.BuildAlien(Models.Species.Bird, b, new Vector3(12.2f, 0f, 2f), 200f, 0.8f, "Bird Artist");
            Models.BuildAlien(Models.Species.Bird, b, new Vector3(-13.8f, 6.8f, 0.8f), 170f, 0.7f, "Bird Artist");

            // ---- Player, boss ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Storm-Crow Rival", new Vector3(4f, 7.5f, 0f), 14, 0.15f,
                new Vector2(0f, 1.0f), new Vector2(1.5f, 1.8f), new Vector2(0f, 1.0f), new Vector2(1.2f, 1.5f), 0f, 2.4f);
            Models.CrowParts parts = Models.BuildStormCrow(body.Visual);

            GameObject notePop = ArenaKit.Pop("NotePop", new Color(1.6f, 1f, 2.6f), 14);
            GameObject goldPop = ArenaKit.Pop("GoldNotePop", new Color(2.8f, 2.2f, 0.6f), 18);
            Projectile dark = ArenaKit.Shot("NoteDark", 0.32f, 4f, false, Glow("FX_NoteDark", new Color(1.2f, 0.6f, 2.4f)), null, notePop);
            Projectile goldNote = ArenaKit.Shot("NoteGold", 0.42f, 3f, true, Glow("FX_NoteGold", new Color(3f, 2.3f, 0.6f)), Glow("FX_NoteReflected", new Color(2.6f, 2.8f, 3f)), goldPop);
            Shockwave wave = ArenaKit.Wave("SongWave", 3.6f, Glow("FX_SongWave", new Color(0.6f, 1.6f, 2.8f)), Glow("FX_SongWaveRim", new Color(0.3f, 0.6f, 1.4f)));

            var crow = Add<StormCrow>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = "Storm-Crow Rival";
                Ref(so, "player", player.transform);
                Ref(so, "perchLeft", perches[0]);
                Ref(so, "perchRight", perches[1]);
                Ref(so, "visual", body.Visual);
                Ref(so, "wingLeft", parts.WingLeft);
                Ref(so, "wingRight", parts.WingRight);
                Ref(so, "beak", parts.Beak);
                Ref(so, "dizzyStars", body.Stars);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "darkNotePrefab", dark);
                Ref(so, "goldNotePrefab", goldNote);
                Ref(so, "wavePrefab", wave);
            });
            ArenaKit.FinishBoss(body.Root);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_1-3", new Look { Bloom = 0.7f, BloomThreshold = 1.0f, Saturation = 8f, Contrast = 6f, PostExposure = 0f, Vignette = 0.2f });
            ArenaKit.Manager("1-3", player, crow, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, Path13);
        }

        // =====================================================================
        // Finale  The Hollow Core: a crystal cavern around a dim star-heart
        // =====================================================================

        public static void BuildHollowWarden()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.05f, 0.03f, 0.09f);
            ArenaKit.Lighting(sky, new Color(0.45f, 0.38f, 0.65f), new Color(0.25f, 0.2f, 0.38f), new Color(0.08f, 0.06f, 0.12f),
                              new Color(0.8f, 0.75f, 1f), 1.0f, new Vector3(40f, 15f, 0f), 30f, 110f);

            Transform t = Empty("Stage", null, Vector3.zero).transform;
            ArenaKit.FloorAndWalls(t);
            Material floor = Mat("Hollow_Floor", new Color(0.14f, 0.1f, 0.2f), 0.6f);
            Material top = Mat("Hollow_FloorTop", new Color(0.26f, 0.2f, 0.36f), 0.7f);
            Material vein = Glow("Hollow_Vein", new Color(1.2f, 0.7f, 2.8f));
            Material crystal = Mat("Hollow_Crystal", new Color(0.45f, 0.35f, 0.75f), 0.9f, new Color(0.2f, 0.1f, 0.4f));
            Prim(PrimitiveType.Cube, "Floor", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), floor);
            Prim(PrimitiveType.Cube, "Floor Top", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), top);
            var rng = new System.Random(41);
            for (int i = 0; i < 10; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Vein", t, new Vector3(-13f + i * 2.9f, -0.8f, -2.0f), new Vector3(2f, 0.06f, 0.05f), vein), 0f, 0f, (float)rng.NextDouble() * 60f - 30f));

            for (int s = -1; s <= 1; s += 2)
            {
                var p = ArenaKit.OneWay(t, s < 0 ? "Crystal Ledge Left" : "Crystal Ledge Right", new Vector3(s * 6.5f, 3f, 0f), 3.2f);
                Prim(PrimitiveType.Cube, "Slab", p.transform, new Vector3(0f, -0.2f, 0.2f), new Vector3(3.3f, 0.4f, 2.2f), crystal);
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Hanging Crystal", p.transform, new Vector3(0f, -0.8f, 0.2f), new Vector3(0.6f, 1.2f, 0.6f), crystal), 0f, 45f, 0f));
                for (int k = 0; k < 3; k++)
                    Rot(Prim(PrimitiveType.Cube, "Wall Crystal", t, new Vector3(s * (13.5f + k * 0.7f), 1.5f + k * 2f, 1f + k * 0.6f), new Vector3(1.4f, 4f + k * 1.5f, 1.4f), crystal), 0f, 30f * k, s * 8f);
            }

            // ---- Backdrop ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 302, new Color(0.7f, 0.5f, 1f), -10f, 6, 0.12f);   // Violet light falling into the Warden's chamber.
            NoShadow(Prim(PrimitiveType.Sphere, "Star-Heart (dim)", b, new Vector3(0f, 8f, 70f), Vector3.one * 34f, Glow("Hollow_StarHeart", new Color(0.55f, 0.35f, 0.9f))));
            NoShadow(Prim(PrimitiveType.Sphere, "Star-Heart Glow", b, new Vector3(0f, 8f, 69f), Vector3.one * 22f, Glow("Hollow_StarHeartInner", new Color(1.1f, 0.8f, 1.8f))));
            bool envSet = EnvironmentKit.Place("HollowArena", b);   // Crystal groves, warden pillars, the star ring, if exported.
            if (!envSet)
            {
                for (int i = 0; i < 16; i++)
                {
                    float x = -45f + i * 6f + (float)rng.NextDouble() * 3f;
                    if (Mathf.Abs(x) < 8f) continue;
                    float h = 6f + (float)rng.NextDouble() * 14f;
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Spire", b, new Vector3(x, h / 2f - 1f, 16f + (float)rng.NextDouble() * 20f), new Vector3(2.2f, h, 2.2f), crystal),
                        0f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 16f - 8f));
                }
                for (int i = 0; i < 14; i++)
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Floating Shard", b, new Vector3((float)rng.NextDouble() * 50f - 25f, 6f + (float)rng.NextDouble() * 10f, 10f + (float)rng.NextDouble() * 20f),
                        Vector3.one * (0.4f + (float)rng.NextDouble() * 0.8f), crystal), (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 90f, 0f));
            }
            // The three Power Cores you placed, glowing on pedestals at the back.
            for (int i = 0; i < 3; i++)
            {
                var ped = Empty("Core Pedestal", b, new Vector3(-8f + i * 8f, 0f, 9f));
                Prim(PrimitiveType.Cylinder, "Pedestal", ped.transform, new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 0.8f, 1.2f), crystal);
                Models.BuildPowerCore(ped.transform, new Vector3(0f, 2.4f, 0f), 0.8f);
            }
            Particles("Motes", b, new Vector3(0f, 5f, 2f), ParticleGlow("FX_Mote", new Color(1.2f, 0.8f, 2.4f)), new Vector3(28f, 10f, 6f), 6f, 6f, 0.15f, 0.3f, true);
            Models.BuildAlien(Models.Species.Moth, b, new Vector3(-12f, 0f, 2f), 160f, 0.8f, "Lumen the Moth");
            CreateLight("Violet Glow L", b, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(0.7f, 0.5f, 1f), 3f, 14f);
            CreateLight("Violet Glow R", b, new Vector3(8f, 4f, -3f), LightType.Point, new Color(0.6f, 0.6f, 1f), 3f, 14f);

            // ---- Player, boss ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("Hollow Warden", new Vector3(3f, 5.8f, 0f), 18, 0.15f,
                new Vector2(0f, 1.3f), new Vector2(2.0f, 2.4f), new Vector2(0f, 1.3f), new Vector2(1.6f, 2.0f), 1.3f, 3.0f, 180f);
            Material coreCalm = Glow("Warden_CoreCalm", new Color(1.2f, 1.4f, 3.2f));
            Material coreAngry = Glow("Warden_CoreAngry", new Color(3.2f, 0.6f, 0.4f));
            Models.WardenParts parts = Models.BuildWarden(body.Visual, coreCalm);

            GameObject orbPop = ArenaKit.Pop("OrbPop", new Color(1.2f, 1.4f, 3f), 18);
            Projectile orb = ArenaKit.Shot("WardenOrb", 0.42f, 3f, true, Glow("FX_WardenOrb", new Color(1.2f, 1.6f, 3.2f)), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), orbPop);
            Shockwave wave = ArenaKit.Wave("WardenWave", 3.6f, Glow("FX_WardenWave", new Color(1.6f, 0.8f, 3f)), Glow("FX_WardenWaveRim", new Color(0.8f, 0.4f, 1.6f)));

            var warden = Add<HollowWarden>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = "Hollow Warden";
                Ref(so, "player", player.transform);
                Ref(so, "visual", body.Visual);
                Ref(so, "orbitRing", parts.Ring);
                Ref(so, "coreRenderer", parts.Core);
                Ref(so, "coreCalm", coreCalm);
                Ref(so, "coreAngry", coreAngry);
                Ref(so, "dizzyStars", body.Stars);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "bodyHurtbox", body.Hurtbox);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "orbPrefab", orb);
                Ref(so, "wavePrefab", wave);
            });
            ArenaKit.FinishBoss(body.Root);
            CreateLight("Core Light", parts.Core.transform, Vector3.back, LightType.Point, new Color(0.6f, 0.7f, 1f), 2.5f, 6f);

            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Arena_F", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 10f, Contrast = 10f, PostExposure = 0.2f, Vignette = 0.32f });
            ArenaKit.Manager("F", player, warden, core, new Vector3(0f, 6f, 0f), grantDash: true);
            ArenaKit.Save(scene, PathF);
        }
    }
}
