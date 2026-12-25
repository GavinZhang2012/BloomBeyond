using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.Level;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// "Story_1-1_ColdOpen": the first landing on Glimmermarsh (see ColdOpen.cs for the story beats).
    ///   x -12        the ship (landed)                x -9     the player starts here, with NO attacks
    ///   x 12         the ambush: brambles at x 3 and x 21, Mudjaw (unbeatable) drops in
    ///   x 34..58     Corvus's training clearing: dummy (42), Spit-Frog on a lily pad (49), seed pods (53..58)
    ///   x 70         a wave of swamp critters (brambles at 62 and 78)
    ///   x 86         the Mudjaw rematch (brambles at 79 and 96)
    ///   x 95.5       the path into the frog village (the Glimmermarsh planet stage), open at the end
    /// Menu: Bloom Beyond > Open Story: 1-1 Cold Open.
    /// </summary>
    internal static class ColdOpenBuilder
    {
        public const string ScenePath = Root + "/Scenes/Story/Story_1-1_ColdOpen.unity";
        private const float LeftX = -16f, RightX = 99f;

        public static void Build()
        {
            EnsureFolder(Root + "/Scenes/Story");
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.04f, 0.08f, 0.12f);
            ArenaKit.Lighting(sky, new Color(0.35f, 0.5f, 0.6f), new Color(0.18f, 0.3f, 0.32f), new Color(0.05f, 0.08f, 0.08f),
                              new Color(0.7f, 0.85f, 1f), 0.9f, new Vector3(40f, -25f, 0f), 30f, 100f);

            // ---- Ground ----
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
            Material mud = Mat("Test_Mud", new Color(0.14f, 0.18f, 0.14f), 0.35f);
            Material moss = Mat("Test_Moss", new Color(0.2f, 0.42f, 0.24f), 0.2f);
            Material pad = Mat("Test_LilyPad", new Color(0.25f, 0.6f, 0.3f), 0.45f);
            Material wood = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            Material shroom = Glow("Test_Glowshroom", new Color(0.4f, 2.2f, 1.6f));
            Material stone = Mat("Dojo_Stone", new Color(0.3f, 0.33f, 0.3f), 0.15f);
            Material lanternGlow = Glow("Cold_Lantern", new Color(2.6f, 1.6f, 0.6f));
            Prim(PrimitiveType.Cube, "Mud", t, new Vector3(mid, -1.5f, 0.5f), new Vector3(length + 4f, 3f, 5f), mud);
            Prim(PrimitiveType.Cube, "Moss Top", t, new Vector3(mid, -0.08f, 0.5f), new Vector3(length + 4f, 0.16f, 5.05f), moss);

            // ---- Backdrop: still water, glowing mushrooms, fireflies, a moon ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            NoShadow(Prim(PrimitiveType.Cube, "Water", b, new Vector3(mid, -0.4f, 25f), new Vector3(length + 80f, 0.1f, 40f), Mat("Test_Water", new Color(0.05f, 0.14f, 0.18f), 0.95f)));
            var rng = new System.Random(11);
            for (int i = 0; i < 36; i++)
            {
                float x = LeftX - 12f + i * 4f + (float)rng.NextDouble() * 2f;
                float z = 6f + (float)rng.NextDouble() * 14f;
                float h = 1.5f + (float)rng.NextDouble() * 4f;
                NoShadow(Prim(PrimitiveType.Cylinder, "Shroom Stem", b, new Vector3(x, h / 2f, z), new Vector3(0.35f, h / 2f, 0.35f), moss));
                NoShadow(Prim(PrimitiveType.Sphere, "Shroom Cap", b, new Vector3(x, h, z), new Vector3(1.8f, 0.7f, 1.8f), shroom));
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Moon", b, new Vector3(20f, 12f, 45f), Vector3.one * 3f, Glow("Test_Moon", new Color(2.2f, 2.4f, 2.6f))));
            Particles("Fireflies", b, new Vector3(mid, 3f, 2f), ParticleGlow("FX_Firefly", new Color(1.6f, 2.6f, 0.8f)), new Vector3(length, 5f, 4f), 22f, 6f, 0.1f, 0.4f, true);
            for (float lx = LeftX + 6f; lx < RightX; lx += 18f)
                CreateLight("Shroom Glow", b, new Vector3(lx, 3f, -3f), LightType.Point, new Color(0.4f, 1f, 0.8f), 2f, 18f);

            // ---- The landed ship and the player ----
            var shipSpot = Empty("Landed Ship", null, new Vector3(-12.5f, 1.15f, 2f), 90f);
            shipSpot.transform.localScale = Vector3.one * 1.5f;
            Models.BuildShip(shipSpot.transform);
            NoShadow(Prim(PrimitiveType.Cylinder, "Scorch Mark", t, new Vector3(-12.5f, 0.02f, 1.5f), new Vector3(4f, 0.01f, 2.5f), Mat("Cold_Scorch", new Color(0.06f, 0.07f, 0.06f), 0.1f)));
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            Material puff = Glow("FX_Puff", new Color(1.4f, 1.8f, 1.6f));

            // A few coins to grab on the walk in (saved ids: only once).
            for (int i = 0; i < 5; i++)
                TestRoomBuilder.Coin(null, new Vector3(-3f + i * 1.3f, 1f + (i % 2) * 0.5f, 0f), $"coldopen:coin:{i}");
            TestRoomBuilder.Pip(-2f, "Ooh, coins! They buy extra hearts back at the Bloom Station.", 1.5f, 3f);
            TestRoomBuilder.Pip(7f, "So peaceful. Not a single angry creature in sight!", 1.5f, 3f);

            // ---- 2: the ambush (Mudjaw can't be beaten here) ----
            Material bramble = Mat("Test_Bramble", new Color(0.12f, 0.22f, 0.1f), 0.1f);
            Material thorn = Glow("Test_Thorn", new Color(2.4f, 0.6f, 1.6f));
            BogBrute ambushBrute = Mudjaw("Mudjaw (cold open, unbeatable)", new Vector3(18f, 0f, 0f), 99, true);
            AmbushGate ambushGate = TestRoomBuilder.Gate<AmbushGate>("Ambush (scripted loss)", 12f, 2f, new[] { -9f, 9f }, new Mob[0], bramble, thorn, puff, so =>
            {
                Prop(so, "pipOnStart").stringValue = "W-what is THAT?!";
                Prop(so, "pipOnClear").stringValue = "";
                Prop(so, "objective").stringValue = "Survive!";
            });

            // ---- Corvus (a cloaked stranger, for now) ----
            var corvusGo = Empty("Corvus (cloaked)", null, new Vector3(30f, 0f, 0f));
            Transform corvusVisual = CorvusModel(corvusGo.transform);
            var labelGo = Empty("Label: Corvus", corvusGo.transform, new Vector3(0f, 3.7f, 0f));
            var corvusLabel = Add<WorldLabel>(labelGo, so =>
            {
                Prop(so, "text").stringValue = "???";
                Prop(so, "color").colorValue = Hud.Lavender;
                Prop(so, "maxDistance").floatValue = 40f;
            });
            corvusGo.SetActive(false);

            // ---- 4: the training clearing ----
            var clearingSpawn = Empty("Clearing Spawn", null, new Vector3(36f, 0.05f, 0f));
            var teachSpot = Empty("Corvus Teach Spot", null, new Vector3(39.5f, 0f, 0f));
            for (int i = 0; i < 9; i++)   // A ring of old standing stones and lanterns.
            {
                float x = 33f + i * 3.2f;
                NoShadow(Prim(PrimitiveType.Cube, "Standing Stone", b, new Vector3(x, 1.2f, 3.5f), new Vector3(0.8f, 2.4f + (i % 3) * 0.5f, 0.6f), stone));
                if (i % 2 == 0)
                {
                    NoShadow(Prim(PrimitiveType.Cylinder, "Lantern Post", b, new Vector3(x + 1.6f, 0.9f, 2f), new Vector3(0.1f, 0.9f, 0.1f), wood));
                    NoShadow(Prim(PrimitiveType.Sphere, "Lantern", b, new Vector3(x + 1.6f, 1.9f, 2f), new Vector3(0.35f, 0.45f, 0.35f), lanternGlow));
                }
            }
            CreateLight("Clearing Glow", b, new Vector3(46f, 3f, -3f), LightType.Point, new Color(1f, 0.8f, 0.5f), 2.5f, 16f);
            TestRoomBuilder.Label(new Vector3(46f, 5.5f, 0f), "The Training Clearing", Hud.Lavender);

            TrainingDummy dummy = TestRoomBuilder.Dummy("Training Dummy (lesson 1)", new Vector3(42.5f, 0f, 0f), false, wood);
            TestRoomBuilder.Label(new Vector3(42.5f, 2.6f, 0f), "Training dummy", Hud.Mint);

            var lily = ArenaKit.OneWay(t, "Lily Pad (lesson 2)", new Vector3(50f, 2.2f, 0f), 3f);
            Prim(PrimitiveType.Cylinder, "Pad", lily.transform, new Vector3(0f, -0.1f, 0.2f), new Vector3(3.3f, 0.1f, 2.4f), pad);
            Prim(PrimitiveType.Cylinder, "Stem", lily.transform, new Vector3(0f, -1.2f, 0.4f), new Vector3(0.25f, 1.1f, 0.25f), moss);
            SpitFrog frog = TestRoomBuilder.BuildSpitFrog(new Vector3(50f, 2.2f, 0f));
            frog.gameObject.SetActive(false);

            Material podMat = Glow("Cold_SeedPod", new Color(0.8f, 2.4f, 0.9f));
            Material podCrack = Glow("Cold_SeedPodCrack", new Color(2.8f, 2.4f, 0.8f));
            var pods = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 54f + i * 2f;
                NoShadow(Prim(PrimitiveType.Cylinder, "Stump", t, new Vector3(x, 0.25f, 0.3f), new Vector3(0.7f, 0.25f, 0.7f), wood));
                Smashable pod = TestRoomBuilder.Smash("Seed Pod " + (i + 1), new Vector3(x, 0.5f, 0f), 0.7f, 1.1f, podMat, podCrack, 1, null, null, blocksPath: false);
                pods[i] = pod.GetComponent<Health>();
            }
            TestRoomBuilder.Label(new Vector3(56f, 2.6f, 0f), "Seed pods: K only", Hud.Gold);

            // ---- 5a: a wave of swamp critters ----
            AmbushGate waveGate = TestRoomBuilder.Gate<AmbushGate>("Swamp Critter Ambush", 70f, 2f, new[] { -8f, 8f },
                new Mob[] { TestRoomBuilder.BuildMossSlime(new Vector3(66f, 0f, 0f)), TestRoomBuilder.BuildSpitFrog(new Vector3(74.5f, 0f, 0f)),
                            TestRoomBuilder.BuildMossSlime(new Vector3(76f, 0f, 0f)) },
                bramble, thorn, puff, so =>
                {
                    Prop(so, "startArmed").boolValue = false;
                    Prop(so, "pipOnStart").stringValue = "Here they come! Use what Corvus taught you!";
                    Prop(so, "pipOnClear").stringValue = "";
                    Prop(so, "objective").stringValue = "Beat the swamp critters";
                    Prop(so, "pipWhenDisarmed").stringValue = "Hold on, Corvus isn't done teaching you yet!";
                });
            var waveRespawn = Empty("Respawn (before the critters)", null, new Vector3(59.5f, 0.05f, 0f));

            // ---- 5b: the Mudjaw rematch ----
            BogBrute rematchBrute = Mudjaw("Mudjaw (rematch)", new Vector3(92f, 0f, 0f), 14, false);
            AmbushGate rematchGate = TestRoomBuilder.Gate<AmbushGate>("Mudjaw Rematch", 86f, 2f, new[] { -7f, 10f }, new Mob[] { rematchBrute },
                bramble, thorn, puff, so =>
                {
                    Prop(so, "startArmed").boolValue = false;
                    Prop(so, "pipOnStart").stringValue = "";
                    Prop(so, "pipOnClear").stringValue = "You did it! Mudjaw's down!";
                    Prop(so, "objective").stringValue = "Beat Mudjaw";
                });
            var rematchRespawn = Empty("Respawn (before the rematch)", null, new Vector3(76.5f, 0.05f, 0f));

            // ---- 6: farewell, the feather, the way on ----
            var farewellSpot = Empty("Corvus Farewell Spot", null, new Vector3(90f, 0f, 0f));
            var featherGo = Empty("Dark Feather (foreshadowing)", null, new Vector3(90f, 0.15f, 0f));
            var featherVis = Empty("Visual", featherGo.transform, new Vector3(0f, 0.25f, 0f));
            NoShadow(Rot(Prim(PrimitiveType.Capsule, "Vane", featherVis.transform, Vector3.zero, new Vector3(0.18f, 0.42f, 0.05f), Mat("Corvus_Feather", new Color(0.2f, 0.2f, 0.38f), 0.35f, new Color(0.08f, 0.08f, 0.2f))), 0f, 0f, 35f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Quill", featherVis.transform, new Vector3(0.22f, -0.32f, 0f), new Vector3(0.03f, 0.15f, 0.03f), Glow("Crow_Storm", new Color(0.8f, 1.6f, 3f))), 0f, 0f, 35f));
            Add<FloatBob>(featherVis, so => { Prop(so, "height").floatValue = 0.08f; Prop(so, "speed").floatValue = 2f; Prop(so, "spinDegreesPerSecond").floatValue = 60f; });
            featherGo.SetActive(false);

            var door = Empty("Path to the Frog Village", null, new Vector3(95.5f, 0f, 0f));
            Box2D(door, new Vector2(0f, 1.5f), new Vector2(1.6f, 3f), true);
            SunkenDojoBuilder.Arch(door.transform, Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f), lanternGlow);
            Add<Door2D>(door, so =>
            {
                Prop(so, "targetScene").stringValue = Levels.Get("1-1").PlanetScene;
                Prop(so, "targetSpawn").stringValue = "";
                Prop(so, "prompt").stringValue = "[E] Into the frog village";
            });
            TestRoomBuilder.Label(new Vector3(95.5f, 4f, 0f), "Frog Village →", Hud.Mint);
            door.SetActive(false);

            // ---- Camera, look, director ----
            ArenaKit.Camera(player.transform, sky);
            TestRoomBuilder.Set(Object.FindFirstObjectByType<ArenaCamera>(), so =>
            {
                Prop(so, "sideScroll").boolValue = true;
                Prop(so, "minX").floatValue = LeftX + 13.3f;
                Prop(so, "maxX").floatValue = RightX - 13.3f;
            });
            GlobalVolume("Volume_ColdOpen", new Look { Bloom = 0.8f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 8f, PostExposure = 0.15f, Vignette = 0.3f });
            var director = new GameObject("Cold Open (director)");
            Add<ColdOpen>(director, so =>
            {
                Ref(so, "player", player);
                Ref(so, "ambushGate", ambushGate);
                Ref(so, "ambushBrute", ambushBrute);
                Ref(so, "corvus", corvusGo.transform);
                Ref(so, "corvusVisual", corvusVisual);
                Ref(so, "corvusLabel", corvusLabel);
                Ref(so, "clearingSpawn", clearingSpawn.transform);
                Ref(so, "corvusTeachSpot", teachSpot.transform);
                Ref(so, "dummy", dummy.GetComponent<Health>());
                Ref(so, "lessonFrog", frog);
                Refs(so, "seedPods", pods);
                Ref(so, "waveGate", waveGate);
                Ref(so, "waveRespawn", waveRespawn.transform);
                Ref(so, "rematchGate", rematchGate);
                Ref(so, "rematchBrute", rematchBrute);
                Ref(so, "rematchRespawn", rematchRespawn.transform);
                Ref(so, "corvusFarewellSpot", farewellSpot.transform);
                Ref(so, "feather", featherGo);
                Ref(so, "exitDoor", door);
                Ref(so, "puffMaterial", puff);
            });

            ArenaKit.Save(scene, ScenePath);
        }

        // =====================================================================

        /// <summary>Mudjaw: a hulking mud brute with an underbite, tusks and the Toad gang's red bandana.</summary>
        private static BogBrute Mudjaw(string name, Vector3 position, int hp, bool unbeatable)
        {
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, position, hp, new Vector2(0f, 1.1f), new Vector2(1.9f, 2.2f), true);
            Transform v = body.Visual;
            Material mud = Mat("Mudjaw_Mud", new Color(0.36f, 0.27f, 0.18f), 0.35f);
            Material belly = Mat("Mudjaw_Belly", new Color(0.55f, 0.44f, 0.3f), 0.25f);
            Material moss = Mat("Mudjaw_Moss", new Color(0.2f, 0.4f, 0.16f), 0.1f);
            Material tusk = Mat("Mudjaw_Tusk", new Color(0.95f, 0.92f, 0.82f), 0.5f);
            Material eye = Glow("Mudjaw_Eye", new Color(3f, 0.9f, 0.3f));
            Material bandana = Mat("Toad_Bandana", new Color(0.86f, 0.22f, 0.22f), 0.3f);

            Prim(PrimitiveType.Sphere, "Body", v, new Vector3(0f, 1.15f, 0f), new Vector3(2.1f, 2.0f, 1.7f), mud);
            Prim(PrimitiveType.Sphere, "Belly", v, new Vector3(0f, 0.95f, 0.45f), new Vector3(1.5f, 1.4f, 1.0f), belly);
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Sphere, "Moss Clump", v, new Vector3(-0.6f + i * 0.3f, 2.0f - Mathf.Abs(i - 2) * 0.12f, -0.35f), new Vector3(0.5f, 0.3f, 0.5f), moss);
            Prim(PrimitiveType.Sphere, "Jaw", v, new Vector3(0f, 1.45f, 0.75f), new Vector3(1.2f, 0.55f, 0.6f), mud);
            for (int s = -1; s <= 1; s += 2)
            {
                Rot(Prim(PrimitiveType.Capsule, "Tusk", v, new Vector3(0.35f * s, 1.85f, 0.95f), new Vector3(0.12f, 0.22f, 0.12f), tusk), -15f, 0f, -12f * s);
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", v, new Vector3(0.32f * s, 2.05f, 0.72f), new Vector3(0.16f, 0.1f, 0.08f), eye));
                Rot(Prim(PrimitiveType.Capsule, "Arm", v, new Vector3(1.05f * s, 0.95f, 0.2f), new Vector3(0.5f, 0.65f, 0.5f), mud), 0f, 0f, 12f * s);
                Prim(PrimitiveType.Sphere, "Fist", v, new Vector3(1.2f * s, 0.3f, 0.35f), Vector3.one * 0.6f, mud);
                Prim(PrimitiveType.Sphere, "Foot", v, new Vector3(0.5f * s, 0.12f, 0.2f), new Vector3(0.6f, 0.25f, 0.7f), mud);
            }
            Prim(PrimitiveType.Cylinder, "Gang Bandana", v, new Vector3(-1.07f, 1.2f, 0.2f), new Vector3(0.58f, 0.08f, 0.58f), bandana);
            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: charge (red)", body.Root.transform, new Vector3(0f, 1.2f, -1.1f), Vector3.one, Glow("Mudjaw_Tell", new Color(3f, 0.35f, 0.3f)))).transform;

            var brute = Add<BogBrute>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 1.0f);
                Prop(so, "unbeatable").boolValue = unbeatable;
                Ref(so, "tell", tell);
                Prop(so, "knockbackTaken").floatValue = 0.3f;
                Prop(so, "wakeRange").floatValue = 30f;
            });
            ArenaKit.FinishBoss(body.Root);
            return brute;
        }

        /// <summary>A tall hooded cloak with glowing eyes and a staff. Dark feathers poke out from the hem (a hint).</summary>
        private static Transform CorvusModel(Transform parent)
        {
            var v = Empty("Visual", parent, Vector3.zero, 240f).transform;
            Material cloak = Mat("Corvus_Cloak", new Color(0.16f, 0.14f, 0.22f), 0.2f);
            Material inner = Mat("Corvus_Inner", new Color(0.03f, 0.03f, 0.05f), 0.1f);
            Material eye = Glow("Corvus_Eye", new Color(2.8f, 2.4f, 1.2f));
            Material feather = Mat("Corvus_Feather", new Color(0.2f, 0.2f, 0.38f), 0.35f, new Color(0.08f, 0.08f, 0.2f));
            Material wood = Mat("Corvus_Staff", new Color(0.3f, 0.22f, 0.16f), 0.3f);

            Prim(PrimitiveType.Capsule, "Cloak", v, new Vector3(0f, 1.25f, 0f), new Vector3(1.15f, 1.25f, 0.95f), cloak);
            Prim(PrimitiveType.Cylinder, "Cloak Hem", v, new Vector3(0f, 0.25f, 0f), new Vector3(1.4f, 0.25f, 1.15f), cloak);
            Prim(PrimitiveType.Sphere, "Hood", v, new Vector3(0f, 2.45f, -0.05f), new Vector3(0.95f, 1.0f, 0.95f), cloak);
            Prim(PrimitiveType.Sphere, "Hood Shadow", v, new Vector3(0f, 2.4f, 0.28f), new Vector3(0.6f, 0.65f, 0.45f), inner);
            for (int s = -1; s <= 1; s += 2)
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", v, new Vector3(0.14f * s, 2.45f, 0.5f), new Vector3(0.1f, 0.06f, 0.05f), eye));
            for (int i = 0; i < 4; i++)   // Feathers peeking out under the hem.
                Rot(Prim(PrimitiveType.Capsule, "Hem Feather", v, new Vector3(-0.45f + i * 0.3f, 0.1f, -0.35f), new Vector3(0.12f, 0.28f, 0.05f), feather), 70f, 0f, (i - 1.5f) * 20f);
            Rot(Prim(PrimitiveType.Capsule, "Hood Feather", v, new Vector3(0.1f, 3.0f, -0.35f), new Vector3(0.1f, 0.3f, 0.05f), feather), -40f, 0f, 10f);
            Prim(PrimitiveType.Cylinder, "Staff", v, new Vector3(0.75f, 1.4f, 0.25f), new Vector3(0.08f, 1.4f, 0.08f), wood);
            NoShadow(Prim(PrimitiveType.Sphere, "Staff Gem", v, new Vector3(0.75f, 2.85f, 0.25f), Vector3.one * 0.22f, Glow("Crow_Storm", new Color(0.8f, 1.6f, 3f))));
            return v;
        }
    }
}
