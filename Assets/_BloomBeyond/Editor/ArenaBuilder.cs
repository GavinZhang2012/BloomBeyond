using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Bosses;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds the Level 1-1 boss arena: Scenes/Arenas/Arena_1-1_MarshToad.unity
    /// (run it from Bloom Beyond > Rebuild One Scene, or Build Entire Game).
    ///
    /// Layout (side view, the fight happens on the X/Y plane at Z = 0; the camera looks down +Z):
    ///
    ///        lily pad (0, 3.2)
    ///   pad (-7, 1.6)          pad (7, 1.6)
    ///   [player]  ~~~~~~~~ mossy bank (y = 0) ~~~~~~~~   walls at x = +/-12.5
    /// </summary>
    internal static class ArenaBuilder
    {
        public const string ScenePath = Root + "/Scenes/Arenas/Arena_1-1_MarshToad.unity";

        private static readonly Vector3[] PadPositions = { new Vector3(-7f, 1.6f, 0f), new Vector3(0f, 3.2f, 0f), new Vector3(7f, 1.6f, 0f) };

        private static readonly Color Sky = new Color(0.07f, 0.16f, 0.2f);

        public static void Build()
        {
            var scene = ArenaKit.NewScene();
            ArenaKit.Lighting(Sky, new Color(0.42f, 0.55f, 0.68f), new Color(0.24f, 0.36f, 0.38f), new Color(0.1f, 0.13f, 0.12f),
                              new Color(0.8f, 0.9f, 1f), 1.25f, new Vector3(38f, 28f, 0f));
            Transform[] pads = BuildStage();
            BuildBackdrop();
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            MarshToadBandit toad = BuildToad(pads, player.transform);
            Transform core = ArenaKit.PowerCore(new Vector3(0f, 6f, 0f));
            ArenaKit.Camera(player.transform, Sky);
            GlobalVolume("Volume_Arena_1-1", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 12f, Contrast = 8f, PostExposure = 0.15f, Vignette = 0.28f });
            ArenaKit.Manager("1-1", player, toad, core, new Vector3(0f, 6f, 0f));
            ArenaKit.Save(scene, ScenePath);
        }

        // =====================================================================
        // The playable stage: bank, walls, lily pads
        // =====================================================================

        private static Transform[] BuildStage()
        {
            var stage = Empty("Stage", null, Vector3.zero);
            Transform t = stage.transform;

            Material moss = Mat("Marsh_Moss", new Color(0.24f, 0.45f, 0.3f), 0.15f);
            Material mossTop = Mat("Marsh_MossTop", new Color(0.4f, 0.66f, 0.4f), 0.15f);
            Material mud = Mat("Marsh_Mud", new Color(0.13f, 0.2f, 0.17f), 0.2f);
            Material rock = Mat("Marsh_Rock", new Color(0.28f, 0.34f, 0.36f), 0.2f);
            Material pad = Mat("Marsh_LilyPad", new Color(0.35f, 0.72f, 0.42f), 0.35f);
            Material padRim = Mat("Marsh_LilyPadRim", new Color(0.25f, 0.55f, 0.32f), 0.3f);
            Material stem = Mat("Marsh_Stem", new Color(0.2f, 0.4f, 0.28f), 0.2f);
            Material bloom = Glow("Marsh_LilyBloom", new Color(2.4f, 1.2f, 1.9f));

            ArenaKit.FloorAndWalls(t);
            Prim(PrimitiveType.Cube, "Bank", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), mud);
            Prim(PrimitiveType.Cube, "Moss Top", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), mossTop);
            Prim(PrimitiveType.Cube, "Moss Front", t, new Vector3(0f, -0.45f, -1.98f), new Vector3(30f, 0.55f, 0.1f), moss);

            // Big boulders to frame the arena.
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Sphere, "Boulder", t, new Vector3(s * 14.2f, 0.6f, 0.6f), new Vector3(3.6f, 3.6f, 3f), rock);
                Prim(PrimitiveType.Sphere, "Boulder", t, new Vector3(s * 13.4f, 2.7f, 1.2f), new Vector3(2.2f, 2.4f, 2f), rock);
                Prim(PrimitiveType.Sphere, "Moss Cap", t, new Vector3(s * 13.4f, 3.75f, 1.2f), new Vector3(1.8f, 0.6f, 1.7f), mossTop);
            }

            // Lily pads: one-way platforms (jump up through them, land on top).
            var pads = new Transform[PadPositions.Length];
            for (int i = 0; i < PadPositions.Length; i++)
            {
                var p = ArenaKit.OneWay(t, $"Lily Pad {i + 1}", PadPositions[i], 3.3f);

                // Chunky enough to read clearly from the side.
                Prim(PrimitiveType.Cylinder, "Pad", p.transform, new Vector3(0f, -0.1f, 0f), new Vector3(3.4f, 0.1f, 2.6f), pad);
                Prim(PrimitiveType.Cylinder, "Rim", p.transform, new Vector3(0f, -0.24f, 0f), new Vector3(3.5f, 0.06f, 2.7f), padRim);
                float stemHeight = PadPositions[i].y + 0.6f;
                Prim(PrimitiveType.Cylinder, "Stem", p.transform, new Vector3(0f, -stemHeight / 2f - 0.1f, 0.4f), new Vector3(0.18f, stemHeight / 2f, 0.18f), stem);
                NoShadow(Prim(PrimitiveType.Sphere, "Bloom", p.transform, new Vector3(1.35f, 0.05f, 0.7f), new Vector3(0.38f, 0.28f, 0.38f), bloom));
                pads[i] = p.transform;
            }

            // Little glowing mushrooms along the front edge (decor, no collision).
            Material cap = Glow("Marsh_TinyCap", new Color(0.5f, 2.2f, 1.7f));
            Material stalk = Mat("Marsh_Stalk", new Color(0.85f, 0.85f, 0.78f), 0.2f);
            var rng = new System.Random(11);
            for (int i = 0; i < 14; i++)
            {
                float x = -13f + i * 2f + (float)rng.NextDouble() * 1.2f;
                float h = 0.15f + (float)rng.NextDouble() * 0.2f;
                var m = Empty("Tiny Mushroom", t, new Vector3(x, 0f, -1.6f));
                Prim(PrimitiveType.Cylinder, "Stalk", m.transform, new Vector3(0f, h / 2f, 0f), new Vector3(0.06f, h / 2f, 0.06f), stalk);
                NoShadow(Prim(PrimitiveType.Sphere, "Cap", m.transform, new Vector3(0f, h, 0f), new Vector3(0.22f, 0.1f, 0.22f), cap));
            }
            return pads;
        }

        // =====================================================================
        // Backdrop: water, frog village, giant glowing mushrooms, hills, moon, fireflies
        // =====================================================================

        private static void BuildBackdrop()
        {
            Transform t = Empty("Backdrop", null, Vector3.zero).transform;
            var rng = new System.Random(5);

            Material water = Mat("Marsh_Water", new Color(0.05f, 0.18f, 0.2f), 0.6f, new Color(0.01f, 0.06f, 0.07f));
            NoShadow(Prim(PrimitiveType.Cube, "Swamp Water", t, new Vector3(0f, -0.35f, 40f), new Vector3(220f, 0.1f, 76f), water));
            Material ripple = Glow("Marsh_Ripple", new Color(0.3f, 1.2f, 1f));
            for (int i = 0; i < 16; i++)
                NoShadow(Prim(PrimitiveType.Cylinder, "Glow Ripple", t, new Vector3(-30f + (float)rng.NextDouble() * 60f, -0.28f, 4f + (float)rng.NextDouble() * 22f),
                    new Vector3(1.2f + (float)rng.NextDouble() * 2f, 0.005f, 0.4f), ripple));

            // Frog village on the far bank (the merchants whose lanterns were stolen).
            Material hut = Mat("Marsh_Hut", new Color(0.36f, 0.5f, 0.38f), 0.2f);
            Material roof = Mat("Marsh_HutRoof", new Color(0.5f, 0.36f, 0.3f), 0.2f);
            Material window = Glow("Marsh_HutWindow", new Color(1.8f, 1.2f, 0.5f));
            Material post = Mat("Marsh_Post", new Color(0.3f, 0.24f, 0.2f), 0.2f);
            Material emptyHook = Mat("Marsh_EmptyLantern", new Color(0.3f, 0.3f, 0.28f), 0.2f);
            float[] hutX = { -17f, -10f, 10f, 17f };
            foreach (float x in hutX)
            {
                // Orthographic cameras don't shrink far things, so background props are built smaller
                // and fog does the "far away" job.
                var h = Empty("Frog Hut", t, new Vector3(x, 0f, 22f + (float)rng.NextDouble() * 4f));
                h.transform.localScale = Vector3.one * 0.75f;
                Prim(PrimitiveType.Sphere, "Hut", h.transform, new Vector3(0f, 1.1f, 0f), new Vector3(3f, 2.6f, 3f), hut);
                Prim(PrimitiveType.Sphere, "Roof", h.transform, new Vector3(0f, 2.3f, 0f), new Vector3(2.4f, 1.2f, 2.4f), roof);
                NoShadow(Prim(PrimitiveType.Sphere, "Window", h.transform, new Vector3(0.3f, 1.2f, -1.4f), new Vector3(0.5f, 0.6f, 0.2f), window));
                // Lantern posts... with no lanterns (the Bandit has them!).
                Prim(PrimitiveType.Cylinder, "Lantern Post", h.transform, new Vector3(2f, 1.3f, -0.5f), new Vector3(0.1f, 1.3f, 0.1f), post);
                Prim(PrimitiveType.Sphere, "Empty Hook", h.transform, new Vector3(2f, 2.6f, -0.5f), Vector3.one * 0.2f, emptyHook);
            }

            // Frog merchants cheering you on from the edges of the arena (one up on the boulder).
            Models.BuildAlien(Models.Species.Frog, t, new Vector3(-11.6f, 0f, 1.6f), 150f, 0.75f, "Frog Merchant");
            Models.BuildAlien(Models.Species.Frog, t, new Vector3(-13.3f, 3.95f, 1.2f), 160f, 0.7f, "Frog Merchant");
            Models.BuildAlien(Models.Species.Frog, t, new Vector3(11.7f, 0f, 1.6f), 210f, 0.8f, "Frog Merchant");

            // The modelled Glimmermarsh set (Blender/env/marsh_env_build.py): rocky bank lip, glowing flora, mushroom
            // clusters, ruins, cliffs, towers and canopies. The simple shapes below are only the fallback when it
            // hasn't been exported.
            if (!EnvironmentKit.Place("MarshArena", t)) PlaceholderScenery(t, rng);

            NoShadow(Prim(PrimitiveType.Sphere, "Moon", t, new Vector3(-5.5f, 9.4f, 34f), Vector3.one * 2.8f, Glow("Marsh_Moon", new Color(2.6f, 2.7f, 2.4f))));
            NoShadow(Prim(PrimitiveType.Sphere, "Planet", t, new Vector3(14f, 10.4f, 36f), Vector3.one * 1.8f, Glow("Marsh_Planet", new Color(2.2f, 1f, 0.7f))));

            // Fireflies drifting over the arena.
            Particles("Fireflies", t, new Vector3(0f, 4.5f, 2f), ParticleGlow("FX_Firefly", new Color(1.4f, 1.8f, 0.6f)),
                      new Vector3(28f, 9f, 6f), 6f, 6f, 0.18f, 0.3f, true);

            // Soft colored light pools so the stage isn't flat.
            CreateLight("Mint Glow", t, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(0.45f, 1f, 0.8f), 3f, 14f);
            CreateLight("Pink Glow", t, new Vector3(8f, 4f, -3f), LightType.Point, new Color(1f, 0.6f, 0.85f), 2.5f, 14f);
        }

        private static void PlaceholderScenery(Transform t, System.Random rng)
        {
            // Giant glowing mushrooms (mid layer), kept away from the middle so the boss stays readable.
            Material stalk = Mat("Marsh_GiantStalk", new Color(0.55f, 0.62f, 0.6f), 0.2f);
            Material[] caps = { Glow("Marsh_GiantCapMint", new Color(0.25f, 0.9f, 0.7f)), Glow("Marsh_GiantCapPink", new Color(0.9f, 0.4f, 0.75f)) };
            float[] mushroomX = { -24f, -17f, -10.5f, -6f, 6.5f, 11f, 17.5f, 24f };
            for (int i = 0; i < mushroomX.Length; i++)
            {
                float x = mushroomX[i] + (float)rng.NextDouble() * 1.5f;
                float z = 30f + (float)rng.NextDouble() * 10f;
                float h = 5f + (float)rng.NextDouble() * 4f;
                var m = Empty("Giant Mushroom", t, new Vector3(x, 0f, z));
                NoShadow(Prim(PrimitiveType.Cylinder, "Stalk", m.transform, new Vector3(0f, h / 2f, 0f), new Vector3(0.45f, h / 2f, 0.45f), stalk));
                NoShadow(Prim(PrimitiveType.Sphere, "Cap", m.transform, new Vector3(0f, h, 0f), new Vector3(3.6f, 1.2f, 3.6f), caps[i % 2]));
            }

            // Far hills and the moon (fog fades them into the sky).
            Material hill = Mat("Marsh_Hill", new Color(0.12f, 0.26f, 0.26f), 0.1f);
            for (int i = 0; i < 7; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Hill", t, new Vector3(-45f + i * 15f, -2f, 55f + (float)rng.NextDouble() * 15f),
                    new Vector3(26f, 12f + (float)rng.NextDouble() * 10f, 16f), hill));
        }

        // =====================================================================
        // The boss
        // =====================================================================

        private static MarshToadBandit BuildToad(Transform[] pads, Transform player)
        {
            ArenaKit.BossBody b = ArenaKit.Boss("Marsh-Toad Bandit", pads[1].position, 12, 0.12f,
                new Vector2(0f, 0.75f), new Vector2(2.2f, 1.5f), new Vector2(0f, 0.7f), new Vector2(1.8f, 1.2f), 0f, 2.1f);
            Models.ToadParts parts = Models.BuildMarshToad(b.Visual);

            Projectile bubble = BuildBubblePrefab();
            var toad = Add<MarshToadBandit>(b.Root, so =>
            {
                Prop(so, "displayName").stringValue = "Marsh-Toad Bandit";
                Refs(so, "lilyPads", pads);
                Prop(so, "startPad").intValue = 1;
                Ref(so, "player", player);
                Ref(so, "visual", b.Visual);
                Ref(so, "mouth", parts.Mouth);
                Ref(so, "throatSac", parts.ThroatSac);
                Ref(so, "dizzyStars", b.Stars);
                Ref(so, "contactHitbox", b.Contact);
                Ref(so, "hurtCollider", b.Hurt);
                Ref(so, "bubblePrefab", bubble);
            });
            ArenaKit.FinishBoss(b.Root);
            CreateLight("Throat Glow", parts.ThroatSac, Vector3.forward * 0.6f, LightType.Point, new Color(0.5f, 1f, 0.8f), 1.5f, 4f);
            return toad;
        }

        /// <summary>The glowing bubble he spits, saved as a prefab (Prefabs/Combat/GlowBubble).</summary>
        private static Projectile BuildBubblePrefab()
        {
            GameObject pop = ArenaKit.Pop("BubblePop", new Color(0.8f, 2.4f, 1.8f));
            return ArenaKit.Shot("GlowBubble", 0.38f, 3f, true, Glow("FX_Bubble", new Color(0.5f, 2f, 1.5f)),
                                 Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
        }
    }
}
