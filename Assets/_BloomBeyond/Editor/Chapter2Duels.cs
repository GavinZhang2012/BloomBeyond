using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Rivals;
using BloomBeyond.Core;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Chapter 2's duel: KING GROGG, THE ROYAL COLLECTOR. The Marsh-Toad Bandit from chapter 1 comes back as the
    /// Wilt King's tax collector, and has set up a toll booth on Frostveil's western floe (guarding ice prison 1).
    /// The boss is a VerdantBoss (RoyalCollector) run by a RivalDuel director (talk, fight, talk, back to Frostveil).
    /// </summary>
    internal static class Chapter2Duels
    {
        public const string CollectorScene = "Duel_2-2_RoyalCollector";
        public const string PathCollector = Root + "/Scenes/Arenas/" + CollectorScene + ".unity";
        public const string CollectorSpawn = "after_collector";

        public static void BuildRoyalCollector()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.08f, 0.09f, 0.18f);
            ArenaKit.Lighting(sky, new Color(0.65f, 0.7f, 0.9f), new Color(0.45f, 0.48f, 0.62f), new Color(0.3f, 0.3f, 0.38f),
                              new Color(1f, 0.92f, 0.8f), 1.1f, new Vector3(35f, -25f, 0f), 30f, 100f);
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            Material ice = Mat("Frost_LakeIce", new Color(0.55f, 0.72f, 0.85f), 0.95f, new Color(0.04f, 0.08f, 0.14f));
            Material snow = Mat("Frost_Snow", new Color(0.92f, 0.94f, 0.98f), 0.15f);
            Material plank = Mat("Toll_Plank", new Color(0.42f, 0.28f, 0.18f), 0.2f);
            Material red = Mat("Hideout_Bandana", new Color(0.7f, 0.15f, 0.15f), 0.2f);
            Material gold = Mat("Toll_Gold", new Color(1f, 0.78f, 0.3f), 0.8f, null, 0.9f);
            Material thorn = Mat("Toll_Thorn", new Color(0.22f, 0.16f, 0.1f), 0.2f);
            Material lantern = Glow("Toll_StolenLantern", new Color(2.8f, 1.8f, 0.5f));
            Material sap = Glow("Toll_ThornSap", new Color(1.2f, 2.6f, 0.6f));

            ArenaKit.FloorAndWalls(t);
            Prim(PrimitiveType.Cube, "Floe", t, new Vector3(0f, -1.5f, 0.5f), new Vector3(30f, 3f, 5f), ice);
            Prim(PrimitiveType.Cube, "Floe Snow", t, new Vector3(0f, -0.1f, 0.5f), new Vector3(30f, 0.2f, 5.05f), snow);
            for (int s = -1; s <= 1; s += 2)
            {
                // Toll booths as ledges: the bandits' counting tables.
                var ledge = ArenaKit.OneWay(t, s < 0 ? "Toll Booth Left" : "Toll Booth Right", new Vector3(s * 7f, 3f, 0f), 3.2f);
                Prim(PrimitiveType.Cube, "Booth Roof", ledge.transform, new Vector3(0f, -0.15f, 0.2f), new Vector3(3.3f, 0.3f, 2f), plank);
                Prim(PrimitiveType.Cube, "Booth Awning", ledge.transform, new Vector3(0f, -0.35f, -0.85f), new Vector3(3.4f, 0.12f, 0.3f), red);
                for (int k = -1; k <= 1; k += 2)
                    Prim(PrimitiveType.Cube, "Booth Post", t, new Vector3(s * 7f + k * 1.4f, 1.4f, 0.8f), new Vector3(0.25f, 2.8f, 0.25f), plank);
                Prim(PrimitiveType.Sphere, "Snowbank", t, new Vector3(s * 14f, 0f, 0.5f), new Vector3(4f, 3f, 6f), snow);
            }

            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            ArenaKit.Shafts(b, 51, new Color(0.7f, 0.8f, 1f), -15f, 5, 0.1f);   // Cold moonlight.
            // A toll barrier across the far ice, a mountain of stolen lanterns, thorns creeping in from the King.
            Prim(PrimitiveType.Cube, "Toll Barrier", b, new Vector3(0f, 1.6f, 6f), new Vector3(24f, 0.3f, 0.3f), red);
            for (int i = 0; i < 7; i++)
                Prim(PrimitiveType.Cube, "Barrier Post", b, new Vector3(-12f + i * 4f, 0.8f, 6f), new Vector3(0.3f, 1.6f, 0.3f), plank);
            NoShadow(Prim(PrimitiveType.Sphere, "Loot Pile", b, new Vector3(4f, 0f, 9f), new Vector3(9f, 4f, 4f), gold));
            var rng = new System.Random(222);
            for (int i = 0; i < 22; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Stolen Lantern", b, new Vector3(4f + (float)(rng.NextDouble() - 0.5) * 8f, 0.6f + (float)rng.NextDouble() * 1.6f, 7.2f + (float)rng.NextDouble() * 1.5f), Vector3.one * 0.45f, lantern));
            for (int i = 0; i < 9; i++)
            {
                float x = -16f + i * 4f;
                NoShadow(Rot(Prim(PrimitiveType.Capsule, "Creeping Thorn", b, new Vector3(x, 1.5f, 11f + (i % 3)), new Vector3(0.5f, 3f + (i % 2) * 1.5f, 0.5f), thorn), 0f, 0f, (i % 2 == 0 ? 20f : -20f)));
                NoShadow(Prim(PrimitiveType.Sphere, "Thorn Bud", b, new Vector3(x + (i % 2 == 0 ? -1f : 1f), 3.8f, 11f + (i % 3)), Vector3.one * 0.4f, sap));
            }
            for (int i = 0; i < 4; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Aurora", b, new Vector3(-24f + i * 16f, 20f + i % 2 * 3f, 70f), new Vector3(22f, 5f, 0.1f),
                    Glow("Frost_Aurora" + (i % 2), i % 2 == 0 ? new Color(0.4f, 2.2f, 1.2f) : new Color(1.2f, 0.6f, 2.2f))), 0f, 0f, (i - 1.5f) * 8f));
            // Dressed by the Frost kit (EnvironmentDresser.Recipes).
            Particles("Snowfall", b, new Vector3(0f, 10f, 3f), ParticleGlow("FX_Snowflake", new Color(1.4f, 1.5f, 1.7f)), new Vector3(30f, 2f, 10f), 12f, 6f, 0.08f, 0.16f, false);
            Models.BuildAlien(Models.Species.Moth, b, new Vector3(-12f, 0f, 2.4f), 160f, 0.7f, "Caged Moth");
            CreateLight("Loot Glow", b, new Vector3(4f, 3f, 6f), LightType.Point, new Color(1f, 0.8f, 0.4f), 3f, 14f);
            CreateLight("Booth Glow L", b, new Vector3(-8f, 4f, -3f), LightType.Point, new Color(1f, 0.85f, 0.6f), 2.5f, 14f);
            CreateLight("Booth Glow R", b, new Vector3(8f, 4f, -3f), LightType.Point, new Color(0.7f, 1f, 0.6f), 2.5f, 14f);

            // ---- Player, boss ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-9f, 0.05f, 0f));
            ArenaKit.BossBody body = ArenaKit.Boss("King Grogg, the Royal Collector", new Vector3(6f, 0f, 0f), 14, 0.12f,
                new Vector2(0f, 0.85f), new Vector2(2.3f, 1.7f), new Vector2(0f, 0.8f), new Vector2(1.9f, 1.3f), 0f, 2.6f, 180f);
            Models.BuildMarshToad(body.Visual);   // The placeholder (the runtime rig hides it and builds the Toad King on top).
            GameObject pop = ArenaKit.Pop("BubblePop", new Color(0.8f, 2.4f, 1.8f));
            Projectile bubble = ArenaKit.Shot("CollectorBubble", 0.42f, 5f, true, Glow("FX_Bubble", new Color(0.5f, 2f, 1.5f)),
                                              Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            GameObject coinPop = ArenaKit.Pop("TaxSackPop", new Color(2.8f, 2.0f, 0.6f), 20, 5f, 0.3f);
            Projectile sack = ArenaKit.Shot("TaxSack", 0.55f, 10f, false, gold, null, coinPop, 10f, false, PrimitiveType.Cube);
            Shockwave wave = ArenaKit.Wave("SlushWave", 1.4f, Glow("FX_SlushWave", new Color(1.2f, 2.2f, 1.4f)), Glow("FX_SlushWaveRim", new Color(0.6f, 1.2f, 0.8f)));
            var boss = Add<RoyalCollector>(body.Root, so =>
            {
                Prop(so, "displayName").stringValue = "King Grogg, the Royal Collector";
                Ref(so, "player", player.transform);
                Prop(so, "moveSpeed").floatValue = 7f;
                Ref(so, "visual", body.Visual);
                Ref(so, "dizzyStars", body.Stars);
                Ref(so, "contactHitbox", body.Contact);
                Ref(so, "bodyHurtbox", body.Hurtbox);
                Ref(so, "hurtCollider", body.Hurt);
                Ref(so, "shotPrefab", bubble);
                Ref(so, "heavyPrefab", sack);
                Ref(so, "wavePrefab", wave);
            });
            ArenaKit.FinishBoss(body.Root);

            Add<RivalDuel>(new GameObject("Rival Duel"), so =>
            {
                Prop(so, "doneFlag").stringValue = Chapter2Fights.CollectorFlag;
                Prop(so, "levelId").stringValue = "2-2";
                Prop(so, "title").stringValue = "KING GROGG, THE ROYAL COLLECTOR";
                Prop(so, "subtitle").stringValue = "Punch his bubbles back  ·  dodge the gold sacks  ·  jump the belly-slide";
                Strings(so, "introLines", new[]
                {
                    "Grogg|Well, well, WELL. If it isn't the little sprout who cost me my whole swamp.",
                    "You|King Grogg! You promised to give back every lantern you stole!",
                    "Grogg|And I DID! ...Then the Wilt King showed up. Made me his Royal Collector. Gave me a CROWN, sprout.",
                    "Grogg|Every light in the Reach pays a toll now. The moths' lights. Your little ship's light. YOURS.",
                    "You|They're freezing in there, Grogg! The moths are trapped in the ice!",
                    "Grogg|...Not my problem. The King says once he has ALL the light, nobody ever loses any again.",
                    "Grogg|Now. Pay up, or get flattened. Again. Except this time, it's YOU getting flattened.",
                });
                Strings(so, "victoryLines", new[]
                {
                    "Grogg|Oof. OOF. Twice. Beaten by a sprout. TWICE.",
                    "You|Grogg. What does the King do with all that light?",
                    "Grogg|...He keeps it. In the Crown. Where nobody can use it. Not even him.",
                    "Grogg|He promised me two whole sectors of lanterns. Never said what happens to the places that go dark.",
                    "Grogg|(he looks at the frozen moths for a long time)",
                    "Grogg|Fine. FINE. The toll booth's closed. Smash your ice prison. I won't watch.",
                    "Grogg|And sprout? Watch your bird. The King asked me where Corvus sleeps. I didn't tell him. ...This time.",
                });
                Prop(so, "coinReward").intValue = 60;
                Ref(so, "player", player);
                Ref(so, "rival", boss);
                Prop(so, "rivalColor").colorValue = new Color(0.65f, 0.95f, 0.45f);
                Prop(so, "winTitle").stringValue = "THE COLLECTOR FALLS!";
                Prop(so, "returnScene").stringValue = Levels.Get("2-2").PlanetScene;
                Prop(so, "returnSpawn").stringValue = CollectorSpawn;
                Prop(so, "returnLabel").stringValue = "Frostveil";
            });

            ArenaKit.Camera(player.transform, sky);
            GlobalVolume("Volume_Duel_RoyalCollector", new Look { Bloom = 1.0f, BloomThreshold = 0.92f, Saturation = 10f, Contrast = 10f, PostExposure = 0.15f, Vignette = 0.3f });
            ArenaKit.Save(scene, PathCollector);
            Debug.Log("[Bloom Beyond] Royal Collector duel built");
        }

        private static void Strings(UnityEditor.SerializedObject so, string field, string[] values)
        {
            var p = Prop(so, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }
}
