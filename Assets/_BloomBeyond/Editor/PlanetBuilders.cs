using UnityEngine;
using BloomBeyond.Explore;
using BloomBeyond.UI;
using static BloomBeyond.EditorTools.Kit;
using P = BloomBeyond.EditorTools.PlanetKit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds the four third-person planet stages. Each one: land, talk to the locals, do the
    /// planet's objective, which opens the way to the boss gate. Coins (25 per planet, 10 in the
    /// finale) and 3 hidden star-shards each. Distances are measured for the player's jump
    /// (about 2.3 m up, 4.5 m across at full speed): gaps are kept under 2 m unless they hide a shard.
    /// </summary>
    internal static class PlanetBuilders
    {
        public const string Path11 = Root + "/Scenes/Planets/Planet_1-1_Glimmermarsh.unity";
        public const string Path12 = Root + "/Scenes/Planets/Planet_1-2_Cinder4.unity";
        public const string Path13 = Root + "/Scenes/Planets/Planet_1-3_WhisperRing.unity";
        public const string PathF = Root + "/Scenes/Planets/Planet_F_HollowCore.unity";

        private static readonly Color FrogGreen = new Color(0.55f, 1f, 0.6f);
        private static readonly Color NomadOrange = new Color(1f, 0.7f, 0.45f);
        private static readonly Color BirdPink = new Color(1f, 0.7f, 0.9f);

        // =====================================================================
        // 1-1  GLIMMERMARSH: night swamp. Objective: find the 3 lanterns the Bandit dropped.
        //
        //   (west isle C) ~pads~ (landing isle A) = bridge = (village B) = bridge = (den isle E)
        //                                                     (mushroom grove D to the east)
        // =====================================================================

        public static void BuildGlimmermarsh()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("1-1");
            Color sky = new Color(0.06f, 0.13f, 0.18f);
            ArenaKit.Lighting(sky, new Color(0.45f, 0.55f, 0.7f), new Color(0.25f, 0.35f, 0.4f), new Color(0.1f, 0.13f, 0.12f),
                              new Color(0.75f, 0.85f, 1f), 1.15f, new Vector3(45f, 30f, 0f), 30f, 120f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material moss = Mat("Marsh_MossTop", new Color(0.4f, 0.66f, 0.4f), 0.15f);
            Material mud = Mat("Marsh_Mud", new Color(0.13f, 0.2f, 0.17f), 0.2f);
            // Unshaded deep water: lit water picks up the grey default sky at low angles and reads as fog, not marsh.
            Material water = Water("Marsh_DeepWater", new Color(0.02f, 0.07f, 0.08f), new Color(0.06f, 0.2f, 0.22f), new Color(0.3f, 1.1f, 0.95f), 0.45f, 2.4f, 0.22f);
            Material wood = Mat("Marsh_Post", new Color(0.3f, 0.24f, 0.2f), 0.2f);
            Material log = Mat("Marsh_Log", new Color(0.42f, 0.3f, 0.22f), 0.2f);
            Material pad = Mat("Marsh_LilyPad", new Color(0.35f, 0.72f, 0.42f), 0.35f);
            Material bloom = Glow("Marsh_LilyBloom", new Color(2.4f, 1.2f, 1.9f));
            Material rock = Mat("Marsh_Rock", new Color(0.28f, 0.34f, 0.36f), 0.2f);
            Material stalk = Mat("Marsh_GiantStalk", new Color(0.55f, 0.62f, 0.6f), 0.2f);
            Material capMint = Glow("Marsh_GiantCapMint", new Color(0.25f, 0.9f, 0.7f));
            Material capPink = Glow("Marsh_GiantCapPink", new Color(0.9f, 0.4f, 0.75f));
            Material hut = Mat("Marsh_Hut", new Color(0.36f, 0.5f, 0.38f), 0.2f);
            Material roof = Mat("Marsh_HutRoof", new Color(0.5f, 0.36f, 0.3f), 0.2f);
            Material window = Glow("Marsh_HutWindow", new Color(1.8f, 1.2f, 0.5f));
            Material bramble = Mat("Marsh_Bramble", new Color(0.3f, 0.15f, 0.3f), 0.3f);
            Material thorn = Glow("Marsh_Thorn", new Color(1.2f, 0.3f, 1f));
            Material reed = Mat("Marsh_Reed", new Color(0.35f, 0.5f, 0.3f), 0.2f);
            Material tinyCap = Glow("Marsh_TinyCap", new Color(0.5f, 2.2f, 1.7f));
            var rng = new System.Random(101);

            // Water everywhere: touch it and you're back at the checkpoint.
            NoShadow(Prim(PrimitiveType.Cube, "Swamp Water", w, new Vector3(0f, -0.55f, 15f), new Vector3(300f, 0.1f, 300f), water));
            P.Hazard(w, new Vector3(0f, -1.1f, 15f), new Vector3(300f, 0.8f, 300f), "Splash! Frogs swim. Botanists... not so much.");

            // Islands and bridges.
            P.Island("Landing Isle", w, Vector3.zero, 9f, moss, mud);
            P.Island("Village Isle", w, new Vector3(0f, 0f, 20f), 10f, moss, mud);
            P.Island("Mushroom Grove", w, new Vector3(15f, 0f, 20f), 6f, moss, mud);
            P.Island("West Isle", w, new Vector3(-27f, 0f, -2f), 4f, moss, mud);
            P.Island("Den Isle", w, new Vector3(0f, 0f, 37f), 6.5f, moss, mud);
            // (The bridges are laid at the end, once IslandLayout has spread the islands apart.)

            // Lily pads west to the West Isle (lantern 1), plus a far pad with a star-shard.
            Vector3[] pads = { new Vector3(-12.4f, 0.05f, 0.5f), new Vector3(-16.4f, 0.05f, 2.2f), new Vector3(-20.4f, 0.05f, 1.5f) };
            foreach (Vector3 p in pads)
            {
                P.Disc("Lily Pad", w, p, 1.4f, 0.2f, pad);
                NoShadow(Prim(PrimitiveType.Sphere, "Bloom", w, p + new Vector3(0.9f, 0.1f, 0.5f), new Vector3(0.35f, 0.25f, 0.35f), bloom));
                P.Coin(w, p + Vector3.up * 1.2f);
            }
            Vector3 farPad = new Vector3(-22.8f, 0.05f, 5.6f);
            P.Disc("Far Lily Pad", w, farPad, 1.1f, 0.2f, pad);
            P.Shard(w, farPad + Vector3.up * 1.1f);
            P.Solid(PrimitiveType.Cylinder, "Stump", w, new Vector3(-27f, 0.4f, -3f), new Vector3(1.4f, 0.4f, 1.4f), log);
            GameObject lantern1 = P.Lantern(w, new Vector3(-27f, 1.6f, -3f));

            // The giant glowshroom climb in the grove (lantern 2 on top, a shard above that).
            (Vector3 top, float r, Material cap)[] shrooms =
            {
                (new Vector3(12.5f, 1.4f, 22f), 2.0f, capMint), (new Vector3(15.5f, 2.8f, 25.5f), 1.8f, capPink),
                (new Vector3(19f, 4.2f, 23f), 1.8f, capMint), (new Vector3(18f, 5.6f, 18.8f), 1.8f, capPink),
                (new Vector3(14.5f, 7.0f, 16.5f), 2.2f, capMint), (new Vector3(11f, 8.2f, 14f), 1.2f, capPink),
            };
            for (int i = 0; i < shrooms.Length; i++)
            {
                var (top, r, cap) = shrooms[i];
                P.Solid(PrimitiveType.Cylinder, "Glowshroom Stalk", w, new Vector3(top.x, top.y / 2f - 0.2f, top.z), new Vector3(0.5f, top.y / 2f, 0.5f), stalk);
                P.Disc("Glowshroom Cap", w, top, r, 0.3f, cap);
                NoShadow(Prim(PrimitiveType.Sphere, "Cap Dome", w, top + Vector3.down * 0.3f, new Vector3(r * 2.05f, 0.6f, r * 2.05f), cap));
                if (i < 4) P.Coin(w, top + Vector3.up * 1.0f);
            }
            GameObject lantern2 = P.Lantern(w, shrooms[4].top + Vector3.up * 0.9f);
            P.Shard(w, shrooms[5].top + Vector3.up * 1.0f);

            // The village: huts, empty lantern posts (lit lanterns appear once the objective is done).
            Vector3[] huts = { new Vector3(-5f, 0f, 22f), new Vector3(6.5f, 0f, 25f), new Vector3(-6.5f, 0f, 14.5f), new Vector3(6f, 0f, 14f) };
            foreach (Vector3 h in huts)
            {
                P.Solid(PrimitiveType.Sphere, "Frog Hut", w, h + Vector3.up * 1.1f, new Vector3(3f, 2.6f, 3f), hut);
                Prim(PrimitiveType.Sphere, "Roof", w, h + Vector3.up * 2.3f, new Vector3(2.4f, 1.2f, 2.4f), roof);
                Vector3 toCenter = (new Vector3(0f, 0f, 20f) - h).normalized;
                NoShadow(Prim(PrimitiveType.Sphere, "Window", w, h + Vector3.up * 1.2f + toCenter * 1.42f, new Vector3(0.5f, 0.6f, 0.5f), window));
            }
            var litLanterns = Empty("Lit Lanterns (after the objective)", w, Vector3.zero);
            Material litGlow = Glow("Toad_StolenLantern", new Color(2.6f, 1.5f, 0.5f));
            Vector3[] posts = { new Vector3(-2.2f, 0f, 12f), new Vector3(2.2f, 0f, 12f), new Vector3(-2.2f, 0f, 28f), new Vector3(2.2f, 0f, 28f), new Vector3(-3f, 0f, 20f), new Vector3(3f, 0f, 18f) };
            foreach (Vector3 p in posts)
            {
                P.Solid(PrimitiveType.Cylinder, "Lantern Post", w, p + Vector3.up * 1.2f, new Vector3(0.14f, 1.2f, 0.14f), wood);
                NoShadow(Prim(PrimitiveType.Sphere, "Lantern", litLanterns.transform, p + Vector3.up * 2.55f, new Vector3(0.4f, 0.5f, 0.4f), litGlow));
                CreateLight("Lantern Light", litLanterns.transform, p + Vector3.up * 2.55f, LightType.Point, new Color(1f, 0.7f, 0.35f), 3f, 8f);
            }
            P.Shard(w, new Vector3(-6.5f, 0.9f, 26.5f));   // Hidden behind a hut.

            // Den Isle: rock steps up to lantern 3, and the Bandit's den (a giant hollow log) sealed by brambles.
            P.Block("Rock Step", w, new Vector3(4.5f, 0.9f, 35f), new Vector3(1.6f, 0.9f, 1.6f), rock);
            P.Block("Rock Step", w, new Vector3(5.5f, 1.8f, 37.5f), new Vector3(1.6f, 1.8f, 1.6f), rock);
            P.Block("Rock Step", w, new Vector3(4.3f, 2.7f, 40f), new Vector3(1.6f, 2.7f, 1.6f), rock);
            GameObject lantern3 = P.Lantern(w, new Vector3(4.3f, 3.6f, 40f));
            // ...but the bandits locked it in a cage. The key is down in their hideout (a 2D story fight).
            Material cageBars = Glow("Marsh_CageBars", new Color(1.6f, 0.9f, 0.4f));
            GameObject banditCage = P.Cage(w, "Bandit Cage (until the hideout is won)", new Vector3(4.3f, 2.7f, 40f), 0.95f, 1.9f, cageBars, "Locked by the bandits");
            P.FightDoor(w, new Vector3(-3.6f, 0f, 35.5f), 0f, GauntletBuilder.Hideout.Scene, "Sneak into the Bandit Hideout", GauntletBuilder.HideoutFlag,
                        "THE BANDIT HIDEOUT", log, Glow("Marsh_HideoutGlow", new Color(1.2f, 2.2f, 0.8f)), banditCage);
            // Back out of the hideout: the middle of Den Isle, facing the log bridge home (the old spot by the door
            // was 2 m from the water, and as the checkpoint it respawned you right back beside it).
            P.ReturnSpawn(w, GauntletBuilder.Hideout.ReturnSpawn, new Vector3(0f, 0.1f, 33.6f), 180f);
            var den = P.Solid(PrimitiveType.Cylinder, "Hollow Log (den)", w, new Vector3(0f, 2.2f, 42.5f), new Vector3(5f, 3f, 5f), log, new Vector3(90f, 0f, 0f));
            Object.DestroyImmediate(den.GetComponent<MeshCollider>());
            P.Block("Den Back", w, new Vector3(0f, 4.5f, 43f), new Vector3(5.5f, 4.5f, 4f), log);
            NoShadow(Prim(PrimitiveType.Sphere, "Den Darkness", w, new Vector3(0f, 1.9f, 39.6f), new Vector3(3.6f, 3.6f, 0.4f), Mat("Marsh_DenDark", new Color(0.02f, 0.03f, 0.03f), 0f)));
            var brambles = Empty("Brambles (sealed)", w, new Vector3(0f, 0f, 38.8f));
            var bc = brambles.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.6f, 0f);
            bc.size = new Vector3(4.6f, 3.2f, 0.8f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = new Vector3(-1.8f + (i % 5) * 0.9f, 0.5f + (i / 5) * 1.3f + (float)rng.NextDouble() * 0.3f, 0f);
                Prim(PrimitiveType.Sphere, "Bramble", brambles.transform, p, Vector3.one * (1.1f + (float)rng.NextDouble() * 0.4f), bramble);
                NoShadow(Prim(PrimitiveType.Sphere, "Thorn Glow", brambles.transform, p + new Vector3(0.3f, 0.3f, -0.5f), Vector3.one * 0.14f, thorn));
            }
            P.Gate(w, new Vector3(0f, 0f, 38.2f), 0f, "Arena_1-1_MarshToad", "Enter the Bandit's den", "Sealed by brambles... Find the 3 lanterns first.",
                   "THE BANDIT'S DEN", Hud.Coral);

            // Decor: a few deliberate hero pieces instead of a carpet of random bits. Mangroves with glowing moss on
            // the island edges (never on a path), mossy boulders where a wall of something would look natural.
            // (Coordinates are the islands' original spots; IslandLayout moves them with their island below.)
            P.Tree("Mangrove", w, new Vector3(6.2f, 0f, -4.6f), 30f, 0.9f);
            P.Tree("Mangrove", w, new Vector3(-7.2f, 0f, 5.2f), 200f, 0.8f);
            P.Tree("Mangrove", w, new Vector3(-8.2f, 0f, 21.5f), 110f, 0.85f);
            P.Tree("Mangrove", w, new Vector3(-4.3f, 0f, 41.6f), 300f, 0.75f);
            P.Tree("Mangrove", w, new Vector3(-29.6f, 0f, 0.4f), 80f, 0.65f);
            P.Rock("Mossy2", w, new Vector3(5.5f, 0f, 6.8f), 40f, 0.75f);
            P.Rock("Mossy1", w, new Vector3(8.8f, 0f, 17f), 250f, 0.8f);
            P.Rock("Mossy1", w, new Vector3(-25.4f, 0f, -4.4f), 300f, 0.6f);
            Particles("Fireflies", w, new Vector3(0f, 2.5f, 18f), ParticleGlow("FX_Firefly", new Color(1.4f, 1.8f, 0.6f)), new Vector3(50f, 5f, 50f), 14f, 6f, 0.2f, 0.3f, true);

            // Checkpoints, coins, ship, NPCs, player.
            P.Checkpoint(w, new Vector3(1.5f, 0f, 13f), 0f);
            P.Checkpoint(w, new Vector3(10.5f, 0f, 18f), 60f);
            P.Checkpoint(w, new Vector3(-25.5f, 0f, -0.5f), 90f);
            P.Checkpoint(w, new Vector3(-1.8f, 0f, 33f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 0f), 5f, 8);
            P.CoinLine(w, new Vector3(0f, 0.9f, 8f), new Vector3(0f, 0.9f, 11f), 2);
            P.CoinLine(w, new Vector3(-1.5f, 0.8f, 16f), new Vector3(1.5f, 0.8f, 24f), 4);
            P.CoinLine(w, new Vector3(0f, 0.9f, 29.5f), new Vector3(0f, 0.9f, 31.5f), 2);
            P.CoinLine(w, new Vector3(-2f, 0.8f, 35f), new Vector3(2f, 0.8f, 35f), 2);

            P.Ship(w, new Vector3(-5f, 0f, -5f), 30f);
            P.Later(P.Npc(Models.Species.Frog, w, new Vector3(-3f, 0f, 4f), 160f, "Croaka", FrogGreen, new[]
            {
                "Ribbit! A visitor! Oh, forgive the gloom. Glimmermarsh is usually MUCH glowier.",
                "That rotten Marsh-Toad Bandit stole every lantern in the village and hopped off to his den up north.",
                "He dropped three lanterns as he fled. Find them, and Elder Ribbit can unseal his den!",
            }, new[] { "You found them all! Go show that bandit what a botanist can do!" },
               new[] { "Look at the marsh glow! You're a hero, little sprout-head." }),
               "F", new[]
               {
                   "Have you heard? The Bandit's gone! His whole mud-throne, empty. Even Mudjaw and Snagtooth went with him.",
                   "Lilypip saw a tall shadow in a cloak of thorns, late at night. It gave him a crown. A REAL one. With jewels.",
                   "They hopped off toward that new warp gate in the sky. I don't like it, Botanist. Not one ribbit of it.",
               }, "2F", new[]
               {
                   "He came BACK! The Bandit! With a whole cart of lanterns, and Mudjaw pushing it, and he said SORRY!",
                   "Well. He said 'sorry-ish'. For Grogg, that's practically a poem.",
               });
            P.Npc(Models.Species.Frog, w, new Vector3(-8f, 0f, 1.8f), 270f, "Lilypip", FrogGreen, new[]
            {
                "The lily pads west of here lead to a little island. I saw a lantern glinting over there!",
                "Hop from pad to pad. Hold Space for a bigger jump. And don't fall in: the water is VERY wet.",
            }, null, new[] { "I've been practicing my lily pad hops. Ribbit-ribbit-ribbit!" }, false, 0.8f);
            P.Later(P.Npc(Models.Species.Frog, w, new Vector3(0f, 0f, 21f), 180f, "Elder Ribbit", Hud.Gold, new[]
            {
                "Welcome, Botanist. I am Elder Ribbit. Our lanterns were the light of this marsh, and the Bandit took them all.",
                "Three fell in his hurry: one on the western isle, one atop the great glowshrooms, one on the rocks by his den.",
                "Beware the last one. His gang has caged it, and they guard the key in their hideout beneath the Den Isle.",
                "Bring them back to the light, and I will lift the brambles from his door.",
            }, new[]
            {
                "The lanterns are home. The brambles are gone. His den lies north, over the second bridge.",
                "In battle, punch his glowing bubbles back at him with J. He hates a taste of his own spit.",
            }, new[] { "The marsh glows again, thanks to you. That Power Core will help the Hollow Core shine." }, false, 1.25f),
               "F", new[]
               {
                   "The Hollow Core shines, Botanist. And yet... Grogg has left us. Not in shame. In a hurry. With a new crown.",
                   "A toad who loves shiny things, and a stranger who promised him every light in a whole sector...",
                   "If your road leads through that warp gate, look for him. He was a fool, but he was OUR fool.",
               }, "2F", new[]
               {
                   "Grogg came home. He returned every lantern, and he has asked to tend the lily nursery. Imagine that.",
                   "He says a botanist beat him twice and then... forgave him. He did not know what to do with that. So he is learning.",
               });
            P.Npc(Models.Species.Frog, w, new Vector3(-5.6f, 0f, 33.2f), 40f, "Scout Reedly", FrogGreen, new[]
            {
                "Shh! Down! See that hole by the den? That's the bandits' hideout.",
                "They locked the last lantern in a cage up on those rocks. The key's down there with Snagtooth, the Bandit's right hand.",
                "I heard Mudjaw is down there too. Still sulking about getting knocked into next week by that old crow.",
            }, null, new[] { "You cleaned out the WHOLE hideout? I'm writing a song about you. It's mostly croaking." }, false, 0.8f);
            P.Npc(Models.Species.Frog, w, new Vector3(11f, 0f, 23.5f), 220f, "Tadwick", FrogGreen, new[]
            {
                "Psst! I climbed the giant glowshrooms all the way to the top once! There's a lantern up there.",
                "...and a sparkly star-shard even higher. Mom says star-shards are just pretty rocks. Mom is wrong.",
            }, null, null, false, 0.65f);

            PlanetExtras.Glimmermarsh(w);

            // Spread the islands out (they used to overlap into one lumpy blob) and join them with plank bridges.
            Vector3 landing = Vector3.zero, village = new Vector3(0f, 0f, 27f), grove = new Vector3(22f, 0f, 32f), denIsle = new Vector3(0f, 0f, 50f);
            Vector3 fenIsle = new Vector3(23f, 0f, -6f), totemIsle = new Vector3(34f, 0f, -21f), pondIsle = new Vector3(33f, 0f, 9f);
            IslandLayout.Spread(w, new[]
            {
                new IslandLayout.Region(landing, 9f, landing),
                new IslandLayout.Region(new Vector3(0f, 0f, 20f), 10f, village),
                new IslandLayout.Region(new Vector3(15f, 0f, 20f), 6f, grove),
                new IslandLayout.Region(new Vector3(0f, 0f, 37f), 6.5f, denIsle),
                new IslandLayout.Region(new Vector3(-27f, 0f, -2f), 4f, new Vector3(-27f, 0f, -2f)),
                new IslandLayout.Region(new Vector3(20f, 0f, -5f), 7f, fenIsle),
                new IslandLayout.Region(new Vector3(31f, 0f, -14f), 5f, totemIsle),
                new IslandLayout.Region(new Vector3(31f, 0f, 5f), 4.5f, pondIsle),
            }, "Lily Raft", "Lily Pad", "Far Lily Pad", "Bloom");
            Material rope = Mat("Marsh_Rope", new Color(0.55f, 0.47f, 0.33f), 0.1f);
            P.BridgeBetween("Log Bridge", w, landing, 9f, village, 10f, 2.4f, log, rope);
            P.BridgeBetween("Log Bridge 2", w, village, 10f, denIsle, 6.5f, 2.4f, log, rope);
            P.BridgeBetween("Grove Bridge", w, village, 10f, grove, 6f, 2.2f, log, rope);
            P.BridgeBetween("Fen Bridge", w, landing, 9f, fenIsle, 7f, 2.2f, log, rope);
            P.BridgeBetween("Pond Bridge", w, fenIsle, 7f, pondIsle, 4.5f, 2f, log, rope);
            P.CoinLine(w, new Vector3(0f, 0.9f, 10.5f), new Vector3(0f, 0.9f, 15.5f), 3);
            P.CoinLine(w, IslandLayout.RimToward(village, 10f, grove, -1.5f) + Vector3.up * 0.9f, IslandLayout.RimToward(grove, 6f, village, -1.5f) + Vector3.up * 0.9f, 3);
            P.CoinLine(w, IslandLayout.RimToward(landing, 9f, fenIsle, -1.5f) + Vector3.up * 0.9f, IslandLayout.RimToward(fenIsle, 7f, landing, -1.5f) + Vector3.up * 0.9f, 3);
            // The lily raft now crosses the wider channel from the Fen Isle to Totem Isle.
            Transform raft = GameObject.Find("Lily Raft")?.transform;
            if (raft != null)
            {
                Vector3 dir = (totemIsle - fenIsle).normalized;
                Vector3 a = fenIsle + dir * (7f + 1.2f), b = totemIsle - dir * (5f + 1.2f);
                raft.position = new Vector3(a.x, raft.position.y, a.z);
                var so = new UnityEditor.SerializedObject(raft.GetComponent<MovingPlatform>());
                so.FindProperty("offset").vector3Value = new Vector3(b.x - a.x, 0f, b.z - a.z);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -3f), 0f, -6f, sky);
            P.Stage("1-1", "Find the stolen lanterns", 3, "Elder Ribbit lifts the brambles. The Bandit's den is open, north over the bridges!",
                    player, new[] { brambles }, new[] { litLanterns }, new[]
                    {
                        "The frog village! Glimmermarsh is supposed to glow... the Bandit's gang must have done this.",
                        "Talk to the frogs with E and find out what happened. Out here, jump on critters to bop them. J and K are for real fights!",
                    });
            _ = new[] { lantern1, lantern2, lantern3 };
            P.Volume("Volume_Planet_1-1", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 12f, Contrast = 8f, PostExposure = 0.25f, Vignette = 0.25f });
            ArenaKit.Save(scene, Path11);
            Debug.Log($"[Bloom Beyond] 1-1: {P.Coins} coins, {P.Shards} shards");
        }

        // =====================================================================
        // 1-2  CINDER-4: a volcanic canyon running north. Objective: smash 3 boulders.
        //
        //   camp -> boulder 1 -> lava river (stones) -> THE SCORCH PIT (a round fighting pit: waves of ember imps, z 34..62)
        //        -> slag wall + the EMBER PASS door (a 2D fight: magma slimes and Clinker the slag golem)
        //        -> boulder 2 -> lava lake (stones) -> boulder 3 -> lair
        // Boulders are saved (Breakable saveId), so going into the Ember Pass and back keeps your progress.
        // =====================================================================

        /// <summary>Cinder-4's Scorch Pit: a round fighting pit where the canyon bows out (centre z, inner wall radius).</summary>
        private const float PitZ = 48f, PitR = 14f, PitDepth = 0.5f;
        public const string PitFlag = "1-2:pit:scorch";

        public static void BuildCinder4()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("1-2");
            Color sky = new Color(0.45f, 0.22f, 0.22f);
            ArenaKit.Lighting(sky, new Color(0.85f, 0.6f, 0.5f), new Color(0.55f, 0.35f, 0.3f), new Color(0.2f, 0.12f, 0.1f),
                              new Color(1f, 0.8f, 0.62f), 1.25f, new Vector3(38f, -35f, 0f), 30f, 130f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material sand = Mat("Cinder_Sand", new Color(0.62f, 0.42f, 0.32f), 0.15f);
            Material basalt = Mat("Cinder_Basalt", new Color(0.18f, 0.14f, 0.14f), 0.3f);
            Material cliff = Mat("Cinder_Cliff1", new Color(0.45f, 0.26f, 0.2f), 0.1f);
            Material cliff2 = Mat("Cinder_Cliff2", new Color(0.32f, 0.18f, 0.16f), 0.1f);
            Material lava = Glow("Cinder_Lava", new Color(2.6f, 0.8f, 0.15f));
            Material stone = Mat("Cinder_Stone", new Color(0.3f, 0.26f, 0.26f), 0.25f);
            Material tent = Mat("Cinder_Tent", new Color(0.85f, 0.55f, 0.3f), 0.2f);
            Material fire = Glow("Cinder_Fire", new Color(3f, 1.4f, 0.3f));
            Material seal = Glow("Cinder_Seal", new Color(2.2f, 0.6f, 0.15f));
            Material slag = Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f);
            Material ember = Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f));
            var rng = new System.Random(202);
            const float D = 36f;   // Everything past the Scorch Pit sits this much further north.

            // Floors (top y = 0) and lava between them.
            P.Block("Camp Floor", w, new Vector3(0f, 0f, 2f), new Vector3(18f, 2f, 24f), sand);
            P.Block("Canyon Floor 2", w, new Vector3(0f, 0f, 19f), new Vector3(18f, 2f, 10f), sand);
            // Canyon floor either side of the Scorch Pit (the pit itself is a round floor sunk half a metre).
            float pitFloorS = PitZ - Mathf.Sqrt(PitR * PitR - 81f) + 0.8f, pitFloorN = PitZ + Mathf.Sqrt(PitR * PitR - 81f) - 0.8f;
            P.Block("Canyon Floor Pit South", w, new Vector3(0f, 0f, (31f + pitFloorS) / 2f), new Vector3(18f, 2f, pitFloorS - 31f), sand);
            P.Block("Canyon Floor Pit North", w, new Vector3(0f, 0f, (pitFloorN + 67f) / 2f), new Vector3(18f, 2f, 67f - pitFloorN), sand);
            P.Block("Canyon Floor 3", w, new Vector3(0f, 0f, 39.5f + D), new Vector3(18f, 2f, 17f), sand);
            P.Block("Canyon Floor 5", w, new Vector3(0f, 0f, 69f + D), new Vector3(18f, 2f, 22f), sand);
            NoShadow(Prim(PrimitiveType.Cube, "Lava River", w, new Vector3(0f, -0.35f, 27.5f), new Vector3(18f, 0.1f, 7.2f), lava));
            NoShadow(Prim(PrimitiveType.Cube, "Lava Lake", w, new Vector3(0f, -0.35f, 53f + D), new Vector3(18f, 0.1f, 10.2f), lava));
            P.Hazard(w, new Vector3(0f, -1.2f, 27.5f), new Vector3(18f, 1.6f, 7f), "Ouch! Too hot! Use the stepping stones.");
            P.Hazard(w, new Vector3(0f, -1.2f, 53f + D), new Vector3(18f, 1.6f, 10f), "Ouch! Too hot! Use the stepping stones.");
            CreateLight("River Glow", w, new Vector3(0f, 1.5f, 27.5f), LightType.Point, new Color(1f, 0.5f, 0.2f), 4f, 12f);
            CreateLight("Lake Glow", w, new Vector3(0f, 1.5f, 53f + D), LightType.Point, new Color(1f, 0.5f, 0.2f), 4f, 14f);

            // Canyon walls (too tall to climb) and the narrow necks the boulders block.
            float wallLen = 128f, wallMid = -11f + wallLen / 2f;
            // The canyon walls run straight, except where they bow out round the Scorch Pit (z 37..59).
            float pitOpenS = PitZ - Mathf.Sqrt(PitR * PitR - 81f), pitOpenN = PitZ + Mathf.Sqrt(PitR * PitR - 81f);
            void WallZ(int s, float z0, float z1, Material m) => P.Block("Canyon Wall", w, new Vector3(s * 9.75f, 12f, (z0 + z1) / 2f), new Vector3(1.5f, 14f, z1 - z0), m);
            WallZ(1, -11f, pitOpenS, cliff2);
            WallZ(1, pitOpenN, 117f, cliff2);
            // The west wall has a doorway at z 8.5..13.5: the way to the Anvil Crater (PlanetExtras).
            WallZ(-1, -11f, 8.5f, cliff);
            WallZ(-1, 13.5f, pitOpenS, cliff);
            WallZ(-1, pitOpenN, 117f, cliff);
            P.Block("Crater Doorway Lintel", w, new Vector3(-9.75f, 12f, 11f), new Vector3(1.5f, 7f, 5f), cliff);
            P.Label(w, new Vector3(-8.6f, 4.2f, 11f), "To the Anvil Crater", Hud.Gold, 20f);
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = Mathf.Acos(9f / PitR) * Mathf.Rad2Deg;   // where the round wall meets the straight canyon
                const int segs = 6;
                for (int k = 0; k < segs; k++)
                {
                    float a = (-edge + (k + 0.5f) * 2f * edge / segs) * Mathf.Deg2Rad;
                    Vector3 n = new Vector3(s * Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float chord = 2f * (PitR + 0.75f) * Mathf.Sin(edge / segs * Mathf.Deg2Rad);
                    P.Block("Canyon Wall", w, new Vector3(0f, 12f, PitZ) + n * (PitR + 0.75f), new Vector3(1.5f, 14f, chord + 0.7f), s > 0 ? cliff2 : cliff,
                            Mathf.Atan2(-n.z, n.x) * Mathf.Rad2Deg);
                }
                foreach (float z in new[] { 15.5f, 44.5f + D, 71.2f + D })
                    P.Block("Canyon Neck", w, new Vector3(s * 5.5f, 12f, z), new Vector3(7f, 14f, 3f), cliff);
            }
            P.Block("Back Wall", w, new Vector3(0f, 12f, -10.75f), new Vector3(21f, 14f, 1.5f), cliff2);
            P.Block("End Wall", w, new Vector3(0f, 12f, 80.75f + D), new Vector3(21f, 14f, 1.5f), cliff2);

            // The three cracked boulders (they plug the necks). Saved, so a trip into the Ember Pass doesn't undo them.
            P.Boulder(w, new Vector3(0f, 0f, 15.5f), 4.6f, "Cracked boulder", "1-2:boulder1");
            P.Boulder(w, new Vector3(0f, 0f, 44.5f + D), 4.6f, "Cracked boulder", "1-2:boulder2");
            P.Boulder(w, new Vector3(0f, 0f, 71.2f + D), 4.6f, "The last cracked boulder", "1-2:boulder3");

            // The Scorch Raiders' palisade in front of the last boulder (gone once their camp is beaten: a 2D story fight).
            Material palisadeWood = Mat("Cinder_Palisade", new Color(0.35f, 0.2f, 0.12f), 0.15f);
            var palisade = Empty("Raider Palisade (until the Scorch Camp is won)", w, Vector3.zero);
            P.Block("Palisade", palisade.transform, new Vector3(0f, 4.5f, 68.6f + D), new Vector3(18f, 4.5f, 0.8f), palisadeWood);
            for (int i = 0; i < 12; i++)
                Rot(Prim(PrimitiveType.Cylinder, "Stake", palisade.transform, new Vector3(-8.25f + i * 1.5f, 4.9f, 68.6f + D), new Vector3(0.5f, 0.6f, 0.5f), palisadeWood), 0f, 0f, 0f);
            P.Label(palisade.transform, new Vector3(5f, 5.6f, 68f + D), "Raider palisade", Hud.Coral, 20f);
            P.FightDoor(w, new Vector3(-4.5f, 0f, 67.1f + D), 0f, GauntletBuilder.ScorchCamp.Scene, "Storm the Scorch Camp", GauntletBuilder.ScorchFlag,
                        "THE SCORCH CAMP", basalt, ember, palisade);
            P.ReturnSpawn(w, GauntletBuilder.ScorchCamp.ReturnSpawn, new Vector3(-1.5f, 0.1f, 65.2f + D), 0f);

            // Stepping stones over the lava (and a pillar detour to a star-shard).
            P.Disc("Stepping Stone", w, new Vector3(-1.5f, 0.3f, 25.6f), 0.9f, 2f, stone);
            P.Disc("Stepping Stone", w, new Vector3(1.5f, 0.3f, 28.2f), 0.9f, 2f, stone);
            P.Disc("Basalt Pillar", w, new Vector3(4.2f, 1.2f, 26.5f), 0.8f, 3f, basalt);
            P.Disc("Basalt Pillar", w, new Vector3(6.6f, 2.4f, 28.6f), 0.8f, 4.2f, basalt);
            P.Shard(w, new Vector3(6.6f, 3.4f, 28.6f));
            P.Disc("Stepping Stone", w, new Vector3(2f, 0.3f, 49.6f + D), 0.9f, 2f, stone);
            P.Disc("Stepping Stone", w, new Vector3(-1f, 0.6f, 52.6f + D), 0.9f, 2.3f, stone);
            P.Disc("Stepping Stone", w, new Vector3(2f, 0.9f, 55.6f + D), 0.9f, 2.6f, stone);

            // Camp: tents, a campfire, and ledges up the west wall to a star-shard.
            foreach (Vector3 tp in new[] { new Vector3(5f, 0f, 3f), new Vector3(-4.5f, 0f, 9.5f), new Vector3(5.5f, 0f, 10f) })
            {
                // The modeled Rock Nomad yurt (Kit_Cinder House), door to the campfire; primitives only as a fallback.
                Vector3 face = (new Vector3(0f, 0f, 6f) - tp).normalized;
                GameObject yurt = EnvironmentDresser.PlaceKitPiece("Cinder", "House", 0, w, tp, Mathf.Atan2(-face.x, -face.z) * Mathf.Rad2Deg, 0.8f);
                if (yurt != null)
                {
                    yurt.name = "Tent";
                    var yc = yurt.AddComponent<CapsuleCollider>();
                    yc.center = new Vector3(0f, 1.2f, 0f); yc.radius = 1.6f; yc.height = 3.2f;
                    continue;
                }
                P.Solid(PrimitiveType.Cylinder, "Tent", w, tp + Vector3.up * 0.9f, new Vector3(2.6f, 0.9f, 2.6f), tent);
                Prim(PrimitiveType.Sphere, "Tent Top", w, tp + Vector3.up * 1.8f, new Vector3(2.6f, 1.6f, 2.6f), tent);
            }
            P.Solid(PrimitiveType.Cylinder, "Fire Ring", w, new Vector3(0f, 0.15f, 6f), new Vector3(1.4f, 0.15f, 1.4f), stone);
            NoShadow(Prim(PrimitiveType.Sphere, "Campfire", w, new Vector3(0f, 0.55f, 6f), new Vector3(0.6f, 0.8f, 0.6f), fire));
            CreateLight("Campfire Light", w, new Vector3(0f, 1.2f, 6f), LightType.Point, new Color(1f, 0.6f, 0.3f), 4f, 9f);
            P.Block("Wall Ledge", w, new Vector3(-7.6f, 1.2f, 0f), new Vector3(2.2f, 1.2f, 2.2f), basalt);
            P.Block("Wall Ledge", w, new Vector3(-7.6f, 2.4f, 3f), new Vector3(2.2f, 2.4f, 2.2f), basalt);
            P.Block("Wall Ledge", w, new Vector3(-7.6f, 3.6f, 6f), new Vector3(2.2f, 3.6f, 2.2f), basalt);
            P.Shard(w, new Vector3(-7.6f, 4.6f, 6f));

            // ---- THE SCORCH PIT (the middle of the canyon): a round fighting pit, waves of ember imps ----
            BuildScorchPit(w, stone, basalt, ember, fire, slag, palisadeWoodFor: Mat("Cinder_Palisade", new Color(0.35f, 0.2f, 0.12f), 0.15f));
            P.Checkpoint(w, new Vector3(-6f, 0f, 31.8f), 0f);

            // ---- The slag wall and the Ember Pass (a 2D fight) ----
            const float slagZ = 65.5f;
            var slagWall = Empty("Slag Wall (until the Ember Pass is won)", w, Vector3.zero);
            P.Block("Slag", slagWall.transform, new Vector3(0f, 14f, slagZ), new Vector3(18f, 14f, 1.2f), slag);
            for (int i = 0; i < 7; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Glowing Seam", slagWall.transform, new Vector3(-7.5f + i * 2.5f, 1.5f + (i % 3) * 2.2f, slagZ - 0.62f), new Vector3(0.12f, 1.6f, 0.04f), ember), 0f, 0f, i % 2 == 0 ? 20f : -25f));
            NoShadow(Prim(PrimitiveType.Sphere, "Pass Mouth", slagWall.transform, new Vector3(0f, 1.7f, slagZ - 0.63f), new Vector3(3.4f, 3.6f, 0.1f), Mat("Cinder_Dark", new Color(0.04f, 0.02f, 0.02f), 0f)));
            CreateLight("Pass Glow", slagWall.transform, new Vector3(0f, 2f, slagZ - 2f), LightType.Point, new Color(1f, 0.45f, 0.15f), 3f, 8f);
            var passDoor = Empty("Ember Pass Door", w, new Vector3(0f, 0f, slagZ - 1.1f));
            var passBox = passDoor.AddComponent<BoxCollider>();
            passBox.isTrigger = true;
            passBox.center = new Vector3(0f, 1.5f, 0f);
            passBox.size = new Vector3(3.5f, 3f, 1.6f);
            P.Label(passDoor.transform, new Vector3(0f, 4.4f, 0f), "THE EMBER PASS", Hud.Coral, 30f);
            Add<FightDoor>(passDoor, so =>
            {
                Prop(so, "fightScene").stringValue = Core.Levels.EmberPassScene;
                Prop(so, "action").stringValue = "Enter the Ember Pass";
                Prop(so, "doneFlag").stringValue = Level.EmberPass.DoneFlag;
                Refs(so, "hideWhenDone", new Object[] { slagWall });
            });
            P.Checkpoint(w, new Vector3(-6f, 0f, 64f), 0f);
            Add<ExploreSpawn>(Empty("Spawn: back from the Ember Pass", w, new Vector3(0f, 0.1f, 67.8f), 0f), so => Prop(so, "id").stringValue = EmberPassBuilder.AfterPassSpawn);

            // The lair: a cave in the end wall, sealed with glowing magma rock until all boulders are smashed.
            float lairZ = 80f + D;
            NoShadow(Prim(PrimitiveType.Sphere, "Lair Mouth", w, new Vector3(0f, 2f, lairZ), new Vector3(5f, 5f, 1f), Mat("Cinder_Dark", new Color(0.04f, 0.02f, 0.02f), 0f)));
            var magmaSeal = Empty("Magma Seal (sealed)", w, new Vector3(0f, 0f, lairZ - 1.4f));
            var sc = magmaSeal.AddComponent<BoxCollider>();
            sc.center = new Vector3(0f, 2f, 0f);
            sc.size = new Vector3(5f, 4f, 0.8f);
            for (int i = 0; i < 6; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Seal Rock", magmaSeal.transform, new Vector3(-1.6f + (i % 3) * 1.6f, 0.8f + (i / 3) * 1.6f, 0f), Vector3.one * 1.6f, seal));
            P.Gate(w, new Vector3(0f, 0f, lairZ - 2f), 0f, "Arena_1-2_MagmaBeetle", "Enter the Magma Beetle's lair", "Sealed with magma... Smash the 3 boulders first.",
                   "MAGMA BEETLE'S LAIR", Hud.Coral);

            // Decor: a few hand-placed basalt boulders and burnt trees along the walls (instead of a line of grey balls),
            // embers, the volcano far away.
            P.Tree("Charred", w, new Vector3(7.4f, 0f, -6.5f), 40f, 0.9f);
            P.Rock("Basalt1", w, new Vector3(-7.4f, 0f, 17.6f), 120f, 0.9f);
            P.Rock("Basalt0", w, new Vector3(7.5f, 0f, 17.4f), 10f, 1f);
            P.Tree("Charred", w, new Vector3(-7.5f, 0f, 22.5f), 200f, 0.8f);
            P.Rock("Basalt1", w, new Vector3(7.3f, 0f, 70.8f), 260f, 0.8f);
            P.Tree("Charred", w, new Vector3(-7.4f, 0f, 77f), 310f, 1f);
            P.Rock("Basalt0", w, new Vector3(7.5f, 0f, 96f), 70f, 1.1f);
            P.Rock("Basalt1", w, new Vector3(-7.3f, 0f, 110f), 150f, 0.9f);
            for (int i = 0; i < 6; i++)
                NoShadow(Prim(PrimitiveType.Cylinder, "Volcano", w, new Vector3(30f, i * 6f, 150f), new Vector3(80f - i * 12f, 3f, 80f - i * 12f), cliff2));
            NoShadow(Prim(PrimitiveType.Sphere, "Crater Glow", w, new Vector3(30f, 33f, 150f), new Vector3(12f, 4f, 12f), lava));
            Particles("Embers", w, new Vector3(0f, 1f, wallMid), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(16f, 1f, wallLen - 6f), 30f, 5f, 0.12f, 1.4f, true);

            P.Checkpoint(w, new Vector3(-2f, 0f, 20f), 0f);
            P.Checkpoint(w, new Vector3(-2f, 0f, 47f + D), 0f);
            P.Checkpoint(w, new Vector3(-2f, 0f, 61f + D), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 6f), 3f, 6);
            P.CoinLine(w, new Vector3(0f, 0.8f, 18f), new Vector3(0f, 0.8f, 22f), 3);
            P.Coin(w, new Vector3(-1.5f, 1.3f, 25.6f));
            P.Coin(w, new Vector3(1.5f, 1.3f, 28.2f));
            P.CoinLine(w, new Vector3(0f, 0.8f, 32f + D), new Vector3(0f, 0.8f, 41f + D), 4);
            P.Coin(w, new Vector3(2f, 1.3f, 49.6f + D));
            P.Coin(w, new Vector3(-1f, 1.6f, 52.6f + D));
            P.Coin(w, new Vector3(2f, 1.9f, 55.6f + D));
            P.CoinLine(w, new Vector3(0f, 0.8f, 59f + D), new Vector3(0f, 0.8f, 68f + D), 5);
            P.CoinLine(w, new Vector3(-1.5f, 0.8f, 75f + D), new Vector3(1.5f, 0.8f, 75f + D), 2);

            P.Ship(w, new Vector3(-5f, 0f, -6.5f), 20f);
            P.Later(P.Npc(Models.Species.Nomad, w, new Vector3(2.5f, 0f, 9f), 200f, "Elder Grumblestone", Hud.Gold, new[]
            {
                "Weeeelcome... traveler... I am... Grumblestone.",
                "A rockslide... blocks... our canyon. Three... cracked... boulders.",
                "Stomp them... jump on their... little heads. Then the canyon... is ours... again.",
                "In the middle... the Raiders' fighting pit. And past it... the Beetle's golem... Clinker... guards the pass.",
                "Beyond the last boulder... the Magma Beetle... sits on our Power Core... like... an egg.",
            }, new[]
            {
                "The canyon... breathes... again. Go... carefully.",
                "The beetle... rolls. Jump... over it. When it hits... the wall... it gets dizzy. Strike... its glowing tail.",
            }, new[] { "Our canyon... is warm... and safe. Thank you... small... one." }, false, 1.2f),
               "F", new[]
               {
                   "Strange... wind... from the warp gate. It smells of... leaves. And... rot.",
                   "Toads... came through... our canyon. Carrying... sacks. They said... 'tax'. We said... 'no'. Slowly.",
               }, "2F", new[] { "Two... sectors... green. You... are... very... busy. Sit. Have... a warm... rock." });
            P.Npc(Models.Species.Nomad, w, new Vector3(-3f, 0f, 2f), 120f, "Kiln", NomadOrange, new[]
            {
                "Grandpa Grumblestone takes forever to say anything. I'm Kiln! I talk fast!",
                "Don't touch the lava. Seriously. It's lava. Hop on the stepping stones instead.",
                "Oh, and there are ledges on the wall behind me. I bet there's something shiny up top!",
            }, null, new[] { "You beat the beetle?! I'm telling EVERYONE. Fast!" }, false, 0.7f);
            P.Npc(Models.Species.Nomad, w, new Vector3(5.5f, 0f, 31.9f), 200f, "Flint", NomadOrange, new[]
            {
                "Ahead... the Scorch Pit. The Raiders... dug it... for sport. Imps... in... you... out. If you can.",
                "Step in... and fire... closes the way. Pop... every wave... and it opens again.",
                "There's a chest... at the far end. Raider loot. And up... on the basalt columns... something sparkly.",
                "Past the pit... the Ember Pass. Clinker... lives there. Big. Rocky. Rude.",
            }, null, new[] { "You emptied... the pit? The Raiders... will need... new imps. Hehe." }, false, 0.9f);
            P.Npc(Models.Species.Nomad, w, new Vector3(-4f, 0f, 37f + D), 90f, "Pebble", NomadOrange, new[]
            {
                "You... beat Clinker? And came out... of the pit? Hmmm... impressive.",
                "That boulder... has cracks... Hit it... three times... I think...",
            });
            P.Npc(Models.Species.Nomad, w, new Vector3(4f, 0f, 64f + D), 250f, "Old Basalt", NomadOrange, new[]
            {
                "I hear... rolling... ahead. Big... rolling...",
                "And shouting. The Scorch Raiders... built a wall... in front of... the last boulder. The Beetle... pays them... in warm rocks.",
                "Their camp... is through... that door. Their captain... Cinderclaw... swings... three times. Count... carefully.",
            }, null, new[] { "No more... rolling. Only... resting. Ahhh." });

            PlanetExtras.Cinder4(w);
            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -4f), 0f, -6f, sky);
            P.Stage("1-2", "Smash the boulders blocking the canyon", 3, "The canyon is clear! The Magma Beetle's lair lies at its end.",
                    player, new[] { magmaSeal }, new GameObject[0], new[]
                    {
                        "Cinder-4. Surface temperature: spicy.",
                        "The rock nomads' canyon is blocked. And lava is a no-touch zone: it sends you back to the last checkpoint.",
                        "My scans show a fighting pit in the middle of the canyon, full of ember imps, and something big past it. Stay sharp!",
                    });
            P.Volume("Volume_Planet_1-2", new Look { Bloom = 0.8f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 10f, PostExposure = 0.1f, Vignette = 0.25f });
            ArenaKit.Save(scene, Path12);
            Debug.Log($"[Bloom Beyond] 1-2: {P.Coins} coins, {P.Shards} shards");
        }

        /// <summary>
        /// The Scorch Pit: where the canyon bows out into a ring, the Scorch Raiders dug a fighting pit. Step down into
        /// it and walls of fire close both ways; pop three waves of ember imps (3D fists, ki, stomps) and the fire drops,
        /// the Raiders' prize chest unlocks. Basalt columns on the east side climb to the third star-shard.
        /// </summary>
        private static void BuildScorchPit(Transform w, Material stone, Material basalt, Material ember, Material fire, Material slag, Material palisadeWoodFor)
        {
            Transform pit = Empty("The Scorch Pit", w, Vector3.zero).transform;
            Vector3 c = new Vector3(0f, 0f, PitZ);
            float floorY = -PitDepth;
            Material ash = Mat("Cinder_PitAsh", new Color(0.36f, 0.27f, 0.23f), 0.1f);
            Material cloth = Mat("Cinder_RaiderCloth", new Color(0.62f, 0.16f, 0.1f), 0.15f);
            Material clothTrim = Mat("Cinder_RaiderTrim", new Color(0.95f, 0.72f, 0.3f), 0.4f);
            Material crack = Glow("Cinder_PitCrack", new Color(1.5f, 0.42f, 0.08f));   // dim embers in the floor, not neon tape

            // The sunken floor (a disc just reaching under the round wall) and a ring of stone steps up to each canyon mouth.
            P.Disc("Pit Arena", pit, c + Vector3.up * floorY, PitR + 0.6f, 1.2f, ash);
            for (int s = -1; s <= 1; s += 2)
            {
                float mouth = PitZ + s * (Mathf.Sqrt(PitR * PitR - 81f) - 0.8f);   // the canyon floor's edge
                P.Block("Pit Step", pit, new Vector3(0f, -0.25f, mouth - s * 0.55f), new Vector3(8f, 0.6f, 1.1f), stone);
            }
            // A dais in the middle with glowing scorch cracks radiating out of it.
            P.Disc("Pit Dais", pit, c + Vector3.up * (floorY + 0.18f), 2.6f, 0.4f, basalt);
            NoShadow(Prim(PrimitiveType.Cylinder, "Dais Ring", pit, c + Vector3.up * (floorY + 0.19f), new Vector3(3.6f, 0.012f, 3.6f), crack));
            NoShadow(Prim(PrimitiveType.Cylinder, "Dais Ring Inner", pit, c + Vector3.up * (floorY + 0.2f), new Vector3(3.3f, 0.012f, 3.3f), basalt));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + (i % 2) * 11f;
                float len = 3.2f + (i % 3) * 1.6f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Scorch Crack", pit, c + dir * (2.7f + len / 2f) + Vector3.up * (floorY + 0.012f), new Vector3(0.04f + (i % 2) * 0.03f, 0.02f, len), crack), 0f, a + (i % 3 - 1) * 6f, 0f));
            }

            // Tiered stone benches round the wall (the Raiders watch from here), broken where the canyon comes in.
            float edge = Mathf.Acos(9f / PitR) * Mathf.Rad2Deg;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 6; k++)
                {
                    float a = (-edge + 6f + (k + 0.5f) * (2f * edge - 12f) / 6f) * Mathf.Deg2Rad;
                    Vector3 n = new Vector3(s * Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float yaw = Mathf.Atan2(-n.z, n.x) * Mathf.Rad2Deg;
                    P.Block("Pit Bench", pit, c + n * (PitR - 0.7f) + Vector3.up * (floorY + 0.55f), new Vector3(1.3f, 0.55f, 3.6f), stone, yaw);
                    P.Block("Pit Bench", pit, c + n * (PitR - 0.15f) + Vector3.up * (floorY + 1.1f), new Vector3(0.9f, 1.1f, 3.8f), basalt, yaw);
                }

            // Braziers (stone bowls of fire) and the Raiders' banners on poles.
            Material bowlMat = Mat("Cinder_Brazier", new Color(0.2f, 0.17f, 0.16f), 0.4f, null, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i < 3 ? -edge * 0.75f + i * edge * 0.75f : 180f - edge * 0.75f + (i - 3) * edge * 0.75f) * Mathf.Deg2Rad;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (PitR - 2.1f) + Vector3.up * floorY;
                P.Solid(PrimitiveType.Cylinder, "Brazier Stand", pit, p + Vector3.up * 0.55f, new Vector3(0.28f, 0.55f, 0.28f), bowlMat);
                Prim(PrimitiveType.Cylinder, "Brazier Bowl", pit, p + Vector3.up * 1.18f, new Vector3(0.9f, 0.12f, 0.9f), bowlMat);
                NoShadow(Prim(PrimitiveType.Sphere, "Brazier Fire", pit, p + Vector3.up * 1.42f, new Vector3(0.5f, 0.55f, 0.5f), ember));
                if (i % 2 == 0)
                {
                    Vector3 bp = c + new Vector3(Mathf.Cos(a + 0.22f), 0f, Mathf.Sin(a + 0.22f)) * (PitR - 1.2f) + Vector3.up * (floorY + 1.1f);
                    Prim(PrimitiveType.Cylinder, "Banner Pole", pit, bp + Vector3.up * 2.2f, new Vector3(0.12f, 2.2f, 0.12f), palisadeWoodFor);
                    var flag = Prim(PrimitiveType.Cube, "Raider Banner", pit, bp + new Vector3(0f, 3.4f, 0f), new Vector3(1.1f, 1.9f, 0.04f), cloth);
                    flag.transform.rotation = Quaternion.LookRotation(new Vector3(c.x - bp.x, 0f, c.z - bp.z).normalized);
                    flag.transform.position += flag.transform.forward * 0.1f + flag.transform.right * 0.55f;
                    var trim = Prim(PrimitiveType.Cube, "Banner Sigil", flag.transform, new Vector3(0f, 0.08f, -0.6f), new Vector3(0.45f, 0.28f, 0.4f), clothTrim);
                    trim.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }
            CreateLight("Pit Fire Light", pit, c + new Vector3(0f, 4f, 0f), LightType.Point, new Color(1f, 0.55f, 0.25f), 3.5f, 20f);
            Particles("Pit Embers", pit, c + Vector3.up * 0.5f, ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(20f, 1f, 20f), 18f, 5f, 0.12f, 1.4f, true);

            // The walls of fire across both canyon mouths (off until a round starts).
            var walls = new GameObject[2];
            for (int s = -1; s <= 1; s += 2)
            {
                float z = PitZ + s * (Mathf.Sqrt(PitR * PitR - 81f) - 0.2f);
                var fw = Empty(s < 0 ? "Fire Wall South" : "Fire Wall North", pit, new Vector3(0f, 0f, z));
                var box = fw.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 2.5f, 0f); box.size = new Vector3(18f, 5f, 0.8f);
                for (int i = 0; i < 15; i++)
                {
                    float x = -8.4f + i * 1.2f, h = 1.6f + ((i * 7) % 5) * 0.35f;
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Flame", fw.transform, new Vector3(x, h / 2f, 0f), new Vector3(0.7f, h, 0.12f), fire), 0f, 0f, ((i * 13) % 9 - 4) * 2.5f));
                    NoShadow(Prim(PrimitiveType.Sphere, "Flame Tip", fw.transform, new Vector3(x + 0.1f, h + 0.1f, 0f), new Vector3(0.5f, 0.8f, 0.1f), ember));
                }
                Particles("Fire Wall Sparks", fw.transform, new Vector3(0f, 0.5f, 0f), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(17f, 0.5f, 0.6f), 40f, 3f, 0.15f, 3f, false);
                CreateLight("Fire Wall Glow", fw.transform, new Vector3(0f, 2f, -s * 1.5f), LightType.Point, new Color(1f, 0.5f, 0.2f), 3f, 10f);
                fw.SetActive(false);
                walls[(s + 1) / 2] = fw;
            }

            // The prize chest on the far side, locked until the pit is cleared.
            TreasureChest prize = PlanetExtras.Chest(pit, c + new Vector3(0f, floorY, 9.6f), 180f, "1-2:chest:pit", 30, true, "The Raiders' prize. Win the Scorch Pit to open it.", "Raider prize chest");
            // East side: basalt columns climbing to the third star-shard.
            float[] hs = { 0.9f, 1.9f, 2.9f, 3.9f };
            Vector3[] at = { new Vector3(9.6f, 0f, PitZ - 3.6f), new Vector3(11.4f, 0f, PitZ - 1.6f), new Vector3(11.9f, 0f, PitZ + 0.9f), new Vector3(10.6f, 0f, PitZ + 3.2f) };
            for (int i = 0; i < hs.Length; i++)
                P.Disc("Basalt Column", pit, at[i] + Vector3.up * (floorY + hs[i]), 0.75f, hs[i] + 0.3f, basalt);
            P.Shard(pit, at[3] + Vector3.up * (floorY + hs[3] + 1f));
            P.CoinRing(pit, c + Vector3.up * (floorY + 0.9f), 6f, 5);

            var arena = Empty("Scorch Pit Arena", pit, c + Vector3.up * floorY).AddComponent<CritterArena>();
            var spawnPts = new Vector3[6];
            for (int i = 0; i < 6; i++) spawnPts[i] = Quaternion.Euler(0f, 30f + i * 60f, 0f) * Vector3.forward * 8.5f + Vector3.up * 0.05f;
            arena.Setup(PitFlag, "The Scorch Pit", PitR, ExploreCritter.Kind.Imp, new[] { 3, 4, 5 }, spawnPts, walls, prize, new Color(3f, 1.2f, 0.3f));
            P.Label(pit, new Vector3(0f, 4.4f, PitZ - 10.4f), "THE SCORCH PIT", Hud.Coral, 26f);
        }

        // =====================================================================
        // 1-3  WHISPER-RING: floating cloud islands. Objective: ring the 3 great wind chimes.
        //
        //            (north isle D, chime 3)
        //   (west C, chime 2)  (landing A)  (east B, chime 1)
        //                         |  rainbow bridge (appears when all 3 ring)
        //                    (Storm-Crow's nest N)
        // =====================================================================

        public static void BuildWhisperRing()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("1-3");
            Color sky = new Color(0.55f, 0.75f, 0.97f);
            ArenaKit.Lighting(sky, new Color(0.9f, 0.92f, 1f), new Color(0.72f, 0.78f, 0.88f), new Color(0.6f, 0.6f, 0.7f),
                              new Color(1f, 0.96f, 0.88f), 1.3f, new Vector3(50f, 25f, 0f), 40f, 170f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material grass = Mat("Ring_Grass", new Color(0.5f, 0.8f, 0.55f), 0.2f);
            Material stone = Mat("Ring_Stone", new Color(0.78f, 0.76f, 0.85f), 0.3f);
            Material cloud = Mat("Cloud_White", new Color(0.97f, 0.97f, 1f), 0.1f);
            Material cloudShade = Mat("Cloud_Shade", new Color(0.82f, 0.86f, 0.97f), 0.1f);
            Material leaves = Mat("Ring_Leaves", new Color(0.95f, 0.6f, 0.75f), 0.2f);
            Material trunk = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            Material twig = Mat("Ring_Twig", new Color(0.35f, 0.25f, 0.2f), 0.2f);
            var rng = new System.Random(303);

            // The sea of clouds far below (fall and the wind carries you back).
            NoShadow(Prim(PrimitiveType.Cube, "Cloud Sea", w, new Vector3(0f, -16f, 0f), new Vector3(400f, 1f, 400f), cloud));
            for (int i = 0; i < 40; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Cloud Billow", w, new Vector3((float)rng.NextDouble() * 160f - 80f, -15.5f, (float)rng.NextDouble() * 160f - 80f),
                    new Vector3(18f, 5f, 14f), i % 2 == 0 ? cloud : cloudShade));

            // Islands.
            P.Island("Landing Isle", w, Vector3.zero, 8f, grass, stone, 0.8f);
            P.Island("East Isle", w, new Vector3(24.5f, 3.2f, 0f), 5f, grass, stone, 0.8f);
            P.Island("West Isle", w, new Vector3(-23f, 5f, 10f), 5f, grass, stone, 0.8f);
            P.Island("North Isle", w, new Vector3(0f, 6.2f, 27.5f), 5f, grass, stone, 0.8f);
            P.Island("Nest Isle", w, new Vector3(0f, 4f, -30f), 7f, grass, stone, 0.8f);

            // Cloud stepping puffs (solid).
            void Puff(Vector3 top, float r, bool coin)
            {
                P.Disc("Cloud Puff", w, top, r, 0.5f, cloud);
                NoShadow(Prim(PrimitiveType.Sphere, "Puff", w, top + Vector3.down * 0.35f, new Vector3(r * 2.2f, 0.9f, r * 2.2f), cloudShade));
                if (coin) P.Coin(w, top + Vector3.up * 1.0f);
            }
            Puff(new Vector3(10.8f, 0.6f, 0.5f), 1.6f, true);
            Puff(new Vector3(14.6f, 1.6f, 2.5f), 1.6f, true);
            Puff(new Vector3(18.4f, 2.6f, 1f), 1.6f, true);
            Puff(new Vector3(-10.8f, 1f, 1.5f), 1.6f, true);
            Puff(new Vector3(-14f, 2.4f, 4.2f), 1.5f, true);
            Puff(new Vector3(-17.2f, 3.8f, 7f), 1.5f, true);
            Puff(new Vector3(0.5f, 1f, 10.8f), 1.6f, true);
            Puff(new Vector3(3.5f, 2.4f, 14.2f), 1.5f, true);
            Puff(new Vector3(0.8f, 3.8f, 17.6f), 1.5f, true);
            Puff(new Vector3(-2.2f, 5.2f, 21f), 1.5f, true);
            // Star-shard clouds: far off the east isle, up above the north isle, and hidden under the landing isle.
            Puff(new Vector3(33.2f, 3.5f, 4f), 1.1f, false);
            P.Shard(w, new Vector3(33.2f, 4.5f, 4f));
            Puff(new Vector3(4.5f, 7.6f, 30.5f), 1.2f, false);
            Puff(new Vector3(6.8f, 9f, 27.6f), 1.2f, false);
            P.Shard(w, new Vector3(6.8f, 10f, 27.6f));
            Puff(new Vector3(-6.5f, -1.8f, -9.2f), 1.5f, false);
            P.Shard(w, new Vector3(-6.5f, -0.9f, -9.2f));

            // The three great wind chimes (each plays its own little tune).
            P.WindChime(w, new Vector3(26f, 3.2f, 1.5f), 270f, new[] { 1f, 1.26f, 1.5f });
            P.WindChime(w, new Vector3(-24.5f, 5f, 11.5f), 90f, new[] { 0.89f, 1.12f, 1.33f });
            P.WindChime(w, new Vector3(1.5f, 6.2f, 29.5f), 180f, new[] { 1.5f, 1.26f, 2f });

            // The Squall (the Storm-Crow's band) locked each chime in a storm cage. Each cage opens when you beat
            // the band member whose stage is next to it (a 2D story fight behind each door).
            Material stormBars = Glow("Ring_StormBars", new Color(1.4f, 1.1f, 2.8f));
            Material stageFrame = Mat("Ring_StageFrame", new Color(0.3f, 0.25f, 0.4f), 0.4f);
            Material stageGlow = Glow("Ring_StageGlow", new Color(1.6f, 1.2f, 2.8f));
            GameObject eastCage = P.Cage(w, "Storm Cage East (until the Belfry is won)", new Vector3(26f, 3.2f, 1.5f), 1.6f, 3.6f, stormBars, "Storm cage");
            GameObject westCage = P.Cage(w, "Storm Cage West (until the Gallery is won)", new Vector3(-24.5f, 5f, 11.5f), 1.6f, 3.6f, stormBars, "Storm cage");
            GameObject northCage = P.Cage(w, "Storm Cage North (until the Overture is won)", new Vector3(1.5f, 6.2f, 29.5f), 1.6f, 3.6f, stormBars, "Storm cage");
            P.FightDoor(w, new Vector3(24.5f, 3.2f, -3.6f), 0f, GauntletBuilder.Belfry.Scene, "Climb to the Belfry", GauntletBuilder.BelfryFlag, "THE BELFRY", stageFrame, stageGlow, eastCage);
            P.FightDoor(w, new Vector3(-23.5f, 5f, 6.4f), 0f, GauntletBuilder.Gallery.Scene, "Enter the Echo Gallery", GauntletBuilder.GalleryFlag, "THE ECHO GALLERY", stageFrame, stageGlow, westCage);
            P.FightDoor(w, new Vector3(2.8f, 6.2f, 24.6f), 0f, GauntletBuilder.Overture.Scene, "Crash the Overture Stage", GauntletBuilder.OvertureFlag, "THE OVERTURE STAGE", stageFrame, stageGlow, northCage);
            P.ReturnSpawn(w, GauntletBuilder.Belfry.ReturnSpawn, new Vector3(25f, 3.3f, -1.6f), 0f);
            P.ReturnSpawn(w, GauntletBuilder.Gallery.ReturnSpawn, new Vector3(-24.5f, 5.1f, 8.3f), 0f);
            P.ReturnSpawn(w, GauntletBuilder.Overture.ReturnSpawn, new Vector3(1.5f, 6.3f, 26.4f), 0f);

            // The Rainbow Bridge to the nest: appears once all three chimes ring.
            var bridge = Empty("Rainbow Bridge (after the objective)", w, Vector3.zero);
            Color[] bands = { new Color(2.4f, 0.9f, 1.4f), new Color(2.6f, 2f, 0.6f), new Color(0.7f, 2.4f, 1.6f) };
            for (int i = 0; i < 3; i++)
                P.Ramp("Rainbow Band", bridge.transform, new Vector3(-1f + i, 0f, -7.4f), new Vector3(-1f + i, 4f, -23.4f), 1f, Glow($"Ring_Rainbow{i}", bands[i]), 0.3f);
            P.CoinLine(bridge.transform, new Vector3(0f, 1.6f, -11f), new Vector3(0f, 3.6f, -19f), 3);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Cylinder, "Bridge Anchor", w, new Vector3(s * 2f, 0.6f, -7f), new Vector3(0.5f, 0.6f, 0.5f), stone);
            P.Label(w, new Vector3(0f, 1.8f, -7.2f), "Rainbow Bridge: appears when all 3 chimes ring", Hud.Lavender, 14f);

            // The Storm-Crow's nest: a big ring of twigs.
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.Sin(a) - 1f) < 0.12f) continue;   // Leave a gap at the front.
                Vector3 p = new Vector3(Mathf.Cos(a) * 3.2f, 4.5f, -33f + Mathf.Sin(a) * 2.2f);
                Rot(P.Solid(PrimitiveType.Cylinder, "Twig", w, p, new Vector3(0.4f, 1.6f, 0.4f), twig), 0f, -a * Mathf.Rad2Deg, 80f);
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Storm Cloud", w, new Vector3(0f, 12f, -36f), new Vector3(14f, 4f, 8f), Mat("Ring_StormCloud", new Color(0.35f, 0.35f, 0.5f), 0.1f)));
            P.Gate(w, new Vector3(0f, 4f, -31f), 180f, "Arena_1-3_StormCrow", "Challenge the Storm-Crow", "The nest... Ring the 3 chimes to raise the bridge.",
                   "STORM-CROW'S NEST", Hud.Coral);

            // Trees and the giant ring in the sky.
            foreach (Vector3 tp in new[] { new Vector3(-5f, 0f, 3f), new Vector3(5.5f, 0f, -3f), new Vector3(22f, 3.2f, -2.5f), new Vector3(-21f, 5f, 7f), new Vector3(-2f, 6.2f, 30f), new Vector3(4f, 4f, -33f) })
            {
                // The hero blossom tree (Kit_Props); a sphere on a stick only as a fallback.
                if (P.Tree("Blossom", w, tp, tp.x * 37f + tp.z * 11f, 0.72f) != null) continue;
                P.Solid(PrimitiveType.Cylinder, "Trunk", w, tp + Vector3.up * 1f, new Vector3(0.35f, 1f, 0.35f), trunk);
                Prim(PrimitiveType.Sphere, "Leaves", w, tp + Vector3.up * 2.5f, new Vector3(2.2f, 1.8f, 2.2f), leaves);
            }
            Material bead = Glow("Ring_Bead", new Color(2.4f, 2.2f, 2.8f));
            for (int i = 0; i < 72; i++)
            {
                float a = i / 72f * Mathf.PI * 2f;
                // High and far: a ring of light across the sky, never dipping down among the islands.
                NoShadow(Prim(PrimitiveType.Sphere, "Ring Bead", w, new Vector3(Mathf.Cos(a) * 170f, 62f + Mathf.Sin(a) * 18f, 70f + Mathf.Sin(a) * 110f), Vector3.one * 3.6f, bead));
            }

            P.Rock("Marble1", w, new Vector3(27.6f, 3.2f, -2.2f), 40f, 0.8f);
            P.Rock("Marble0", w, new Vector3(-26.6f, 5f, 8f), 210f, 0.75f);
            P.Rock("Marble0", w, new Vector3(5.2f, 4f, -26.4f), 110f, 0.9f);

            // ---- The little islands: five you can reach, each with something to find ----
            Material frameGold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            // Range Islet (north-east of the landing): the wind knights' old target range.
            P.Island("Range Islet", w, new Vector3(11f, 2f, 13.5f), 3.4f, grass, stone, 0.8f);
            Puff(new Vector3(7.6f, 0.9f, 8.6f), 1.4f, true);
            PlanetExtras.Lore(w, new Vector3(11.9f, 2f, 13.6f), 217f, "The Wind Knights' Range", new Color(0.7f, 0.9f, 1f),
                "Every wind knight trained here: face a target, flick your ki (E), and never miss twice.", "(The targets still stand. Light them all.)");
            // Lookout Islet (up from the range): a chest and an old brass telescope pointed at the far tree.
            Puff(new Vector3(12.6f, 3.3f, 18.4f), 1.3f, true);
            Puff(new Vector3(13.5f, 4.6f, 21f), 1.3f, true);
            P.Island("Lookout Islet", w, new Vector3(14.5f, 5.9f, 23.5f), 2.7f, grass, stone, 0.8f);
            P.Tree("Blossom", w, new Vector3(15.4f, 5.9f, 24.7f), 80f, 0.55f);
            PlanetExtras.Chest(w, new Vector3(13.2f, 5.9f, 24.1f), 200f, "1-3:chest:lookout", 15, false, null, "Lookout chest");
            Transform scope = Empty("Telescope", w, new Vector3(15.6f, 5.9f, 22.6f), 40f).transform;
            for (int i = 0; i < 3; i++)
            {
                var leg = Prim(PrimitiveType.Cylinder, "Tripod Leg", scope, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.55f, 0.18f), new Vector3(0.05f, 0.58f, 0.05f), trunk);
                leg.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(-16f, 0f, 0f);
            }
            Rot(Prim(PrimitiveType.Cylinder, "Scope Tube", scope, new Vector3(0f, 1.2f, 0.15f), new Vector3(0.16f, 0.5f, 0.16f), frameGold), 70f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Scope Lens", scope, new Vector3(0f, 1.37f, 0.62f), new Vector3(0.22f, 0.05f, 0.22f), Glow("Ring_Lens", new Color(1.4f, 2f, 2.6f))), 70f, 0f, 0f);
            // Hermit Islet (south-west, past the festival): an old bird who has watched the Ring for years.
            Puff(new Vector3(-15.6f, 1.6f, -19.4f), 1.3f, true);
            P.Island("Hermit Islet", w, new Vector3(-12f, 1.1f, -24f), 3f, grass, stone, 0.8f);
            P.Tree("Blossom", w, new Vector3(-10.4f, 1.1f, -25.4f), 300f, 0.6f);
            P.Rock("Marble1", w, new Vector3(-13.6f, 1.1f, -25.6f), 120f, 0.7f);
            PlanetExtras.Chest(w, new Vector3(-12.6f, 1.1f, -22.2f), 30f, "1-3:chest:hermit", 12, false, null, "Hermit's chest");
            P.Npc(Models.Species.Bird, w, new Vector3(-11f, 1.1f, -23f), 300f, "Old Zephyr", BirdPink, new[]
            {
                "Hm? A visitor! Nobody hops out this far. I'm Zephyr. I count the clouds. All of them.",
                "Four thousand and twelve today. Four thousand and thirteen if you count YOU, you fluffy-headed thing.",
                "There are little islands all round the Ring. Most are just rocks. But some hide old chests, if you look.",
            }, null, new[] { "Four thousand and fourteen. A new one rolled in when the Crow stopped screaming." }, true, 0.85f);
            // Bell Islet (between the west and north isles): a stone bell-arch, the oldest thing on the Ring.
            Puff(new Vector3(-7.4f, 6.9f, 25.8f), 1.3f, true);
            Puff(new Vector3(-10.4f, 7.5f, 24.9f), 1.3f, false);
            P.Island("Bell Islet", w, new Vector3(-14f, 8.2f, 24f), 2.8f, grass, stone, 0.8f);
            for (int s = -1; s <= 1; s += 2)
                P.Solid(PrimitiveType.Cylinder, "Bell Pillar", w, new Vector3(-14f + s * 1.1f, 9.4f, 24.6f), new Vector3(0.32f, 1.2f, 0.32f), stone);
            P.Solid(PrimitiveType.Cube, "Bell Beam", w, new Vector3(-14f, 10.7f, 24.6f), new Vector3(2.9f, 0.3f, 0.45f), stone);
            Prim(PrimitiveType.Sphere, "Old Bell", w, new Vector3(-14f, 10.05f, 24.6f), new Vector3(0.75f, 0.85f, 0.75f), frameGold);
            Prim(PrimitiveType.Cylinder, "Bell Lip", w, new Vector3(-14f, 9.72f, 24.6f), new Vector3(0.9f, 0.05f, 0.9f), frameGold);
            PlanetExtras.Lore(w, new Vector3(-15.2f, 8.2f, 22.8f), 150f, "The First Bell", new Color(1f, 0.85f, 0.45f),
                "Before the chimes, there was one bell. It rang once, and the wind learned to sing.", "The bird-folk say it will ring again on the day the Ring is whole.");
            P.CoinRing(w, new Vector3(-14f, 9f, 24f), 1.6f, 4);
            // Cargo Islet (east of the wreck): the barge's spilled cargo, and one crate that held on.
            Puff(new Vector3(27.6f, 1.3f, -19.4f), 1.3f, true);
            P.Island("Cargo Islet", w, new Vector3(32.6f, 1f, -22f), 2.6f, grass, stone, 0.8f);
            Material crate = Mat("Barge_Crate", new Color(0.55f, 0.4f, 0.26f), 0.15f);
            P.Solid(PrimitiveType.Cube, "Cargo Crate", w, new Vector3(33.6f, 1.45f, -23f), new Vector3(0.9f, 0.9f, 0.9f), crate, new Vector3(0f, 25f, 0f));
            P.Solid(PrimitiveType.Cube, "Cargo Crate", w, new Vector3(33.9f, 2.2f, -22.9f), new Vector3(0.6f, 0.6f, 0.6f), crate, new Vector3(0f, 60f, 0f));
            P.Solid(PrimitiveType.Cube, "Cargo Crate", w, new Vector3(31.4f, 1.35f, -23.4f), new Vector3(0.7f, 0.7f, 0.7f), crate, new Vector3(0f, -15f, 8f));
            PlanetExtras.Chest(w, new Vector3(32.2f, 1f, -21.2f), 250f, "1-3:chest:cargo", 15, false, null, "Barge cargo chest");

            P.Checkpoint(w, new Vector3(22.5f, 3.2f, -1.5f), 270f);
            P.Checkpoint(w, new Vector3(-21.5f, 5f, 9f), 90f);
            P.Checkpoint(w, new Vector3(-1.5f, 6.2f, 25.5f), 0f);
            P.Checkpoint(w, new Vector3(-1.5f, 4f, -25.5f), 180f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 0f), 5f, 6);
            P.CoinLine(w, new Vector3(23f, 4f, 2.5f), new Vector3(25f, 4f, -2.5f), 2);
            P.CoinLine(w, new Vector3(-22f, 5.8f, 12f), new Vector3(-24f, 5.8f, 8f), 2);
            P.CoinLine(w, new Vector3(-1.5f, 7f, 27f), new Vector3(1.5f, 7f, 27f), 2);

            P.Ship(w, new Vector3(-4.5f, 0f, -4f), 40f);
            P.Later(P.Npc(Models.Species.Bird, w, new Vector3(3f, 0f, 3f), 210f, "Maestro Trill", Hud.Gold, new[]
            {
                "Tweee-lu-lu! A guest! Welcome to Whisper-Ring, where the wind itself sings!",
                "That show-off Storm-Crow stole our Power Core to make the LOUDEST song in the sky.",
                "His nest lies south, but the Rainbow Bridge only appears when all three great wind chimes ring.",
                "One east, one west, one north. Hop the clouds and ring each one (E)!",
                "But oh, woe! His band, the SQUALL, has locked every chime in a storm cage!",
                "Each cage has a stage beside it, where a member of the Squall rehearses. Beat them, and their cage opens.",
                "The Storm-Crow was my student, you know. My very best. Before he lost the Sky Song festival... and stopped listening to anyone.",
            }, new[]
            {
                "Hark! The Rainbow Bridge! South, brave one, south!",
                "He sings shockwaves too tall to jump. Flash-step right through them with Shift!",
            }, new[] { "Our sky sings in harmony again. Even the Storm-Crow hums along now. Badly." }, true, 1.2f),
               "F", new[]
               {
                   "Tweee... a sour note drifts through the warp gate. A sad, slow song. The song of a tree that's forgotten how to grow.",
                   "Corvus flew through it last night. He did not say goodbye. Crows never do. Find him, little one.",
               }, "2F", new[] { "The far tree sings again! I've written it a duet. You'll hear it at the festival. Front row!" });
            P.Npc(Models.Species.Bird, w, new Vector3(23f, 3.2f, 2.5f), 250f, "Piccola", BirdPink, new[]
            {
                "Piccola here! I paint with sunbeams. The east chime is right behind me!",
                "See that lonely cloud past the edge? Something sparkly sits on it. A dash would help... or a big brave jump!",
            }, null, null, true, 0.8f);
            P.Npc(Models.Species.Bird, w, new Vector3(-22f, 5f, 12.5f), 120f, "Old Hum", BirdPink, new[]
            {
                "Hmmmmmm. Hmm-hmm. (He hums the west chime's tune at you. It's lovely.)",
            }, null, null, true, 1f);
            P.Npc(Models.Species.Bird, w, new Vector3(-2.5f, 6.2f, 28.5f), 160f, "Arpeggia", BirdPink, new[]
            {
                "Up-up-up the clouds! The north chime is the highest note of all.",
                "And just above me, two little clouds climb even higher. I wonder what's up there?",
            }, null, null, true, 0.9f);

            PlanetExtras.WhisperRing(w);
            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -2.5f), 0f, -14f, sky);
            P.Stage("1-3", "Ring the great wind chimes", 3, "The Rainbow Bridge shimmers into place, south of the landing isle!",
                    player, new GameObject[0], new[] { bridge }, new[]
                    {
                        "Whisper-Ring, the cloud world. Gravity is still on, so watch your step.",
                        "If you fall, the wind carries you back to your last checkpoint. Probably.",
                        "And I'm picking up a lot of very loud music. Three stages, one beside each chime. Someone's throwing a concert.",
                    });
            P.Volume("Volume_Planet_1-3", new Look { Bloom = 0.7f, BloomThreshold = 1.0f, Saturation = 8f, Contrast = 6f, PostExposure = 0f, Vignette = 0.18f });
            ArenaKit.Save(scene, Path13);
            Debug.Log($"[Bloom Beyond] 1-3: {P.Coins} coins, {P.Shards} shards");
        }

        // =====================================================================
        // FINALE  THE HOLLOW CORE: a crystal chamber. Objective: place the 3 Power Cores.
        // =====================================================================

        public static void BuildHollowCore()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("F");
            Color sky = new Color(0.04f, 0.02f, 0.07f);
            ArenaKit.Lighting(sky, new Color(0.45f, 0.38f, 0.65f), new Color(0.28f, 0.22f, 0.42f), new Color(0.1f, 0.08f, 0.15f),
                              new Color(0.75f, 0.7f, 1f), 0.9f, new Vector3(55f, 20f, 0f), 35f, 140f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material floor = Mat("Hollow_FloorTop", new Color(0.26f, 0.2f, 0.36f), 0.7f);
            Material dark = Mat("Hollow_Floor", new Color(0.14f, 0.1f, 0.2f), 0.6f);
            Material crystal = Mat("Hollow_Crystal", new Color(0.45f, 0.35f, 0.75f), 0.9f, new Color(0.2f, 0.1f, 0.4f));
            Material vein = Glow("Hollow_Vein", new Color(1.2f, 0.7f, 2.8f));
            Material door = Mat("Hollow_Door", new Color(0.35f, 0.25f, 0.6f), 0.95f, new Color(0.4f, 0.2f, 0.8f));
            var rng = new System.Random(404);

            P.Disc("Chamber Floor", w, Vector3.zero, 17f, 1f, floor);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.Cos(a)) < 0.12f && Mathf.Sin(a) > 0f) continue;   // The door's gap (north).
                Vector3 p = new Vector3(Mathf.Cos(a) * 18.5f, 0f, Mathf.Sin(a) * 18.5f);
                float h = 7f + (float)rng.NextDouble() * 6f;
                P.Block("Crystal Wall", w, p + Vector3.up * h, new Vector3(4.6f, h + 1f, 3f), crystal, -a * Mathf.Rad2Deg + 90f);
            }
            P.Block("Door Frame L", w, new Vector3(-3.6f, 8f, 17.5f), new Vector3(1.6f, 9f, 3f), dark);
            P.Block("Door Frame R", w, new Vector3(3.6f, 8f, 17.5f), new Vector3(1.6f, 9f, 3f), dark);
            P.Block("Door Lintel", w, new Vector3(0f, 8f, 17.5f), new Vector3(8.8f, 1.6f, 3f), dark);
            P.Block("Beyond the Door", w, new Vector3(0f, 0f, 21f), new Vector3(6f, 1f, 5f), floor);
            P.Block("Back of the Passage", w, new Vector3(0f, 8f, 24f), new Vector3(8f, 9f, 1.5f), dark);
            for (int i = 0; i < 12; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Vein", w, new Vector3((float)rng.NextDouble() * 26f - 13f, 0.01f, (float)rng.NextDouble() * 26f - 13f),
                    new Vector3(0.12f, 0.02f, 3f + (float)rng.NextDouble() * 3f), vein), 0f, (float)rng.NextDouble() * 180f, 0f));

            // The crystal door (sealed until the 3 cores are placed).
            var crystalDoor = Empty("Crystal Door (sealed)", w, new Vector3(0f, 0f, 17.4f));
            var dc = crystalDoor.AddComponent<BoxCollider>();
            dc.center = new Vector3(0f, 3.5f, 0f);
            dc.size = new Vector3(5.8f, 7f, 1f);
            Prim(PrimitiveType.Cube, "Door", crystalDoor.transform, new Vector3(0f, 3.5f, 0f), new Vector3(5.6f, 7f, 0.6f), door);
            NoShadow(Prim(PrimitiveType.Sphere, "Door Sigil", crystalDoor.transform, new Vector3(0f, 3.8f, -0.35f), new Vector3(1.4f, 1.4f, 0.1f), vein));
            P.Gate(w, new Vector3(0f, 0f, 16.2f), 0f, "Arena_F_HollowWarden", "Face the Hollow Warden", "The crystal door is shut... Place the 3 Power Cores.",
                   "THE WARDEN'S CHAMBER", Hud.Coral);

            // Pedestal 1: on the floor.  Pedestal 2: up a few steps.  Pedestal 3: up a high ledge.
            P.Pedestal(w, new Vector3(-9f, 0f, 0f));
            P.Block("Crystal Step", w, new Vector3(5.5f, 0.8f, 1f), new Vector3(2f, 0.8f, 2f), crystal);
            P.Block("Crystal Step", w, new Vector3(6.6f, 1.6f, -1.6f), new Vector3(2f, 1.6f, 2f), crystal);
            P.Block("Crystal Platform", w, new Vector3(9.4f, 2.4f, 0.8f), new Vector3(4f, 2.4f, 4f), dark);
            P.Pedestal(w, new Vector3(9.4f, 2.4f, 0.8f));
            P.Block("Crystal Step", w, new Vector3(-5f, 1.2f, 6.5f), new Vector3(2.2f, 1.2f, 2.2f), crystal);
            P.Block("Crystal Step", w, new Vector3(-5.2f, 2.4f, 9.6f), new Vector3(2.2f, 2.4f, 2.2f), crystal);
            P.Block("High Ledge", w, new Vector3(0f, 3.6f, 9f), new Vector3(5f, 3.6f, 3f), dark);
            P.Pedestal(w, new Vector3(0f, 3.6f, 9f));

            // Each pedestal is locked in crystal, fed by the Hollow Knights' halls (2D story fights behind three doors).
            Material lockBars = Glow("Hollow_LockBars", new Color(1.2f, 0.6f, 2.8f));
            GameObject lock1 = P.Cage(w, "Crystal Lock 1 (until the Barracks is won)", new Vector3(-9f, 0f, 0f), 1.2f, 2.6f, lockBars, "Crystal lock");
            GameObject lock2 = P.Cage(w, "Crystal Lock 2 (until the Hall of Echoes is won)", new Vector3(9.4f, 2.4f, 0.8f), 1.2f, 2.6f, lockBars, "Crystal lock");
            GameObject lock3 = P.Cage(w, "Crystal Lock 3 (until the Vanguard is won)", new Vector3(0f, 3.6f, 9f), 1.2f, 2.6f, lockBars, "Crystal lock");
            P.FightDoor(w, new Vector3(-6.5f, 0f, -4.5f), 0f, GauntletBuilder.Barracks.Scene, "Enter the Hollow Barracks", GauntletBuilder.BarracksFlag, "THE HOLLOW BARRACKS", dark, vein, lock1);
            P.FightDoor(w, new Vector3(12f, 0f, -5f), 0f, GauntletBuilder.Echoes.Scene, "Enter the Hall of Echoes", GauntletBuilder.EchoesFlag, "THE HALL OF ECHOES", dark, vein, lock2);
            P.FightDoor(w, new Vector3(6f, 0f, 9f), 0f, GauntletBuilder.Vanguard.Scene, "Face the Warden's Vanguard", GauntletBuilder.VanguardFlag, "THE WARDEN'S VANGUARD", dark, vein, lock3);
            P.ReturnSpawn(w, GauntletBuilder.Barracks.ReturnSpawn, new Vector3(-6.5f, 0.1f, -2.6f), 0f);
            P.ReturnSpawn(w, GauntletBuilder.Echoes.ReturnSpawn, new Vector3(12f, 0.1f, -3.0f), 0f);
            P.ReturnSpawn(w, GauntletBuilder.Vanguard.ReturnSpawn, new Vector3(6f, 0.1f, 6.9f), 180f);

            // Star-shards: atop a crystal spire, behind the ship, and above the second pedestal.
            float[] spire = { 1.2f, 2.4f, 3.6f, 4.8f };
            Vector3[] spireAt = { new Vector3(-11.5f, 0f, -5f), new Vector3(-13.4f, 0f, -3.2f), new Vector3(-12.8f, 0f, -0.6f), new Vector3(-14.4f, 0f, 1.4f) };
            for (int i = 0; i < 4; i++) P.Block("Crystal Spire", w, spireAt[i] + Vector3.up * spire[i], new Vector3(1.6f, spire[i], 1.6f), crystal, i * 20f);
            P.Shard(w, spireAt[3] + Vector3.up * 5.8f);
            P.Shard(w, new Vector3(-7.5f, 0.9f, -15f));
            P.Block("Crystal Perch", w, new Vector3(11.8f, 3.6f, 3.6f), new Vector3(1.4f, 3.6f, 1.4f), crystal);
            P.Shard(w, new Vector3(11.8f, 4.6f, 3.6f));

            // The dim star-heart, seen over the walls, and floating crystals.
            NoShadow(Prim(PrimitiveType.Sphere, "Star-Heart (dim)", w, new Vector3(0f, 30f, 70f), Vector3.one * 50f, Glow("Hollow_StarHeart", new Color(0.55f, 0.35f, 0.9f))));
            // (No loose crystal cubes hanging in the air: the chamber's crystal walls and spires carry the look.)
            Particles("Motes", w, new Vector3(0f, 4f, 0f), ParticleGlow("FX_Mote", new Color(1.2f, 0.8f, 2.4f)), new Vector3(30f, 7f, 30f), 14f, 6f, 0.15f, 0.3f, true);
            CreateLight("Violet Light", w, new Vector3(0f, 8f, 0f), LightType.Point, new Color(0.7f, 0.55f, 1f), 3f, 30f);

            P.Checkpoint(w, new Vector3(2f, 0f, 4f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, -6f), 3.5f, 6);
            P.Coin(w, new Vector3(5.5f, 1.6f, 1f));
            P.Coin(w, new Vector3(6.6f, 2.4f, -1.6f));
            P.Coin(w, new Vector3(-5f, 2f, 6.5f));
            P.Coin(w, new Vector3(-5.2f, 3.2f, 9.6f));

            P.Ship(w, new Vector3(-5f, 0f, -12.5f), 20f);
            P.Npc(Models.Species.Moth, w, new Vector3(3f, 0f, -9f), 200f, "Lumen", Hud.Lavender, new[]
            {
                "Oh! Light! Real light! I'm Lumen, the last Snow Moth of Frostveil. I followed the dimming all the way here.",
                "The Warden sleeps behind that crystal door. It only opens for three Power Cores.",
                "Place one on each pedestal with E. Two of them sit up high: you'll have to climb!",
                "But the pedestals are locked in crystal. The Hollow Knights feed the locks. Once, they guarded the Star-Heart. Now they guard the dark.",
                "Three doors, three halls, three locks. I'm sorry, Botanist. It's a lot to ask.",
            }, new[]
            {
                "The door is open... I can feel the Warden waking. Remember what the planets taught you, Botanist.",
                "Hit its orbs back. Jump over its slide. Dash through its waves. You can do this!",
            }, new[] { "It's so bright! I can finally see my own wings. Thank you!" });
            // (Lumen moves on to Frostveil in the Verdant Reach after the Chapter 1 finale.)

            PlanetExtras.HollowCore(w);
            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -11f), 0f, -8f, sky);
            P.Stage("F", "Place the Power Cores", 3, "The crystal door slides open. The Hollow Warden awaits!",
                    player, new[] { crystalDoor }, new GameObject[0], new[]
                    {
                        "We're inside the Hollow Core. It's... very hollow. And very dark.",
                        "Three pedestals, three Power Cores. Let's light this place up.",
                        "...Wait. The pedestals are locked in crystal. And I'm reading movement behind those three doors. A LOT of movement.",
                    });
            P.Volume("Volume_Planet_F", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 10f, Contrast = 10f, PostExposure = 0.35f, Vignette = 0.3f });
            ArenaKit.Save(scene, PathF);
            Debug.Log($"[Bloom Beyond] F: {P.Coins} coins, {P.Shards} shards");
        }
    }
}
