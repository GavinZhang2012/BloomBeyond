using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Level;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Phase 1 test room: a small night-swamp side view (same layout rules as the arenas: floor top at
    /// y = 0, walls at x = +/-12.5) with the player, two practice dummies (one with a shell only L can
    /// crack), a Moss Slime on the ground and a Spit-Frog on a lily pad. Every move is unlocked there.
    /// Menu: Bloom Beyond > Open Test Room.
    /// </summary>
    internal static class TestRoomBuilder
    {
        public const string ScenePath = Root + "/Scenes/Test/TestRoom_Phase1.unity";
        private const float LeftX = -13.5f, RightX = 64f;

        public static void Build()
        {
            EnsureFolder(Root + "/Scenes/Test");
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.04f, 0.08f, 0.12f);
            ArenaKit.Lighting(sky, new Color(0.35f, 0.5f, 0.6f), new Color(0.18f, 0.3f, 0.32f), new Color(0.05f, 0.08f, 0.08f),
                              new Color(0.7f, 0.85f, 1f), 0.9f, new Vector3(40f, -25f, 0f), 30f, 100f);

            // ---- Ground: one long side-scrolling course from x = LeftX to x = RightX ----
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            int groundLayer = Layer("Ground");
            float mid = (LeftX + RightX) / 2f, length = RightX - LeftX;
            var floor = Empty("Floor (collider)", t, new Vector3(mid, 0f, 0f));
            floor.layer = groundLayer;
            Box2D(floor, new Vector2(0f, -1.5f), new Vector2(length, 3f));
            foreach (float wx in new[] { LeftX - 0.5f, RightX + 0.5f })
            {
                var wall = Empty(wx < 0f ? "Wall Left" : "Wall Right", t, new Vector3(wx, 12f, 0f));
                wall.layer = groundLayer;
                Box2D(wall, Vector2.zero, new Vector2(1f, 30f));
            }
            Material mud = Mat("Test_Mud", new Color(0.14f, 0.18f, 0.14f), 0.35f);
            Material moss = Mat("Test_Moss", new Color(0.2f, 0.42f, 0.24f), 0.2f);
            Material pad = Mat("Test_LilyPad", new Color(0.25f, 0.6f, 0.3f), 0.45f);
            Material wood = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            Material shroom = Glow("Test_Glowshroom", new Color(0.4f, 2.2f, 1.6f));
            Prim(PrimitiveType.Cube, "Mud", t, new Vector3(mid, -1.5f, 0.5f), new Vector3(length + 4f, 3f, 5f), mud);
            Prim(PrimitiveType.Cube, "Moss Top", t, new Vector3(mid, -0.08f, 0.5f), new Vector3(length + 4f, 0.16f, 5.05f), moss);

            // The Spit-Frog's lily pad (one-way: jump up through it).
            var lily = ArenaKit.OneWay(t, "Lily Pad (Spit-Frog)", new Vector3(8.5f, 2.2f, 0f), 3f);
            Prim(PrimitiveType.Cylinder, "Pad", lily.transform, new Vector3(0f, -0.1f, 0.2f), new Vector3(3.3f, 0.1f, 2.4f), pad);
            Prim(PrimitiveType.Cylinder, "Stem", lily.transform, new Vector3(0f, -1.2f, 0.4f), new Vector3(0.25f, 1.1f, 0.25f), moss);

            // ---- Backdrop: still water, glowing mushrooms, fireflies ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            NoShadow(Prim(PrimitiveType.Cube, "Water", b, new Vector3(0f, -0.4f, 25f), new Vector3(160f, 0.1f, 40f), Mat("Test_Water", new Color(0.05f, 0.14f, 0.18f), 0.95f)));
            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float x = -26f + i * 4f + (float)rng.NextDouble() * 2f;
                float z = 6f + (float)rng.NextDouble() * 14f;
                float h = 1.5f + (float)rng.NextDouble() * 4f;
                NoShadow(Prim(PrimitiveType.Cylinder, "Shroom Stem", b, new Vector3(x, h / 2f, z), new Vector3(0.35f, h / 2f, 0.35f), moss));
                NoShadow(Prim(PrimitiveType.Sphere, "Shroom Cap", b, new Vector3(x, h, z), new Vector3(1.8f, 0.7f, 1.8f), shroom));
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Moon", b, new Vector3(-10f, 12f, 45f), Vector3.one * 3f, Glow("Test_Moon", new Color(2.2f, 2.4f, 2.6f))));
            Particles("Fireflies", b, new Vector3(mid, 3f, 2f), ParticleGlow("FX_Firefly", new Color(1.6f, 2.6f, 0.8f)), new Vector3(length, 5f, 4f), 16f, 6f, 0.1f, 0.4f, true);
            for (float lx = 0f; lx < RightX; lx += 20f)
                CreateLight("Shroom Glow", b, new Vector3(lx, 3f, -3f), LightType.Point, new Color(0.4f, 1f, 0.8f), 2f, 18f);

            // ---- Player and the ship (the exit) ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            Material puff = Glow("FX_Puff", new Color(1.4f, 1.8f, 1.6f));
            var exitGo = Empty("Ship Pad (exit)", null, new Vector3(-12f, 0f, 0f));
            Box2D(exitGo, new Vector2(0f, 2f), new Vector2(2f, 4f), true);
            NoShadow(Prim(PrimitiveType.Cylinder, "Pad", exitGo.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.6f, 0.05f, 2.6f), Glow("Test_ShipPad", new Color(0.4f, 1.6f, 2.6f))));
            NoShadow(Prim(PrimitiveType.Capsule, "Ship (placeholder)", exitGo.transform, new Vector3(-0.6f, 2.2f, 2f), new Vector3(2.2f, 1.4f, 2.2f), Mat("Test_ShipHull", new Color(0.85f, 0.87f, 0.95f), 0.7f)));
            Label(new Vector3(-12f, 4.6f, 0f), "Ship (exit)", Hud.Sky);
            LevelGoal goal = null;   // Built below; the exit is wired at the end.

            // ---- Practice dummies ----
            Dummy("Practice Dummy", new Vector3(-6f, 0f, 0f), false, wood);
            Dummy("Shelled Dummy (L cracks the shell)", new Vector3(-3f, 0f, 0f), true, wood);
            Label(new Vector3(-6f, 2.4f, 0f), "Practice dummy", Hud.Mint);
            Label(new Vector3(-3f, 2.6f, 0f), "Shell: only L cracks it", Hud.Gold);

            // ---- Mobs ----
            MossSlime slime = BuildMossSlime(new Vector3(2.5f, 0f, 0f));
            SpitFrog frog = BuildSpitFrog(new Vector3(8.5f, 2.2f, 0f));
            Label(new Vector3(8.5f, 4.4f, 0f), "Spit-Frog: hit its bubble back with J!", Hud.Coral);

            // ---- Side quest entrance: a mossy boulder (K or L) hides the doorway to the Sunken Dojo ----
            // (Stands in for the Glimmermarsh 2.5D level until that exists.)
            Material shrineStone = Mat("Dojo_Stone", new Color(0.3f, 0.33f, 0.3f), 0.15f);
            var shrineDoor = Empty("Mossy Shrine Doorway", null, new Vector3(12f, 0f, 0f));
            Box2D(shrineDoor, new Vector2(0f, 1.5f), new Vector2(1.6f, 3f), true);
            Add<Door2D>(shrineDoor, so =>
            {
                Prop(so, "targetScene").stringValue = SunkenDojoBuilder.SceneName;
                Prop(so, "targetSpawn").stringValue = "dojo-entrance";
                Prop(so, "prompt").stringValue = "[E] Enter the mossy shrine";
            });
            var shrineArch = Empty("Shrine Arch (visual)", null, new Vector3(12f, 0f, 0.6f));
            SunkenDojoBuilder.Arch(shrineArch.transform, shrineStone, Glow("Dojo_Rune", new Color(0.4f, 2.2f, 1.8f)));
            Smash("Mossy Boulder (secret)", new Vector3(12f, 0f, -0.2f), 2.2f, 2.8f, moss, Glow("Test_MossCrack", new Color(0.6f, 2.4f, 1.2f)), 3,
                  new[] { shrineDoor }, "A hidden shrine behind the boulder! Press E to go in.", blocksPath: false, saveId: "test:dojo-boulder");
            var dojoReturn = Empty("Spawn: dojo-return", null, new Vector3(12f, 0.05f, 0f));
            Add<SpawnPoint2D>(dojoReturn, so => Prop(so, "id").stringValue = "dojo-return");

            // ---- 2: bouncy mushroom up to a ledge, with a secret crystal stash; a cracked wall below ----
            Pip(14f, "A bouncy mushroom! Jump on it to reach that ledge.");
            Mushroom(new Vector3(17f, 0f, 0f), moss);
            var ledge = ArenaKit.OneWay(t, "High Ledge", new Vector3(23f, 6f, 0f), 8f);
            Prim(PrimitiveType.Cube, "Ledge Rock", ledge.transform, new Vector3(0f, -0.5f, 0.3f), new Vector3(8f, 1f, 3f), mud);
            Prim(PrimitiveType.Cube, "Ledge Moss", ledge.transform, new Vector3(0f, -0.04f, 0.3f), new Vector3(8.05f, 0.1f, 3.05f), moss);
            // A rock roof over the alcove so the crystal really seals it (you can't hop over).
            var roof = Empty("Alcove Roof", t, new Vector3(25.5f, 10.3f, 0f));
            roof.layer = groundLayer;
            Box2D(roof, Vector2.zero, new Vector2(3.4f, 3.4f));
            Prim(PrimitiveType.Cube, "Roof Rock", roof.transform, new Vector3(0f, 0f, 0.3f), new Vector3(3.4f, 3.4f, 3f), mud);
            var stash = Empty("Secret Stash", null, Vector3.zero);
            for (int i = 0; i < 4; i++) Coin(stash.transform, new Vector3(25.3f + i * 0.55f, 6.8f + (i % 2) * 0.4f, 0f));
            Material crystal = Glow("Test_Crystal", new Color(0.8f, 1.4f, 2.6f));
            Smash("Glowing Crystal (secret)", new Vector3(24.4f, 6f, 0f), 1f, 2.6f, crystal, crystal, 2,
                  new[] { stash }, "A secret stash! Combat moves open hidden spots.");
            Pip(26.5f, "That wall's cracked. Blast it with K or smash it with L!", 1.5f, 3f);
            Material rock = Mat("Test_CrackedRock", new Color(0.36f, 0.33f, 0.36f), 0.15f);
            Smash("Cracked Wall", new Vector3(29f, 0f, 0f), 1.6f, 12f, rock, Glow("Test_WallCrack", new Color(2.6f, 1.5f, 0.4f)), 4,
                  null, "Boom! The way's open.");
            Label(new Vector3(29f, 4.6f, -1.2f), "Cracked: K or L", Hud.Gold);

            // ---- 3: ambush gate (2 mobs, brambles drop on both sides) ----
            Material bramble = Mat("Test_Bramble", new Color(0.12f, 0.22f, 0.1f), 0.1f);
            Material thorn = Glow("Test_Thorn", new Color(2.4f, 0.6f, 1.6f));
            AmbushGate ambush = Gate<AmbushGate>("Ambush Gate", 41f, 2f, new[] { -8.5f, 8.5f },
                new Mob[] { BuildSpitFrog(new Vector3(36f, 0f, 0f)), BuildMossSlime(new Vector3(46f, 0f, 0f)) },
                bramble, thorn, puff, so => { });

            // ---- 4: the Star-Seed, and an exit challenger on the way back ----
            var goalGo = Empty("Star-Seed (goal)", null, new Vector3(60f, 0f, 0f));
            Box2D(goalGo, new Vector2(0f, 1.5f), new Vector2(1.4f, 3f), true);
            var seed = Empty("Seed", goalGo.transform, new Vector3(0f, 1.6f, 0f));
            NoShadow(Prim(PrimitiveType.Sphere, "Seed Core", seed.transform, Vector3.zero, new Vector3(0.7f, 0.9f, 0.7f), Glow("Test_StarSeed", new Color(2.8f, 2.2f, 0.7f))));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Seed Ring", seed.transform, Vector3.zero, new Vector3(1.4f, 0.02f, 1.4f), Glow("Test_SeedRing", new Color(0.8f, 2.4f, 1.4f))), 70f, 0f, 0f));
            CreateLight("Seed Light", goalGo.transform, new Vector3(0f, 1.6f, -1f), LightType.Point, new Color(1f, 0.85f, 0.4f), 3f, 6f);
            goal = Add<LevelGoal>(goalGo, so => Ref(so, "visual", seed.transform));

            MossSlime brute = BuildMossSlime(new Vector3(52f, 0f, 0f), 8, 1.7f, "Bramble Brute (challenger)");
            Gate<ExitChallenger>("Exit Challenger", 55f, 2f, new[] { -4.5f }, new Mob[] { brute }, bramble, thorn, puff, so =>
            {
                Prop(so, "startArmed").boolValue = false;
                Ref(so, "goal", goal);
                Prop(so, "challengerName").stringValue = "The Bramble Brute won't let you leave!";
                Prop(so, "pipOnStart").stringValue = "Whoa, big one! Hit it with everything!";
                Prop(so, "pipOnClear").stringValue = "Phew. Now, to the ship!";
                Prop(so, "objective").stringValue = "Beat the challenger";
            });

            var exit = Add<LevelExit>(exitGo, so => Ref(so, "goal", goal));

            // ---- Camera, look, manager ----
            ArenaKit.Camera(player.transform, sky);
            var cam = Object.FindFirstObjectByType<ArenaCamera>();
            Set(cam, so =>
            {
                Prop(so, "sideScroll").boolValue = true;
                Prop(so, "minX").floatValue = LeftX + 13.3f;    // Half the view width (16:9) inside the walls.
                Prop(so, "maxX").floatValue = RightX - 13.3f;
            });
            GlobalVolume("Volume_TestRoom", new Look { Bloom = 0.8f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 8f, PostExposure = 0.15f, Vignette = 0.3f });
            var manager = new GameObject("Test Room");
            Add<TestRoom>(manager, so =>
            {
                Ref(so, "player", player);
                Refs(so, "mobs", new Object[] { frog, slime });
                Ref(so, "goal", goal);
                Ref(so, "exit", exit);
            });

            ArenaKit.Save(scene, ScenePath);
        }

        // =====================================================================
        // Shared mob body
        // =====================================================================

        internal struct Body
        {
            public GameObject Root;
            public Transform Visual;
            public BoxCollider2D Hurt;
            public Hurtbox Hurtbox;
            public Hitbox Contact;
            public GameObject Stars;
        }

        internal static Body MobBody(string name, Vector3 position, int hp, Vector2 hurtOffset, Vector2 hurtSize, bool contactDamage,
                                    bool armored = false)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            Add<Health>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "maxHealth").intValue = hp;
                Prop(so, "invulnerableSeconds").floatValue = 0.1f;   // Short, so M1 combos can land every hit.
            });
            var hurt = Box2D(go, hurtOffset, hurtSize, true);
            var hurtbox = Add<Hurtbox>(go, so =>
            {
                Prop(so, "armored").boolValue = armored;
                Prop(so, "breakableByHeavy").boolValue = armored;
            });
            var visual = Empty("Visual", go.transform, Vector3.zero, 240f);

            Hitbox contact = null;
            if (contactDamage)
            {
                var c = Empty("Contact Damage", go.transform, Vector3.zero);
                Box2D(c, hurtOffset, hurtSize * 0.85f, true);
                contact = Add<Hitbox>(c, so =>
                {
                    Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                    Prop(so, "damage").intValue = 1;
                    Prop(so, "knockback").floatValue = 7f;
                    Prop(so, "continuous").boolValue = true;
                });
            }

            var stars = Empty("Dizzy Stars", go.transform, new Vector3(0f, hurtOffset.y + hurtSize.y / 2f + 0.35f, 0f));
            Add<FloatBob>(stars, so => { Prop(so, "spinDegreesPerSecond").floatValue = 240f; Prop(so, "height").floatValue = 0.05f; Prop(so, "speed").floatValue = 6f; });
            Material star = Glow("FX_DizzyStar", new Color(2.6f, 2.1f, 0.6f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                NoShadow(Prim(PrimitiveType.Sphere, "Star", stars.transform, new Vector3(Mathf.Cos(a) * 0.45f, 0f, Mathf.Sin(a) * 0.45f), Vector3.one * 0.16f, star));
            }

            return new Body { Root = go, Visual = visual.transform, Hurt = hurt, Hurtbox = hurtbox, Contact = contact, Stars = stars };
        }

        internal static void SetMobParts(UnityEditor.SerializedObject so, Body body, float halfWidth)
        {
            Ref(so, "visual", body.Visual);
            if (body.Contact != null) Ref(so, "contactHitbox", body.Contact);
            Ref(so, "hurtCollider", body.Hurt);
            Ref(so, "dizzyStars", body.Stars);
            Prop(so, "halfWidth").floatValue = halfWidth;
        }

        // =====================================================================
        // Mobs
        // =====================================================================

        public static SpitFrog BuildSpitFrog(Vector3 position)
        {
            Body body = MobBody("Spit-Frog", position, 3, new Vector2(0f, 0.5f), new Vector2(1f, 1f), true);
            Models.BuildAlien(Models.Species.Frog, body.Visual, Vector3.zero, 0f, 1.35f, "Frog Model");
            var mouth = Empty("Mouth", body.Root.transform, new Vector3(0f, 0.7f, 0f));

            GameObject pop = ArenaKit.Pop("SpitFrogPop", new Color(0.6f, 2.6f, 1.6f), 12);
            Projectile bubble = ArenaKit.Shot("SpitFrogBubble", 0.3f, 3f, true, Glow("FX_SpitFrogBubble", new Color(0.5f, 2.4f, 1.4f)),
                                              Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);

            var frog = Add<SpitFrog>(body.Root, so =>
            {
                SetMobParts(so, body, 0.5f);
                Ref(so, "bubblePrefab", bubble);
                Ref(so, "mouth", mouth.transform);
            });
            ArenaKit.FinishBoss(body.Root);   // Hit flash + Enemy layer.
            return frog;
        }

        /// <param name="size">1 = normal. The exit challenger is a big one.</param>
        public static MossSlime BuildMossSlime(Vector3 position, int hp = 3, float size = 1f, string name = "Moss Slime")
        {
            Body body = MobBody(name, position, hp, new Vector2(0f, 0.4f) * size, new Vector2(1.1f, 0.8f) * size, true);
            body.Visual.localScale = Vector3.one * size;
            if (body.Stars != null) body.Stars.transform.localScale = Vector3.one * size;
            Material gel = Clear("Test_SlimeGel", new Color(0.35f, 0.75f, 0.35f, 0.8f), 0.9f, new Color(0.05f, 0.25f, 0.08f));
            Material mossTuft = Mat("Test_SlimeMoss", new Color(0.18f, 0.4f, 0.15f), 0.1f);
            Material eye = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Prim(PrimitiveType.Sphere, "Gel", body.Visual, new Vector3(0f, 0.38f, 0f), new Vector3(1.2f, 0.78f, 1f), gel);
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Sphere, "Moss Tuft", body.Visual, new Vector3(-0.3f + i * 0.2f, 0.72f, -0.1f + (i % 2) * 0.15f), new Vector3(0.28f, 0.16f, 0.28f), mossTuft);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Sphere, "Eye", body.Visual, new Vector3(0.18f * s, 0.5f, 0.42f), new Vector3(0.13f, 0.18f, 0.08f), eye);

            var slime = Add<MossSlime>(body.Root, so => SetMobParts(so, body, 0.6f * size));
            ArenaKit.FinishBoss(body.Root);
            return slime;
        }

        internal static TrainingDummy Dummy(string name, Vector3 position, bool shelled, Material wood)
        {
            Body body = MobBody(name, position, 6, new Vector2(0f, 0.9f), new Vector2(0.9f, 1.8f), false, shelled);
            Material sack = Mat("Test_DummySack", new Color(0.8f, 0.7f, 0.5f), 0.1f);
            Material target = Mat("Test_DummyTarget", new Color(0.85f, 0.3f, 0.25f), 0.3f);
            Prim(PrimitiveType.Cylinder, "Post", body.Visual, new Vector3(0f, 0.5f, 0f), new Vector3(0.18f, 0.5f, 0.18f), wood);
            Prim(PrimitiveType.Capsule, "Sack", body.Visual, new Vector3(0f, 1.25f, 0f), new Vector3(0.75f, 0.6f, 0.6f), sack);
            Prim(PrimitiveType.Sphere, "Head", body.Visual, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.45f, sack);
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Target", body.Visual, new Vector3(0f, 1.3f, 0.32f), new Vector3(0.45f, 0.02f, 0.45f), target), 90f, 0f, 0f));

            GameObject shell = null;
            if (shelled)
            {
                Material stone = Mat("Test_Shell", new Color(0.4f, 0.38f, 0.42f), 0.2f);
                Material crack = Glow("Test_ShellCrack", new Color(2.6f, 1.6f, 0.4f));
                shell = Empty("Shell", body.Visual, Vector3.zero);
                Prim(PrimitiveType.Sphere, "Shell", shell.transform, new Vector3(0f, 1.2f, 0f), new Vector3(1.1f, 1.7f, 1.05f), stone);
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Crack", shell.transform, new Vector3(0.1f, 1.3f, 0.53f), new Vector3(0.05f, 0.7f, 0.02f), crack), 0f, 0f, 20f));
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Crack", shell.transform, new Vector3(-0.12f, 1.0f, 0.53f), new Vector3(0.05f, 0.5f, 0.02f), crack), 0f, 0f, -25f));
            }

            var dummy = Add<TrainingDummy>(body.Root, so =>
            {
                SetMobParts(so, body, 0.45f);
                Ref(so, "hurtbox", body.Hurtbox);
                if (shell != null) Ref(so, "shell", shell);
                Prop(so, "knockbackTaken").floatValue = 0f;   // Planted in the ground.
                Prop(so, "wakeRange").floatValue = 0f;
            });
            ArenaKit.FinishBoss(body.Root);
            return dummy;
        }

        // =====================================================================
        // Level pieces (reusable: the planet rooms will use the same helpers)
        // =====================================================================

        internal static void Set(Component c, System.Action<UnityEditor.SerializedObject> setup)
        {
            var so = new UnityEditor.SerializedObject(c);
            setup(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A PIP one-liner zone: a tall thin box at x (or a band from y0 up 'height').</summary>
        internal static PipZone Pip(float x, string line, float y = 6f, float height = 12f)
        {
            var go = Empty("PIP: " + line, null, new Vector3(x, y, 0f));
            Box2D(go, Vector2.zero, new Vector2(1f, height), true);
            return Add<PipZone>(go, so => Prop(so, "line").stringValue = line);
        }

        private static BouncyMushroom Mushroom(Vector3 position, Material stemMat)
        {
            var go = Empty("Bouncy Mushroom", null, position);
            Box2D(go, new Vector2(0f, 1.1f), new Vector2(2.2f, 1.4f), true);
            NoShadow(Prim(PrimitiveType.Cylinder, "Stem", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.6f), stemMat));
            var cap = Empty("Cap", go.transform, new Vector3(0f, 1.2f, 0f));
            Prim(PrimitiveType.Sphere, "Cap", cap.transform, Vector3.zero, new Vector3(2.6f, 1.1f, 2.6f), Glow("Test_BounceCap", new Color(2.6f, 0.7f, 1.8f)));
            for (int i = 0; i < 3; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Spot", cap.transform, new Vector3(-0.6f + i * 0.6f, 0.4f, -0.7f), Vector3.one * 0.3f, Mat("Test_CapSpot", new Color(1f, 0.95f, 0.9f), 0.3f)));
            Label(position + new Vector3(0f, 2.8f, 0f), "Bouncy mushroom", Hud.Lavender);
            return Add<BouncyMushroom>(go, so =>
            {
                Ref(so, "cap", cap.transform);
                Prop(so, "launchSpeed").floatValue = 24f;   // About 7 units up (a jump is 3.4).
            });
        }

        internal static void Coin(Transform parent, Vector3 position, string id = null)
        {
            var go = Empty("Coin", parent, position);
            Box2D(go, Vector2.zero, new Vector2(0.7f, 0.7f), true);
            var v = Empty("Visual", go.transform, Vector3.zero);
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Coin", v.transform, Vector3.zero, new Vector3(0.45f, 0.04f, 0.45f), Glow("Test_Coin", new Color(2.6f, 2f, 0.5f))), 90f, 0f, 0f));
            Add<Coin2D>(go, so => { Ref(so, "visual", v.transform); if (id != null) Prop(so, "id").stringValue = id; });
        }

        /// <summary>
        /// A cracked wall / crystal: blocks the way until K shots or the L heavy break it (J clanks off).
        /// 'position' is its bottom center.
        /// </summary>
        internal static Smashable Smash(string name, Vector3 position, float width, float height, Material body, Material crack, int hp,
                                       GameObject[] reveal, string pip, bool blocksPath = true, string saveId = null)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            Add<Health>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "maxHealth").intValue = hp;
                Prop(so, "invulnerableSeconds").floatValue = 0.1f;
            });
            // The hurtbox is a bit bigger than the solid part, so shots touch it before they pop on the wall.
            Box2D(go, new Vector2(0f, height / 2f), new Vector2(width + 0.9f, height), true);
            var hurtbox = Add<Hurtbox>(go, so => Prop(so, "onlyHeavyOrShots").boolValue = true);
            var visual = Empty("Visual", go.transform, Vector3.zero);
            Prim(PrimitiveType.Cube, "Block", visual.transform, new Vector3(0f, height / 2f, 0f), new Vector3(width, height, 2.2f), body);
            for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(height / 2.5f)); i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Crack", visual.transform, new Vector3(0.1f * (i % 2 == 0 ? 1 : -1), 0.8f + i * 2.4f, -1.12f),
                                   new Vector3(0.07f, 1.1f, 0.02f), crack), 0f, 0f, i % 2 == 0 ? 22f : -18f));
            go.AddComponent<HitFlash>();
            SetLayerRecursive(go, Layer("Enemy"));

            BoxCollider2D solidBox = null;
            if (blocksPath)   // Off for things in the background (a boulder in front of a doorway).
            {
                var solid = Empty("Solid", go.transform, Vector3.zero);
                solid.layer = Layer("Ground");
                solidBox = Box2D(solid, new Vector2(0f, height / 2f), new Vector2(width, height));
            }

            return Add<Smashable>(go, so =>
            {
                if (solidBox != null) Ref(so, "solid", solidBox);
                Ref(so, "visual", visual.transform);
                Ref(so, "chunkMaterial", body);
                if (reveal != null) Refs(so, "reveal", reveal);
                Prop(so, "pipOnBreak").stringValue = pip ?? "";
                if (saveId != null) Prop(so, "saveId").stringValue = saveId;
            });
        }

        /// <summary>
        /// An ambush (or exit challenger): a trigger box at x, bramble barriers at the given x offsets that
        /// shoot up when it springs, and the mobs it releases.
        /// </summary>
        internal static T Gate<T>(string name, float x, float zoneWidth, float[] barrierOffsets, Mob[] mobs,
                                 Material bramble, Material thorn, Material puff, System.Action<UnityEditor.SerializedObject> extra) where T : AmbushGate
        {
            var go = Empty(name, null, new Vector3(x, 0f, 0f));
            Box2D(go, new Vector2(0f, 4f), new Vector2(zoneWidth, 8f), true);
            var barriers = new Object[barrierOffsets.Length];
            for (int i = 0; i < barrierOffsets.Length; i++)
            {
                var b = Empty("Barrier", go.transform, new Vector3(barrierOffsets[i], 0f, 0f));
                b.layer = Layer("Ground");
                Box2D(b, new Vector2(0f, 7f), new Vector2(1f, 14f));
                for (int k = 0; k < 7; k++)
                {
                    float y = 0.8f + k * 1.6f;
                    Rot(Prim(PrimitiveType.Cube, "Vine", b.transform, new Vector3(((k % 2) - 0.5f) * 0.2f, y, 0f), new Vector3(0.9f, 1.8f, 0.9f), bramble), 0f, 25f * k, (k % 2 == 0 ? 8f : -8f));
                    NoShadow(Prim(PrimitiveType.Sphere, "Thorn", b.transform, new Vector3((k % 2 == 0 ? 0.5f : -0.5f), y + 0.4f, -0.5f), Vector3.one * 0.22f, thorn));
                }
                barriers[i] = b;
            }
            return Add<T>(go, so =>
            {
                Refs(so, "mobs", mobs);
                Refs(so, "barriers", barriers);
                Prop(so, "cameraX").floatValue = x;
                Ref(so, "puffMaterial", puff);
                extra(so);
            });
        }

        internal static void Label(Vector3 position, string text, Color color)
        {
            var go = Empty("Label: " + text, null, position);
            Add<WorldLabel>(go, so =>
            {
                Prop(so, "text").stringValue = text;
                Prop(so, "color").colorValue = color;
                Prop(so, "maxDistance").floatValue = 40f;
            });
        }
    }
}
