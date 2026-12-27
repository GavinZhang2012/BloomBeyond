using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.Level;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Side quest "The Sunken Dojo" (Glimmermarsh): a hidden mossy shrine.
    ///   x -20      doorway back out (to wherever you came from: Glimmermarsh's Fen Isle, or the dev test course)
    ///   x -15.5    the Old Bullfrog Hermit (gives the quest)
    ///   x -13.5    where you respawn after a loss (outside the gate)
    ///   x -8.5     the arena gate: brambles rise at x -11 and x 12
    ///   x -7/0.5/8 the three sunken lily-pad spots the Mire Phantom moves between
    /// Menu: Bloom Beyond > Open Side Quest: Sunken Dojo.
    /// </summary>
    internal static class SunkenDojoBuilder
    {
        public const string ScenePath = Root + "/Scenes/SideQuests/SideQuest_SunkenDojo.unity";
        public const string SceneName = "SideQuest_SunkenDojo";
        private const float LeftX = -22f, RightX = 13f;
        private static readonly float[] SpotX = { -7f, 0.5f, 8f };

        public static void Build()
        {
            EnsureFolder(Root + "/Scenes/SideQuests");
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.03f, 0.05f, 0.08f);
            ArenaKit.Lighting(sky, new Color(0.3f, 0.4f, 0.55f), new Color(0.15f, 0.22f, 0.3f), new Color(0.04f, 0.06f, 0.08f),
                              new Color(0.6f, 0.75f, 1f), 0.7f, new Vector3(45f, -30f, 0f), 30f, 90f);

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
            Material mud = Mat("Dojo_Mud", new Color(0.1f, 0.13f, 0.11f), 0.4f);
            Material moss = Mat("Dojo_Moss", new Color(0.16f, 0.32f, 0.2f), 0.2f);
            Material stone = Mat("Dojo_Stone", new Color(0.3f, 0.33f, 0.3f), 0.15f);
            Material rune = Glow("Dojo_Rune", new Color(0.4f, 2.2f, 1.8f));
            Material pad = Mat("Test_LilyPad", new Color(0.25f, 0.6f, 0.3f), 0.45f);
            Prim(PrimitiveType.Cube, "Mud", t, new Vector3(mid, -1.5f, 0.5f), new Vector3(length + 4f, 3f, 5f), mud);
            Prim(PrimitiveType.Cube, "Moss Top", t, new Vector3(mid, -0.08f, 0.5f), new Vector3(length + 4f, 0.16f, 5.05f), moss);
            // The sunken arena floor: shallow glowing water with three lily pads.
            NoShadow(Prim(PrimitiveType.Cube, "Arena Water", t, new Vector3(0.5f, 0.02f, 0.5f), new Vector3(22f, 0.04f, 4.6f), Clear("Dojo_Water", new Color(0.1f, 0.35f, 0.4f, 0.6f), 0.95f, new Color(0.02f, 0.12f, 0.14f))));
            foreach (float x in SpotX)
                NoShadow(Prim(PrimitiveType.Cylinder, "Lily Pad Spot", t, new Vector3(x, 0.06f, 0.4f), new Vector3(2.6f, 0.03f, 2f), pad));

            // ---- Backdrop: shrine pillars with runes, mist, a pale moon ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 63, new Color(0.5f, 0.9f, 1f), -8f, 8, 0.14f);   // Sunlight filtering down through the water.
            NoShadow(Prim(PrimitiveType.Cube, "Back Water", b, new Vector3(0f, -0.4f, 25f), new Vector3(120f, 0.1f, 40f), Water("Dojo_DeepWater", new Color(0.03f, 0.09f, 0.13f), new Color(0.1f, 0.26f, 0.34f), new Color(0.35f, 1.0f, 1.2f), 0.4f)));
            for (int i = 0; i < 8; i++)
            {
                float x = LeftX + 2f + i * 4.6f;
                float h = 5f + (i % 3) * 1.5f;
                NoShadow(Prim(PrimitiveType.Cylinder, "Shrine Pillar", b, new Vector3(x, h / 2f, 5f), new Vector3(0.9f, h / 2f, 0.9f), stone));
                NoShadow(Prim(PrimitiveType.Cube, "Rune", b, new Vector3(x, h * 0.6f, 4.5f), new Vector3(0.35f, 0.6f, 0.05f), rune));
                NoShadow(Prim(PrimitiveType.Sphere, "Moss Cap", b, new Vector3(x, h, 5f), new Vector3(1.4f, 0.5f, 1.4f), moss));
            }
            Particles("Swamp Spores", b, new Vector3(mid, 3f, 1.5f), ParticleGlow("FX_Spore", new Color(0.6f, 2.4f, 1.6f)), new Vector3(length, 5f, 3f), 10f, 7f, 0.12f, 0.3f, true);
            CreateLight("Rune Glow", b, new Vector3(-12f, 3f, -3f), LightType.Point, new Color(0.4f, 1f, 0.9f), 2f, 16f);
            CreateLight("Arena Glow", b, new Vector3(0.5f, 4f, -3f), LightType.Point, new Color(0.6f, 0.5f, 1f), 2.5f, 18f);

            // ---- Player, the way out, spawn points ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-18.5f, 0.05f, 0f));
            var door = Empty("Doorway (back out)", null, new Vector3(-20.3f, 0f, 0f));
            Box2D(door, new Vector2(0f, 1.5f), new Vector2(1.6f, 3f), true);
            Arch(door.transform, stone, rune);
            Add<Door2D>(door, so =>
            {
                Prop(so, "targetScene").stringValue = "";   // Back where you came from.
                Prop(so, "targetSpawn").stringValue = "dojo-return";
                Prop(so, "prompt").stringValue = "[E] Leave the shrine";
            });
            var spawn = Empty("Spawn: dojo-entrance", null, new Vector3(-18.5f, 0.05f, 0f));
            Add<SpawnPoint2D>(spawn, so => Prop(so, "id").stringValue = "dojo-entrance");
            var respawn = Empty("Respawn (outside the gate)", null, new Vector3(-13.5f, 0.05f, 0f));
            TestRoomBuilder.Pip(-19f, "A hidden shrine... and someone lives here!", 1.5f, 3f);

            // ---- The Old Bullfrog Hermit ----
            QuestNpc2D hermit = Hermit(new Vector3(-15.5f, 0f, 0f));

            // ---- The Mire Phantom and its two shadow clones ----
            GameObject pop = ArenaKit.Pop("PhantomPop", new Color(1.2f, 0.6f, 2.6f), 24, 5f, 0.3f);
            Projectile bubble = ArenaKit.Shot("PhantomBubble", 0.38f, 3f, true, Glow("FX_PhantomBubble", new Color(0.8f, 0.6f, 2.8f)),
                                              Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            var spots = new Object[SpotX.Length];
            for (int i = 0; i < SpotX.Length; i++) spots[i] = Empty("Phantom Spot " + i, t, new Vector3(SpotX[i], 0f, 0f)).transform;

            var clones = new Object[2];
            for (int i = 0; i < 2; i++) clones[i] = Phantom(false, "Shadow Clone " + (i + 1), new Vector3(SpotX[i == 0 ? 0 : 2], 0f, 0f), bubble, pop).GetComponent<PhantomClone>();
            MirePhantom phantom = Phantom(true, "Mire Phantom", new Vector3(SpotX[1], 0f, 0f), bubble, pop).GetComponent<MirePhantom>();
            TestRoomBuilder.Set(phantom, so =>
            {
                Refs(so, "spots", spots);
                Refs(so, "clones", clones);
            });

            // ---- Rewards (switched on by the room the first time you win) ----
            var coins = Empty("Reward Coins", null, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-70f, 70f, i / 7f) * Mathf.Deg2Rad;
                TestRoomBuilder.Coin(coins.transform, new Vector3(0.5f + Mathf.Sin(a) * 3.2f, 0.8f + Mathf.Cos(a) * 1.6f, 0f), $"{SideQuests.SunkenDojo}:coin:{i}");
            }
            coins.SetActive(false);
            var orbGo = Empty("Twin-Petal Charge Orb", null, new Vector3(0.5f, 2f, 0f));
            Box2D(orbGo, Vector2.zero, new Vector2(0.9f, 0.9f), true);
            var orbVis = Empty("Visual", orbGo.transform, Vector3.zero);
            Material petal = Glow("FX_TwinPetal", new Color(2.8f, 1.4f, 2.2f));
            NoShadow(Prim(PrimitiveType.Sphere, "Core", orbVis.transform, Vector3.zero, Vector3.one * 0.5f, Glow("FX_TwinPetalCore", new Color(3f, 2.6f, 1.2f))));
            for (int i = 0; i < 2; i++)
                NoShadow(Rot(Prim(PrimitiveType.Sphere, "Petal", orbVis.transform, new Vector3(i == 0 ? -0.35f : 0.35f, 0f, 0f), new Vector3(0.55f, 0.22f, 0.22f), petal), 0f, 0f, i == 0 ? 30f : -30f));
            CreateLight("Orb Light", orbGo.transform, new Vector3(0f, 0f, -0.8f), LightType.Point, new Color(1f, 0.6f, 0.9f), 2.5f, 5f);
            var orb = Add<UpgradeOrb>(orbGo, so =>
            {
                Prop(so, "upgrade").enumValueIndex = (int)Upgrade.TwinPetalCharge;
                Ref(so, "visual", orbVis.transform);
            });
            orbGo.SetActive(false);

            // ---- The arena gate (brambles at x -11 and x 12) ----
            Material bramble = Mat("Test_Bramble", new Color(0.12f, 0.22f, 0.1f), 0.1f);
            Material thorn = Glow("Test_Thorn", new Color(2.4f, 0.6f, 1.6f));
            Material puff = Glow("FX_Puff", new Color(1.4f, 1.8f, 1.6f));
            BossArenaGate gate = TestRoomBuilder.Gate<BossArenaGate>("Sunken Arena Gate", -8.5f, 2f, new[] { -2.5f, 20.5f }, new Mob[0], bramble, thorn, puff, so =>
            {
                Ref(so, "boss", phantom);
                Prop(so, "startArmed").boolValue = false;
                Prop(so, "cameraX").floatValue = 0.5f;
                Prop(so, "bannerTitle").stringValue = "SIDE-QUEST BOSS";
                Prop(so, "pipOnStart").stringValue = "Cyan glow: a bubble's coming. Red glow: it's going to lunge!";
                Prop(so, "pipOnClear").stringValue = "You beat the Mire Phantom! Incredible!";
                Prop(so, "objective").stringValue = "Defeat the Mire Phantom";
                Prop(so, "pipWhenDisarmed").stringValue = "The water's eerily still... maybe that old frog knows something.";
            });
            TestRoomBuilder.Label(new Vector3(-8.5f, 4.2f, 0f), "The Sunken Arena", Hud.Lavender);

            // ---- Camera, look, room manager ----
            ArenaKit.Camera(player.transform, sky);
            TestRoomBuilder.Set(Object.FindFirstObjectByType<ArenaCamera>(), so =>
            {
                Prop(so, "sideScroll").boolValue = true;
                Prop(so, "minX").floatValue = LeftX + 13.3f;
                Prop(so, "maxX").floatValue = RightX - 13.3f;
            });
            GlobalVolume("Volume_SunkenDojo", new Look { Bloom = 0.9f, BloomThreshold = 0.9f, Saturation = 5f, Contrast = 10f, PostExposure = 0.1f, Vignette = 0.35f });
            var manager = new GameObject("Side Quest Room");
            Add<SideQuestRoom>(manager, so =>
            {
                Prop(so, "questId").stringValue = SideQuests.SunkenDojo;
                Ref(so, "player", player);
                Ref(so, "giver", hermit);
                Ref(so, "gate", gate);
                Ref(so, "respawn", respawn.transform);
                Ref(so, "rewardCoins", coins);
                Ref(so, "rewardOrb", orb);
                Ref(so, "puffMaterial", puff);
            });

            ArenaKit.Save(scene, ScenePath);
        }

        // =====================================================================

        /// <summary>A stone doorway (visual only).</summary>
        internal static void Arch(Transform parent, Material stone, Material glow)
        {
            NoShadow(Prim(PrimitiveType.Cube, "Arch Left", parent, new Vector3(-0.9f, 1.5f, 1f), new Vector3(0.4f, 3f, 0.6f), stone));
            NoShadow(Prim(PrimitiveType.Cube, "Arch Right", parent, new Vector3(0.9f, 1.5f, 1f), new Vector3(0.4f, 3f, 0.6f), stone));
            NoShadow(Prim(PrimitiveType.Cube, "Arch Top", parent, new Vector3(0f, 3.1f, 1f), new Vector3(2.4f, 0.4f, 0.6f), stone));
            NoShadow(Prim(PrimitiveType.Cube, "Doorway Dark", parent, new Vector3(0f, 1.45f, 1.3f), new Vector3(1.4f, 2.9f, 0.05f), Mat("Dojo_DoorDark", new Color(0.02f, 0.03f, 0.04f), 0.1f)));
            NoShadow(Prim(PrimitiveType.Cube, "Rune", parent, new Vector3(0f, 3.1f, 0.65f), new Vector3(0.5f, 0.2f, 0.05f), glow));
        }

        private static QuestNpc2D Hermit(Vector3 position)
        {
            var go = Empty("Old Bullfrog Hermit", null, position);
            Box2D(go, new Vector2(0f, 1.5f), new Vector2(3f, 3f), true);
            var visual = Empty("Visual", go.transform, Vector3.zero, 120f);
            Models.BuildAlien(Models.Species.Frog, visual.transform, Vector3.zero, 0f, 1.6f, "Hermit Model");
            Material straw = Mat("Dojo_Straw", new Color(0.75f, 0.62f, 0.35f), 0.1f);
            NoShadow(Prim(PrimitiveType.Cylinder, "Hat Brim", visual.transform, new Vector3(0f, 1.2f, 0f), new Vector3(1.5f, 0.04f, 1.5f), straw));
            NoShadow(Prim(PrimitiveType.Sphere, "Hat Top", visual.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.7f, 0.4f, 0.7f), straw));
            NoShadow(Prim(PrimitiveType.Cylinder, "Walking Stick", visual.transform, new Vector3(0.55f, 0.8f, 0.2f), new Vector3(0.08f, 0.85f, 0.08f), Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f)));

            var exclaim = Empty("!", go.transform, new Vector3(0f, 3.1f, 0f));
            Material gold = Glow("FX_Exclaim", new Color(2.8f, 2.2f, 0.5f));
            NoShadow(Prim(PrimitiveType.Cube, "Bar", exclaim.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.16f, 0.5f, 0.16f), gold));
            NoShadow(Prim(PrimitiveType.Sphere, "Dot", exclaim.transform, new Vector3(0f, -0.15f, 0f), Vector3.one * 0.17f, gold));
            Add<FloatBob>(exclaim, so => { Prop(so, "height").floatValue = 0.12f; Prop(so, "speed").floatValue = 3f; });
            TestRoomBuilder.Label(position + new Vector3(0f, 3.9f, 0f), "Old Bullfrog Hermit", Hud.Mint);

            // He never mentions Corvus: this quest can be done before or after the reveal.
            return Add<QuestNpc2D>(go, so =>
            {
                Prop(so, "questId").stringValue = SideQuests.SunkenDojo;
                Prop(so, "speaker").stringValue = "Old Bullfrog Hermit";
                Strings(so, "intro", new[]
                {
                    "Hrrm? A visitor in my old dojo... Few find the way past that mossy stone.",
                    "Long ago a swamp spirit trained here. When the Hollow Core cracked, its shadow went sour: the Mire Phantom.",
                    "It splits into shadows and spits bubbles faster than a tadpole blinks. Calm it in the sunken arena, and its gift is yours.",
                });
                Strings(so, "reminder", new[]
                {
                    "The arena is just past me. Watch its glow, little sprout: cyan for bubbles, red for a lunge.",
                    "And the real one always casts a shadow. Shadows of shadows don't.",
                });
                Strings(so, "thanks", new[]
                {
                    "You calmed the old spirit! The water sings again. Hrrrm, hrrm!",
                    "Its gift, the Twin-Petal Charge, is yours. Your bloom will gather faster now.",
                });
                Strings(so, "after", new[] { "The arena's always open if you want to spar with the spirit again. Hrrm." });
                Ref(so, "visual", visual.transform);
                Ref(so, "exclaim", exclaim);
            });
        }

        private static void Strings(UnityEditor.SerializedObject so, string prop, string[] values)
        {
            var p = Prop(so, prop);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        /// <summary>The real phantom (real = true) or a shadow clone: same shape and moves, different look.</summary>
        private static GameObject Phantom(bool real, string name, Vector3 position, Projectile bubble, GameObject pop)
        {
            var body = ArenaKit.Boss(name, position, real ? 40 : 1, real ? 0.15f : 0f, new Vector2(0f, 1.2f), new Vector2(1.4f, 2.1f),
                                     new Vector2(0f, 1.1f), new Vector2(1.1f, 1.7f), 0f, 2.9f);
            GameObject go = body.Root;
            Transform v = body.Visual;

            Material skin = real ? Mat("Phantom_Skin", new Color(0.22f, 0.12f, 0.35f), 0.6f, new Color(0.15f, 0.05f, 0.3f))
                                 : Clear("Phantom_CloneSkin", new Color(0.35f, 0.25f, 0.55f, 0.35f), 0.7f, new Color(0.08f, 0.03f, 0.15f));
            Material eye = Glow(real ? "Phantom_Eye" : "Phantom_CloneEye", real ? new Color(2.8f, 2.6f, 0.8f) : new Color(1f, 0.9f, 1.2f));
            Prim(PrimitiveType.Capsule, "Body", v, new Vector3(0f, 1.15f, 0f), new Vector3(1.3f, 0.85f, 1.1f), skin);
            Prim(PrimitiveType.Sphere, "Head", v, new Vector3(0f, 2.05f, 0f), new Vector3(1.15f, 0.85f, 1f), skin);
            for (int s = -1; s <= 1; s += 2)
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", v, new Vector3(0.28f * s, 2.2f, 0.42f), new Vector3(0.2f, 0.26f, 0.1f), eye));
            for (int i = 0; i < 3; i++)   // Wispy tail.
                NoShadow(Prim(PrimitiveType.Sphere, "Wisp", v, new Vector3(-0.15f * i, 0.45f - i * 0.12f, -0.2f * i), Vector3.one * (0.6f - i * 0.15f), skin));

            Transform core = null;
            if (real)
            {
                // The real one's tells: a bright pulsing core and a dark shadow on the ground.
                core = NoShadow(Prim(PrimitiveType.Sphere, "Real Core", v, new Vector3(0f, 1.2f, -0.45f), Vector3.one * 0.5f, Glow("Phantom_Core", new Color(3f, 1.2f, 2.6f)))).transform;
                NoShadow(Prim(PrimitiveType.Cylinder, "Ground Shadow", go.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.01f, 1.3f), Mat("Phantom_Shadow", new Color(0.01f, 0.01f, 0.02f), 0f)));
            }

            var mouth = Empty("Mouth", go.transform, new Vector3(0f, 1.9f, -0.5f));
            var tellSpit = NoShadow(Prim(PrimitiveType.Sphere, "Tell: spit/teleport (cyan)", go.transform, new Vector3(0f, 1.4f, 0.9f), Vector3.one, Glow("Phantom_TellCyan", new Color(0.3f, 2.2f, 2.8f)))).transform;
            var tellLunge = NoShadow(Prim(PrimitiveType.Sphere, "Tell: lunge (red)", go.transform, new Vector3(0f, 1.1f, 0.9f), Vector3.one, Glow("Phantom_TellRed", new Color(3f, 0.35f, 0.3f)))).transform;

            Add<PhantomBody>(go, so =>
            {
                Ref(so, "visual", v);
                Ref(so, "mouth", mouth.transform);
                Ref(so, "tellSpit", tellSpit);
                Ref(so, "tellLunge", tellLunge);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "bubblePrefab", bubble);
            });
            if (real)
            {
                Add<MirePhantom>(go, so =>
                {
                    Prop(so, "displayName").stringValue = "The Mire Phantom";
                    Ref(so, "body", go.GetComponent<PhantomBody>());
                    Ref(so, "dizzyStars", body.Stars);
                    Ref(so, "realCore", core);
                    Ref(so, "popEffect", pop);
                });
            }
            else
            {
                Object.DestroyImmediate(body.Stars);
                Add<PhantomClone>(go, so => Ref(so, "popEffect", pop));
            }
            ArenaKit.FinishBoss(go);
            return go;
        }
    }
}
