using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.Level;
using BloomBeyond.UI;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// "Fight_1-2_EmberPass": a 2D side fight in the middle of Cinder-4, past the Scorch Pit (see EmberPass.cs).
    ///   x -10        you arrive from the canyon
    ///   x 6          wave 1: three magma slimes (brambles of slag at -2 and 14)
    ///   x 26         wave 2: two magma slimes and a BIG one (18 and 34)
    ///   x 46         CLINKER, the slag golem (38 and 56). His shell only cracks to L.
    ///   x 64         the way back to the canyon (past the slag wall), open once Clinker is down
    /// Menu: Bloom Beyond > Open Fight: 1-2 Ember Pass.
    /// </summary>
    internal static class EmberPassBuilder
    {
        public const string ScenePath = Root + "/Scenes/Story/Fight_1-2_EmberPass.unity";
        public const string AfterPassSpawn = "after_pass";
        private const float LeftX = -14f, RightX = 69f;

        public static void Build()
        {
            EnsureFolder(Root + "/Scenes/Story");
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.1f, 0.04f, 0.04f);
            ArenaKit.Lighting(sky, new Color(0.7f, 0.4f, 0.3f), new Color(0.35f, 0.18f, 0.14f), new Color(0.12f, 0.06f, 0.05f),
                              new Color(1f, 0.75f, 0.55f), 0.95f, new Vector3(40f, -30f, 0f), 30f, 100f);

            // ---- Ground and walls ----
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            int ground = Layer("Ground");
            float mid = (LeftX + RightX) / 2f, length = RightX - LeftX;
            var floor = Empty("Floor (collider)", t, new Vector3(mid, 0f, 0f));
            floor.layer = ground;
            Box2D(floor, new Vector2(0f, -1.5f), new Vector2(length, 3f));
            foreach (float wx in new[] { LeftX - 0.5f, RightX + 0.5f })
            {
                var wall = Empty("Wall", t, new Vector3(wx, 12f, 0f));
                wall.layer = ground;
                Box2D(wall, Vector2.zero, new Vector2(1f, 30f));
            }
            Material basalt = Mat("Cinder_Basalt", new Color(0.18f, 0.14f, 0.14f), 0.3f);
            Material sand = Mat("Cinder_Sand", new Color(0.62f, 0.42f, 0.32f), 0.15f);
            Material cliff = Mat("Cinder_Cliff2", new Color(0.32f, 0.18f, 0.16f), 0.1f);
            Material lava = Glow("Cinder_Lava", new Color(2.6f, 0.8f, 0.15f));
            Material slag = Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f);
            Material ember = Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f));
            Prim(PrimitiveType.Cube, "Rock Floor", t, new Vector3(mid, -1.5f, 0.5f), new Vector3(length + 4f, 3f, 5f), basalt);
            Prim(PrimitiveType.Cube, "Ash Top", t, new Vector3(mid, -0.08f, 0.5f), new Vector3(length + 4f, 0.16f, 5.05f), sand);
            for (float x = LeftX + 3f; x < RightX; x += 7.3f)   // Glowing cracks in the floor (decor).
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Floor Crack", t, new Vector3(x, 0.01f, 1.2f), new Vector3(2.2f, 0.02f, 0.12f), ember), 0f, 20f, 0f));

            // ---- Backdrop: a tunnel wall, lavafalls, embers ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 59, new Color(1f, 0.45f, 0.15f), 0f, 6, 0.09f, 9f, true);   // Heat rising off the magma.
            NoShadow(Prim(PrimitiveType.Cube, "Tunnel Back Wall", b, new Vector3(mid, 8f, 9f), new Vector3(length + 60f, 20f, 1f), cliff));
            NoShadow(Prim(PrimitiveType.Cube, "Tunnel Ceiling", b, new Vector3(mid, 15f, 4f), new Vector3(length + 60f, 1f, 12f), cliff));
            var rng = new System.Random(42);
            for (int i = 0; i < 22; i++)
            {
                float x = LeftX - 8f + i * 4.6f + (float)rng.NextDouble() * 2f;
                float h = 2f + (float)rng.NextDouble() * 6f;
                NoShadow(Prim(PrimitiveType.Cube, "Rock Spire", b, new Vector3(x, h / 2f, 6f + (float)rng.NextDouble() * 2f), new Vector3(1.4f + (float)rng.NextDouble(), h, 1.4f), basalt));
                if (i % 5 == 2)
                {
                    NoShadow(Prim(PrimitiveType.Cube, "Lavafall", b, new Vector3(x + 1.5f, 7f, 8.3f), new Vector3(1.1f, 14f, 0.2f), lava));
                    CreateLight("Lavafall Glow", b, new Vector3(x + 1.5f, 3f, 6f), LightType.Point, new Color(1f, 0.45f, 0.15f), 3f, 14f);
                }
            }
            for (int i = 0; i < 9; i++)   // Stalactites.
                NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Stalactite", b, new Vector3(LeftX + i * 10f + 3f, 13.2f, 3f), new Vector3(0.6f, 1.8f, 0.6f), basalt), 0f, 0f, 180f));
            Particles("Embers", b, new Vector3(mid, 2f, 1f), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(length, 3f, 4f), 30f, 5f, 0.1f, 1.2f, true);
            for (float lx = LeftX + 6f; lx < RightX; lx += 16f)
                CreateLight("Tunnel Glow", b, new Vector3(lx, 3f, -3f), LightType.Point, new Color(1f, 0.55f, 0.3f), 2f, 16f);

            // ---- The player, coming in from the canyon ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-10f, 0.05f, 0f));
            Material puff = Glow("FX_Puff", new Color(1.8f, 1.2f, 0.9f));
            SunkenDojoBuilder.Arch(Empty("Entrance (from the pit)", null, new Vector3(-12.3f, 0f, 1.5f)).transform, basalt, ember);
            for (int i = 0; i < 4; i++)
                TestRoomBuilder.Coin(null, new Vector3(-6f + i * 1.4f, 1f + (i % 2) * 0.6f, 0f), $"emberpass:coin:{i}");

            // ---- Wave 1 ----
            AmbushGate wave1 = TestRoomBuilder.Gate<AmbushGate>("Magma Slime Ambush", 6f, 2f, new[] { -8f, 8f },
                new Mob[] { MagmaSlime(new Vector3(2f, 0f, 0f)), MagmaSlime(new Vector3(10f, 0f, 0f)), MagmaSlime(new Vector3(12.5f, 0f, 0f)) },
                slag, ember, puff, so =>
                {
                    Prop(so, "pipOnStart").stringValue = "Magma slimes! Don't let them touch you, they're HOT!";
                    Prop(so, "pipOnClear").stringValue = "Keep going! I can hear more of them...";
                    Prop(so, "objective").stringValue = "Beat the magma slimes";
                });
            var respawn1 = Empty("Respawn (wave 1)", null, new Vector3(-6f, 0.05f, 0f));

            // ---- Wave 2 ----
            for (int i = 0; i < 3; i++)
                TestRoomBuilder.Coin(null, new Vector3(16f + i * 1.2f, 2.2f, 0f), $"emberpass:coin:{4 + i}");
            AmbushGate wave2 = TestRoomBuilder.Gate<AmbushGate>("Big Magma Slime Ambush", 26f, 2f, new[] { -8f, 8f },
                new Mob[] { MagmaSlime(new Vector3(21f, 0f, 0f)), MagmaSlime(new Vector3(31.5f, 0f, 0f)), MagmaSlime(new Vector3(30f, 0f, 0f), 7, 1.7f, "Big Magma Slime") },
                slag, ember, puff, so =>
                {
                    Prop(so, "pipOnStart").stringValue = "That one's HUGE! Charge some Bloom Energy and beam it!";
                    Prop(so, "pipOnClear").stringValue = "Phew! The tunnel opens up ahead... and something big is breathing.";
                    Prop(so, "objective").stringValue = "Beat the magma slimes";
                });
            var respawn2 = Empty("Respawn (wave 2)", null, new Vector3(15f, 0.05f, 0f));

            // ---- Clinker ----
            NoShadow(Prim(PrimitiveType.Cube, "Slag Heap", b, new Vector3(52f, 1.5f, 4f), new Vector3(9f, 3f, 3f), slag));
            BogBrute clinker = ClinkerGolem(new Vector3(52f, 0f, 0f), out Hurtbox shell, out GameObject shellVisual);
            AmbushGate bossGate = TestRoomBuilder.Gate<AmbushGate>("Clinker's Den", 46f, 2f, new[] { -8f, 10f }, new Mob[] { clinker },
                slag, ember, puff, so =>
                {
                    Prop(so, "pipOnStart").stringValue = "";
                    Prop(so, "pipOnClear").stringValue = "";
                    Prop(so, "objective").stringValue = "Beat Clinker";
                });
            var bossRespawn = Empty("Respawn (Clinker)", null, new Vector3(35f, 0.05f, 0f));
            TestRoomBuilder.Label(new Vector3(52f, 5.5f, 0f), "Clinker's den", Hud.Coral);

            // ---- The way back to the canyon ----
            var door = Empty("Back to the Canyon", null, new Vector3(64f, 0f, 0f));
            Box2D(door, new Vector2(0f, 1.5f), new Vector2(1.6f, 3f), true);
            SunkenDojoBuilder.Arch(door.transform, basalt, ember);
            Add<Door2D>(door, so =>
            {
                Prop(so, "targetScene").stringValue = Levels.Get("1-2").PlanetScene;
                Prop(so, "targetSpawn").stringValue = AfterPassSpawn;
                Prop(so, "prompt").stringValue = "[E] Back to the canyon";
            });
            TestRoomBuilder.Label(new Vector3(64f, 4f, 0f), "Back to the canyon →", Hud.Mint);
            door.SetActive(false);

            // ---- Camera, look, director ----
            ArenaKit.Camera(player.transform, sky);
            TestRoomBuilder.Set(Object.FindFirstObjectByType<ArenaCamera>(), so =>
            {
                Prop(so, "sideScroll").boolValue = true;
                Prop(so, "minX").floatValue = LeftX + 13.3f;
                Prop(so, "maxX").floatValue = RightX - 13.3f;
            });
            GlobalVolume("Volume_EmberPass", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 10f, PostExposure = 0.1f, Vignette = 0.32f });
            var director = new GameObject("Ember Pass (director)");
            Add<EmberPass>(director, so =>
            {
                Ref(so, "player", player);
                Refs(so, "waves", new Object[] { wave1, wave2 });
                Refs(so, "waveRespawns", new Object[] { respawn1.transform, respawn2.transform });
                Ref(so, "bossGate", bossGate);
                Ref(so, "clinker", clinker);
                Ref(so, "clinkerShell", shell);
                Ref(so, "shellVisual", shellVisual);
                Ref(so, "bossRespawn", bossRespawn.transform);
                Ref(so, "exitDoor", door);
            });

            ArenaKit.Save(scene, ScenePath);
        }

        // =====================================================================

        /// <summary>A glowing blob of molten rock with a cooled crust on top.</summary>
        private static MossSlime MagmaSlime(Vector3 position, int hp = 3, float size = 1f, string name = "Magma Slime")
        {
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, position, hp, new Vector2(0f, 0.4f) * size, new Vector2(1.1f, 0.8f) * size, true);
            body.Visual.localScale = Vector3.one * size;
            if (body.Stars != null) body.Stars.transform.localScale = Vector3.one * size;
            Material gel = Glow("Ember_MagmaGel", new Color(2.4f, 0.7f, 0.12f));
            Material crust = Mat("Ember_Crust", new Color(0.14f, 0.1f, 0.1f), 0.4f);
            Material eye = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Prim(PrimitiveType.Sphere, "Magma", body.Visual, new Vector3(0f, 0.38f, 0f), new Vector3(1.2f, 0.78f, 1f), gel);
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Sphere, "Crust", body.Visual, new Vector3(-0.3f + i * 0.2f, 0.7f, -0.1f + (i % 2) * 0.15f), new Vector3(0.36f, 0.16f, 0.34f), crust);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Sphere, "Eye", body.Visual, new Vector3(0.18f * s, 0.5f, 0.42f), new Vector3(0.13f, 0.18f, 0.08f), eye);
            var slime = Add<MossSlime>(body.Root, so => TestRoomBuilder.SetMobParts(so, body, 0.6f * size));
            ArenaKit.FinishBoss(body.Root);
            return slime;
        }

        /// <summary>
        /// Clinker: a hulking golem of cooled lava with glowing cracks, and a SLAG SHELL on his back and shoulders
        /// (the hurtbox is armored until an L hit cracks it). Uses the Bog Brute brain: red glow, charge, pant.
        /// </summary>
        private static BogBrute ClinkerGolem(Vector3 position, out Hurtbox shell, out GameObject shellVisual)
        {
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody("Clinker (slag golem)", position, 16, new Vector2(0f, 1.2f), new Vector2(2f, 2.4f), true, armored: true);
            shell = body.Hurtbox;
            Transform v = body.Visual;
            Material rock = Mat("Clinker_Rock", new Color(0.3f, 0.2f, 0.17f), 0.25f);
            Material dark = Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f);
            Material crack = Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f));
            Material eye = Glow("Clinker_Eye", new Color(3f, 2.2f, 0.4f));

            Prim(PrimitiveType.Sphere, "Body", v, new Vector3(0f, 1.25f, 0f), new Vector3(2.1f, 2.2f, 1.7f), rock);
            Prim(PrimitiveType.Sphere, "Head", v, new Vector3(0f, 2.35f, 0.35f), new Vector3(1.0f, 0.8f, 0.9f), rock);
            for (int s = -1; s <= 1; s += 2)
            {
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", v, new Vector3(0.25f * s, 2.42f, 0.75f), new Vector3(0.18f, 0.1f, 0.08f), eye));
                Rot(Prim(PrimitiveType.Capsule, "Arm", v, new Vector3(1.15f * s, 1.0f, 0.2f), new Vector3(0.65f, 0.75f, 0.6f), rock), 0f, 0f, 14f * s);
                Prim(PrimitiveType.Cube, "Fist", v, new Vector3(1.35f * s, 0.3f, 0.35f), Vector3.one * 0.75f, rock);
                Prim(PrimitiveType.Cube, "Foot", v, new Vector3(0.55f * s, 0.15f, 0.2f), new Vector3(0.7f, 0.3f, 0.8f), rock);
            }
            for (int i = 0; i < 6; i++)   // Glowing magma cracks across the chest.
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Magma Crack", v, new Vector3(-0.5f + i * 0.2f, 0.7f + (i % 3) * 0.35f, 0.84f), new Vector3(0.06f, 0.45f, 0.04f), crack), 0f, 0f, (i % 2 == 0 ? 25f : -20f)));

            // The slag shell: dark plates over the back and shoulders (they drop off when cracked).
            var plates = Empty("Slag Shell", v, Vector3.zero);
            Prim(PrimitiveType.Sphere, "Back Plate", plates.transform, new Vector3(0f, 1.45f, -0.45f), new Vector3(2.3f, 2.0f, 1.2f), dark);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Sphere, "Shoulder Plate", plates.transform, new Vector3(0.95f * s, 1.95f, 0f), new Vector3(1.0f, 0.6f, 1.1f), dark);
            Prim(PrimitiveType.Sphere, "Helmet", plates.transform, new Vector3(0f, 2.7f, 0.25f), new Vector3(1.1f, 0.45f, 1.0f), dark);
            shellVisual = plates;

            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: charge (red)", body.Root.transform, new Vector3(0f, 1.3f, -1.1f), Vector3.one, Glow("Mudjaw_Tell", new Color(3f, 0.35f, 0.3f)))).transform;
            var brute = Add<BogBrute>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 1.05f);
                Prop(so, "unbeatable").boolValue = false;
                Prop(so, "walkSpeed").floatValue = 2.0f;
                Prop(so, "chargeSpeed").floatValue = 12f;
                Prop(so, "recoverTime").floatValue = 1.3f;
                Ref(so, "tell", tell);
                Prop(so, "knockbackTaken").floatValue = 0.25f;
                Prop(so, "wakeRange").floatValue = 30f;
            });
            ArenaKit.FinishBoss(body.Root);
            return brute;
        }
    }
}
