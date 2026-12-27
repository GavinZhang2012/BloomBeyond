using UnityEngine;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Explore;
using BloomBeyond.UI;
using static BloomBeyond.EditorTools.Kit;
using P = BloomBeyond.EditorTools.PlanetKit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// The extra content on every planet, on top of each planet's main objective:
    ///   a new area to explore, critters to fight (3D fists + ki), quest-givers (gather / hunt), a rune puzzle
    ///   that opens a vault, a ring time-trial, launch pads to hidden sky ledges, moving platforms, a ki target
    ///   range, lore stones, treasure chests, new villagers and coins, and (Cinder-4 and Whisper-Ring) the doors
    ///   to the RIVAL duels. Called by each PlanetBuilders.Build*() before the player is placed.
    /// The activity components build their own look at runtime; this file only places and configures them.
    /// </summary>
    internal static class PlanetExtras
    {
        public const string BrakkaScene = "Duel_1-2_Brakka", ZephyraScene = "Duel_1-3_Zephyra", KestrelScene = "Duel_1-3_Kestrel";
        public const string BrakkaFlag = "1-2:rival:brakka", ZephyraFlag = "1-3:rival:zephyra", KestrelFlag = "1-3:rival:kestrel";
        public const string BrakkaSpawn = "duel-brakka", ZephyraSpawn = "duel-zephyra", KestrelSpawn = "duel-kestrel";

        private static readonly Color Gold = new Color(1f, 0.85f, 0.45f);

        // =====================================================================
        // Helpers
        // =====================================================================

        internal static GameObject Spot(string name, Transform parent, Vector3 pos, float yaw = 0f) => Empty(name, parent, pos, yaw);

        internal static void Critter(Transform p, Vector3 pos, ExploreCritter.Kind kind, int hp = 3, int coins = 2) =>
            Spot("Critter: " + kind, p, pos).AddComponent<ExploreCritter>().Setup(kind, hp, coins);

        internal static TreasureChest Chest(Transform p, Vector3 pos, float yaw, string id, int coins, bool locked = false, string hint = null, string label = "Treasure chest")
        {
            var c = Spot("Chest: " + id, p, pos, yaw).AddComponent<TreasureChest>();
            c.Setup(id, coins, locked, hint, label);
            // The modeled chest (Kit_Props): the component swings "Model/Lid" open instead of building primitives.
            var model = Empty("Model", c.transform, Vector3.zero).transform;
            if (EnvironmentDresser.PlaceProp("ChestBase", model, Vector3.zero, 0f, 1f) is GameObject cb) cb.name = "Base";
            if (EnvironmentDresser.PlaceProp("ChestLid", model, new Vector3(0f, 0.6f, -0.375f), 0f, 1f, isStatic: false) is GameObject cl) cl.name = "Lid";
            else Object.DestroyImmediate(model.gameObject);
            return c;
        }

        internal static void Lore(Transform p, Vector3 pos, float yaw, string title, Color color, params string[] lines)
        {
            var s = Spot("Lore: " + title, p, pos, yaw);
            s.AddComponent<LoreStone>().Setup(title, lines, color);
            if (EnvironmentDresser.PlaceProp("LoreTablet", s.transform, Vector3.zero, 0f, 1f) is GameObject m) m.name = "Model";
        }

        internal static void Pad(Transform p, Vector3 pos, float up, Color color, Vector3 push = default) =>
            Spot("Launch Pad", p, pos).AddComponent<LaunchPad>().Setup(up, push, color);

        internal static void Mover(Transform p, string name, Vector3 top, Vector3 size, Material mat, Vector3 travel, float seconds) =>
            P.Block(name, p, top, size, mat).AddComponent<MovingPlatform>().Setup(travel, seconds);

        internal static void Rings(Transform p, Vector3 start, float yaw, string id, string title, float limit, int coins, Color color, params Vector3[] rings) =>
            Spot("Ring Course: " + title, p, start, yaw).AddComponent<RingCourse>().Setup(rings, limit, coins, id, title, color);

        internal static void Runes(Transform p, Vector3[] at, string[] glyphs, Color[] colors, int[] order, TreasureChest vault, string id)
        {
            var root = Spot("Rune Puzzle", p, at[0]);
            var stones = new RuneStone[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                stones[i] = Spot("Rune Stone: " + glyphs[i], p, at[i], 180f).AddComponent<RuneStone>();
                stones[i].Setup(glyphs[i], colors[i]);
                if (EnvironmentDresser.PlaceProp("RuneMonolith", stones[i].transform, Vector3.zero, 0f, 1f) is GameObject m) m.name = "Model";
            }
            root.AddComponent<RunePuzzle>().Setup(stones, order, vault, id);
        }

        internal static void Targets(Transform p, string id, string title, int coins, params Vector3[] at)
        {
            var root = Spot("Target Range: " + title, p, at[0]);
            var t = new KiTarget[at.Length];
            for (int i = 0; i < at.Length; i++) { t[i] = Spot("Ki Target", p, at[i]).AddComponent<KiTarget>(); t[i].Setup(1f + (i % 3) * 0.6f); }
            root.AddComponent<TargetRange>().Setup(t, coins, id, title);
        }

        internal static void Quest(Transform p, Vector3 pos, float yaw, string who, FolkLook look, Color color, QuestGiver.Mode mode, string id, int count,
                                  ExploreCritter.Kind kind, int coins, string[] ask, string progress, string[] thanks, string[] after) =>
            Spot("Quest: " + who, p, pos, yaw).AddComponent<QuestGiver>().Setup(who, look, color, mode, id, count, kind, coins, ask, progress, thanks, after);

        internal static void Item(Transform p, Vector3 pos, string quest, int i, Color c, string name) =>
            Spot("Quest Item: " + name, p, pos).AddComponent<QuestItem>().Setup(quest, i, c, name);

        internal static readonly string[] Glyphs4 = { "Sun", "Moon", "Star", "Leaf" };
        internal static readonly Color[] RuneColors = { new Color(3f, 2.2f, 0.5f), new Color(1.6f, 1.8f, 3f), new Color(3f, 3f, 3f), new Color(0.8f, 3f, 1.2f) };

        // =====================================================================
        // 1-1 GLIMMERMARSH: FIREFLY FEN (east of the landing isle)
        // =====================================================================

        // ---------------- Side-quest doors (always open: the fights can be replayed) ----------------

        /// <summary>Glimmermarsh, Fen Isle: the way down to the Sunken Dojo, and a frog who points it out.</summary>
        private static void SunkenDojoDoor(Transform w)
        {
            Transform x = Empty("Side Quest: The Sunken Dojo", w, Vector3.zero).transform;
            P.SideQuestDoor(x, new Vector3(20f, 0f, -2f), 0f, "SideQuest_SunkenDojo", "Climb down to the Sunken Dojo", "THE SUNKEN DOJO  (side quest)",
                            Mat("Dojo_Stone", new Color(0.3f, 0.33f, 0.3f), 0.15f), Glow("Dojo_Rune", new Color(0.4f, 2.2f, 1.8f)), "dojo-entrance");
            P.ReturnSpawn(x, "dojo-return", new Vector3(20f, 0.1f, -5.5f), 180f);
            P.Npc(Models.Species.Frog, x, new Vector3(17.2f, 0f, -4.2f), 120f, "Old Croaker", new Color(0.6f, 1f, 0.7f), new[]
            {
                "Shh! You'll scare the fish. ...Not that there are any fish.",
                "See that mossy doorway? It goes down to a sunken dojo. The Old Bullfrog Hermit lives there.",
                "Something sour haunts the water down there. Calm it, and the hermit says its gift will make your bloom charge faster.",
            });
        }

        /// <summary>Cinder-4, the crater's west wall: the forge knights' proving ground (The Iron Duel).</summary>
        private static void IronDuelDoor(Transform w)
        {
            Transform x = Empty("Side Quest: The Iron Duel", w, Vector3.zero).transform;
            P.SideQuestDoor(x, new Vector3(-35.6f, 0f, 6f), 90f, GauntletBuilder.IronDuel.Scene, "Enter the Iron Duel", "THE IRON DUEL  (side quest)",
                            Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f), Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f)));
            P.ReturnSpawn(x, GauntletBuilder.IronDuel.ReturnSpawn, new Vector3(-31.6f, 0.1f, 6f), 90f);
            P.Npc(Models.Species.Nomad, x, new Vector3(-33f, 0f, 10.5f), 200f, "Forgemaster Tuff", new Color(1f, 0.65f, 0.35f), new[]
            {
                "Name's Tuff. Forgemaster, back when the forge was hot.",
                "That old door in the rim leads to the forge knights' proving ground: the Iron Duel.",
                "Win it, and I'll forge you EMBER KNUCKLES. Your L hits harder, and cracking armor sends out a shockwave.",
                "Fair warning: the Iron Marshal's armor laughs at fists. Bring your L.",
            });
        }

        /// <summary>Whisper-Ring, the Landing Isle's west edge: the wind knights' trial (The Sky Gauntlet).</summary>
        private static void SkyGauntletDoor(Transform w)
        {
            Transform x = Empty("Side Quest: The Sky Gauntlet", w, Vector3.zero).transform;
            P.SideQuestDoor(x, new Vector3(-6.9f, 0f, 0f), 90f, GauntletBuilder.SkyGauntlet.Scene, "Take on the Sky Gauntlet", "THE SKY GAUNTLET  (side quest)",
                            Mat("Ring_Stone", new Color(0.78f, 0.76f, 0.85f), 0.3f), Glow("Festival_Wind", new Color(1.4f, 2.8f, 2.6f)));
            P.ReturnSpawn(x, GauntletBuilder.SkyGauntlet.ReturnSpawn, new Vector3(-3.6f, 0.1f, 0f), 90f);
            P.Npc(Models.Species.Bird, x, new Vector3(-4.6f, 0f, 3f), 140f, "Wing-Captain Aria", new Color(0.7f, 0.9f, 1f), new[]
            {
                "Wing-Captain Aria, of the wind knights. You look like you could use a challenge.",
                "That door leads up to the Sky Gauntlet: three trials, and then me.",
                "Clear it and I'll give you the GOLDEN SEED CORE. Your Bloom Gauge will hold a second burst.",
                "I'll be waiting at the top. Don't keep me waiting, sprout!",
            });
        }

        public static void Glimmermarsh(Transform w)
        {
            SunkenDojoDoor(w);
            Material moss = Mat("Marsh_MossTop", new Color(0.4f, 0.66f, 0.4f), 0.15f);
            Material mud = Mat("Marsh_Mud", new Color(0.13f, 0.2f, 0.17f), 0.2f);
            Material wood = Mat("Marsh_Post", new Color(0.3f, 0.24f, 0.2f), 0.2f);
            Material pad = Mat("Marsh_LilyPad", new Color(0.35f, 0.72f, 0.42f), 0.35f);
            Material capMint = Glow("Marsh_GiantCapMint", new Color(0.25f, 0.9f, 0.7f));
            Color fen = new Color(0.8f, 2.6f, 1.2f);
            Transform x = Empty("Firefly Fen (expansion)", w, Vector3.zero).transform;

            // Ground: three islands linked by a boardwalk and a drifting lily raft.
            P.Island("Fen Isle", x, new Vector3(20f, 0f, -5f), 7f, moss, mud);
            P.Island("Totem Isle", x, new Vector3(31f, 0f, -14f), 5f, moss, mud);
            P.Island("Pond Isle", x, new Vector3(31f, 0f, 5f), 4.5f, moss, mud);
            // (The bridges to the Fen and Pond isles are laid by PlanetBuilders once the islands are spread out.)
            Mover(x, "Lily Raft", new Vector3(25.2f, 0f, -9.6f), new Vector3(2.6f, 0.4f, 2.6f), pad, new Vector3(3.2f, 0f, -2.6f), 3f);
            P.CoinRing(x, new Vector3(20f, 0.8f, -5f), 3f, 6);
            // A pair of mangroves and a boulder at the fen's edge, instead of a ring of plain mushroom sticks.
            P.Tree("Mangrove", x, new Vector3(21.5f, 0f, 1.6f), 140f, 0.8f);
            P.Tree("Mangrove", x, new Vector3(17.4f, 0f, -11.4f), 20f, 0.7f);
            P.Rock("Mossy2", x, new Vector3(13.6f, 0f, -7.6f), 70f, 0.7f);
            P.Tree("Mangrove", x, new Vector3(34.4f, 0f, -16.8f), 260f, 0.6f);
            P.Rock("Mossy0", x, new Vector3(28.6f, 0f, 6.4f), 300f, 0.6f);
            Particles("Fireflies", x, new Vector3(24f, 1.5f, -4f), ParticleGlow("FX_Firefly", new Color(2.4f, 2.6f, 0.8f)), new Vector3(18f, 2f, 18f), 12f, 4f, 0.08f, 0.2f, true);
            CreateLight("Fen Glow", x, new Vector3(20f, 3f, -5f), LightType.Point, new Color(0.5f, 1f, 0.7f), 2.5f, 14f);

            // Critters and the hunt.
            Critter(x, new Vector3(18f, 0f, -2f), ExploreCritter.Kind.Gloop);
            Critter(x, new Vector3(23f, 0f, -7f), ExploreCritter.Kind.Gloop);
            Critter(x, new Vector3(17f, 0f, -9f), ExploreCritter.Kind.Gloop);
            Critter(x, new Vector3(31f, 0f, 6f), ExploreCritter.Kind.Gloop, 4, 3);
            Critter(x, new Vector3(30f, 0f, -12f), ExploreCritter.Kind.Gloop);
            Critter(x, new Vector3(33f, 0f, -16f), ExploreCritter.Kind.Gloop, 4, 3);
            Quest(x, new Vector3(15.5f, 0f, -4f), 250f, "Sergeant Croakley", FolkLook.Frog, new Color(0.55f, 1f, 0.6f), QuestGiver.Mode.Hunt, "1-1:quest:gloops", 5,
                ExploreCritter.Kind.Gloop, 20,
                new[] { "Halt, botanist! The bandits stirred up the Gloops: slime blobs that bump folk into the water.", "Pop FIVE of them for me. Jump right on top of them to bop them, or barge through with a dash.", "Watch for the puff-up: that's them about to lunge!" },
                "Gloops popped: {0}/{1}. Keep at it!",
                new[] { "Five Gloops! The fen is safe to walk again.", "Here, the village pays its heroes." },
                new[] { "Not a Gloop in sight. You'd make a fine sergeant." });

            // The firefly jars (spread over the whole planet).
            Quest(x, new Vector3(22.5f, 0f, -1.5f), 200f, "Mossy Moll", FolkLook.Frog, new Color(0.9f, 1f, 0.5f), QuestGiver.Mode.Gather, "1-1:quest:jars", 5,
                ExploreCritter.Kind.Gloop, 25,
                new[] { "Oh dear, oh dear. My firefly jars! The bandits knocked them off my cart.", "There are FIVE of them, glowing yellow. One rolled to the fen's islands, one to the mushroom grove...", "...and I think one even ended up on the old west isle. Would you find them?" },
                "You've found {0} of my {1} jars. They glow yellow!",
                new[] { "All five! Now the fen will sparkle all night.", "Take these coins, and thank you!" },
                new[] { "Look at them glow. The frogs dance under them every night now." });
            Color jar = new Color(3f, 2.6f, 0.6f);
            Item(x, new Vector3(31f, 0f, -16.5f), "1-1:quest:jars", 0, jar, "firefly jar");
            Item(x, new Vector3(33f, 0f, 6.5f), "1-1:quest:jars", 1, jar, "firefly jar");
            Item(w, new Vector3(17f, 0f, 22f), "1-1:quest:jars", 2, jar, "firefly jar");
            Item(w, new Vector3(-27.5f, 0f, -3f), "1-1:quest:jars", 3, jar, "firefly jar");
            Item(x, new Vector3(25.6f, 6f, -3.8f), "1-1:quest:jars", 4, jar, "firefly jar");   // On the heron perch.

            // The frog-totem rune puzzle on Totem Isle.
            TreasureChest vault = Chest(x, new Vector3(31f, 0f, -17.5f), 0f, "1-1:chest:totemvault", 30, true, "The vault is sealed by the four totems...", "Totem vault");
            Runes(x, new[] { new Vector3(28.5f, 0f, -12f), new Vector3(30.2f, 0f, -11f), new Vector3(31.9f, 0f, -11f), new Vector3(33.6f, 0f, -12f) },
                  Glyphs4, RuneColors, new[] { 0, 3, 2, 1 }, vault, "1-1:runes:totems");
            Lore(x, new Vector3(28f, 0f, -16.5f), 60f, "The Totem Song", Gold,
                 "\"At dawn the frogs sing to the SUN, then to the LEAF that holds the dew,\"", "\"then to the STAR that guides the lost, and last, to the MOON that keeps the night.\"", "(Touch or strike the totems in that order.)");

            // Heron perch: a launch pad to a sky ledge.
            Pad(x, new Vector3(23.5f, 0f, -2.5f), 24f, fen);
            P.Block("Heron Perch", x, new Vector3(26f, 6f, -4.5f), new Vector3(3f, 0.5f, 3f), wood);
            Chest(x, new Vector3(26.6f, 6f, -5.3f), 200f, "1-1:chest:heron", 12);
            P.CoinRing(x, new Vector3(23.5f, 3.5f, -2.5f), 1f, 4);

            // Ring run over the pond.
            Rings(x, new Vector3(18f, 0f, -0.5f), 0f, "1-1:rings:lily", "Lily Loop", 26f, 15, new Color(0.8f, 2.6f, 1.6f),
                  new Vector3(21f, 1.6f, 2f), new Vector3(25.5f, 2.2f, 1.5f), new Vector3(29f, 1.6f, 4f), new Vector3(32f, 1.8f, 2f),
                  new Vector3(28.5f, 1.6f, -8.5f), new Vector3(23f, 1.6f, -9f), new Vector3(18.5f, 1.4f, -7f));

            // Ki targets over the pond.
            Targets(x, "1-1:targets:pond", "Pond target range", 12,
                    new Vector3(31f, 3f, 9.5f), new Vector3(34f, 4f, 7f), new Vector3(28f, 4.5f, 9f), new Vector3(35f, 3f, 3f), new Vector3(30.5f, 5.5f, 11f));
            P.Npc(Models.Species.Frog, x, new Vector3(29.5f, 0f, 3.5f), 40f, "Fisher Finn", new Color(0.55f, 1f, 0.6f), new[]
            {
                "See those floating targets over the pond? Old training gear from the frog guard.",
                "You can't reach them up there. Face one and press E: you'll flick a ki shot right at it!",
                "Light all five and the guard's prize is yours.",
            });

            // Lore and chests around the planet.
            Lore(x, new Vector3(16f, 0f, -8.5f), 30f, "The First Bloom", Gold,
                 "Long ago the Star-Heart sent out three Power Cores, one to each world, so they would bloom.", "When the Hollow went dark, the Cores were stolen and the worlds began to wilt.", "Whoever returns the Cores will rekindle the Heart.");
            Lore(w, new Vector3(-26f, 0f, 0.5f), 120f, "Bandit Graffiti", new Color(1f, 0.5f, 0.4f),
                 "\"GROGG WOZ ERE\"", "\"Lanterns = SHINY = OURS\"", "(Someone has drawn a very rude frog.)");
            Lore(x, new Vector3(35f, 0f, -13f), 270f, "Fisher's Note", Gold,
                 "Gone fishing. The big Gloops are tougher: they take an extra stomp.", "Pro tip: stomp the big ones, then bounce right onto the next one. Hold Space to bounce higher.");
            Chest(w, new Vector3(18.5f, 0f, 23.5f), 210f, "1-1:chest:grove", 10, false, null, "Mossy chest");
            P.Npc(Models.Species.Frog, x, new Vector3(21f, 0f, -10f), 330f, "Lulu", new Color(0.9f, 0.7f, 1f), new[]
            {
                "The lily raft drifts to Totem Isle and back. Hop on and ride!",
                "The old totems there guard a vault. Nobody remembers the song that opens it...",
                "...except the stone tablet. Read it with E.",
            });
        }

        // =====================================================================
        // 1-2 CINDER-4: THE ANVIL CRATER (west, through the gap in the canyon wall at the camp)
        // =====================================================================

        public static void Cinder4(Transform w)
        {
            IronDuelDoor(w);
            Material sand = Mat("Cinder_Sand", new Color(0.62f, 0.42f, 0.32f), 0.15f);
            Material basalt = Mat("Cinder_Basalt", new Color(0.18f, 0.14f, 0.14f), 0.3f);
            Material cliff = Mat("Cinder_Cliff1", new Color(0.45f, 0.26f, 0.2f), 0.1f);
            Material lava = Glow("Cinder_Lava", new Color(2.6f, 0.8f, 0.15f));
            Material stone = Mat("Cinder_Stone", new Color(0.3f, 0.26f, 0.26f), 0.25f);
            Material frame = Mat("Ember_Slag", new Color(0.12f, 0.1f, 0.1f), 0.45f);
            Material ember = Glow("Ember_Crack", new Color(3f, 1.1f, 0.2f));
            Color fire = new Color(3f, 1.2f, 0.3f);
            Transform x = Empty("Anvil Crater (expansion)", w, Vector3.zero).transform;

            // Floors: a passage out of the camp, the crater floor around a lava lake, the forge plateau.
            P.Block("Crater Passage", x, new Vector3(-13.5f, 0f, 11f), new Vector3(8f, 2f, 5f), sand);
            P.Block("Crater Floor", x, new Vector3(-27f, 0f, 2f), new Vector3(20f, 2f, 30f), sand);
            P.Block("Forge Plateau", x, new Vector3(-27f, 0f, 22f), new Vector3(14f, 2f, 10f), basalt);
            NoShadow(Prim(PrimitiveType.Cube, "Crater Lava", x, new Vector3(-27f, -0.35f, -18f), new Vector3(20f, 0.1f, 10f), lava));
            P.Hazard(x, new Vector3(-27f, -1.2f, -18f), new Vector3(20f, 1.6f, 10f), "Too hot! Ride the lava rafts.");
            P.Block("Obsidian Isle", x, new Vector3(-27f, 0f, -26f), new Vector3(8f, 2f, 6f), basalt);
            Mover(x, "Lava Raft", new Vector3(-30f, 0f, -14.2f), new Vector3(2.6f, 0.4f, 2.6f), frame, new Vector3(0f, 0f, -7.5f), 3.2f);
            Mover(x, "Lava Raft", new Vector3(-24f, 0f, -21.8f), new Vector3(2.6f, 0.4f, 2.6f), frame, new Vector3(0f, 0f, 7.5f), 3.2f);
            // Crater rim walls (the east one has the opening to the passage at z 8.5..13.5).
            P.Block("Crater Rim West", x, new Vector3(-37.75f, 6f, 1f), new Vector3(1.5f, 8f, 62f), cliff);
            P.Block("Crater Rim East", x, new Vector3(-16.25f, 6f, -10.75f), new Vector3(1.5f, 8f, 38.5f), cliff);
            P.Block("Crater Rim East", x, new Vector3(-16.25f, 6f, 22.75f), new Vector3(1.5f, 8f, 18.5f), cliff);
            P.Block("Crater Back", x, new Vector3(-27f, 6f, 27.75f), new Vector3(22f, 8f, 1.5f), cliff);
            P.Block("Crater Front", x, new Vector3(-27f, 6f, -29.75f), new Vector3(22f, 8f, 1.5f), cliff);
            CreateLight("Crater Lava Glow", x, new Vector3(-27f, 2f, -18f), LightType.Point, new Color(1f, 0.5f, 0.2f), 4f, 16f);
            CreateLight("Forge Glow", x, new Vector3(-27f, 3f, 22f), LightType.Point, new Color(1f, 0.55f, 0.25f), 3f, 14f);
            Particles("Crater Embers", x, new Vector3(-27f, 1f, 0f), ParticleGlow("FX_Ember", new Color(2.8f, 1.1f, 0.3f)), new Vector3(18f, 1f, 28f), 14f, 5f, 0.12f, 1.4f, true);
            P.CoinLine(x, new Vector3(-10f, 0.8f, 11f), new Vector3(-17f, 0.8f, 11f), 4);
            P.CoinRing(x, new Vector3(-27f, 0.8f, 2f), 4f, 8);

            // THE EMBER FORGE and Brakka's duel door.
            P.Solid(PrimitiveType.Cube, "Great Anvil", x, new Vector3(-27f, 0.7f, 20f), new Vector3(3f, 1.4f, 1.6f), frame);
            P.Solid(PrimitiveType.Cube, "Anvil Horn", x, new Vector3(-25.2f, 1.1f, 20f), new Vector3(1.2f, 0.6f, 0.8f), frame);
            NoShadow(Prim(PrimitiveType.Cube, "Cold Forge Seam", x, new Vector3(-27f, 1.42f, 20f), new Vector3(2.6f, 0.04f, 1.2f), ember));
            for (int s = -1; s <= 1; s += 2)
            {
                P.Solid(PrimitiveType.Cylinder, "Forge Chimney", x, new Vector3(-27f + s * 5f, 3f, 25f), new Vector3(1.6f, 3f, 1.6f), stone);
                NoShadow(Prim(PrimitiveType.Sphere, "Chimney Glow", x, new Vector3(-27f + s * 5f, 6.1f, 25f), new Vector3(1.2f, 0.4f, 1.2f), ember));
            }
            P.FightDoor(x, new Vector3(-27f, 0f, 25.5f), 180f, BrakkaScene, "Answer Brakka's challenge", BrakkaFlag, "THE EMBER FORGE", frame, ember);
            P.ReturnSpawn(x, BrakkaSpawn, new Vector3(-27f, 0.1f, 17f), 180f);
            P.Npc(Models.Species.Nomad, x, new Vector3(-23f, 0f, 16f), 220f, "Smith Cobble", new Color(1f, 0.7f, 0.45f), new[]
            {
                "This was the Ember Forge, the heart of every nomad camp. It's been cold for years.",
                "Brakka, its last knight, still guards it. She'd do anything to relight it...",
                "Corvus came here. He promised her fire, if she brings him YOUR Power Cores.",
                "She's waiting behind the forge door. She swings that hammer like a falling mountain: watch for the glow before each blow.",
                "And if she raises her MOLTEN GUARD, nothing gets through... except a heavy L.",
            }, null, new[]
            {
                "You beat Brakka? And she... thanked you? Hah! The forge already feels warmer.",
            });

            // Critters, the hunt and the gather quest.
            Critter(x, new Vector3(-22f, 0f, 6f), ExploreCritter.Kind.Imp);
            Critter(x, new Vector3(-32f, 0f, 8f), ExploreCritter.Kind.Imp);
            Critter(x, new Vector3(-30f, 0f, -4f), ExploreCritter.Kind.Imp);
            Critter(x, new Vector3(-21f, 0f, -6f), ExploreCritter.Kind.Imp, 4, 3);
            Critter(x, new Vector3(-27f, 0f, 12f), ExploreCritter.Kind.Imp);
            Critter(x, new Vector3(-28f, 0f, -26f), ExploreCritter.Kind.Imp, 5, 4);
            Quest(x, new Vector3(-17f, 0f, 4.5f), 120f, "Fumarole", FolkLook.Nomad, new Color(1f, 0.7f, 0.45f), QuestGiver.Mode.Hunt, "1-2:quest:imps", 5,
                ExploreCritter.Kind.Imp, 20,
                new[] { "Ember imps! They hatch from the lava and nibble the rocks we eat. Rude!", "Pop FIVE for me? They puff up and glow just before they pounce: get out of the way, then hit back." },
                "Imps popped: {0}/{1}.",
                new[] { "Five! Ha, the crater's quiet enough to nap in now.", "Coins for you, small brave one." },
                new[] { "You should see the imps run when they hear your boots." });
            Quest(x, new Vector3(-33f, 0f, 2f), 90f, "Old Ash", FolkLook.Nomad, new Color(1f, 0.6f, 0.35f), QuestGiver.Mode.Gather, "1-2:quest:starcoal", 5,
                ExploreCritter.Kind.Imp, 25,
                new[] { "To relight the forge one day, we need STAR-COAL: lumps that still glow from when the Star-Heart was bright.", "Five pieces fell around Cinder-4. One is out on the Obsidian Isle past the lava, one in the canyon...", "...and one up on the chimney ledge. Use the geyser vent to get up there." },
                "Star-coal: {0}/{1}. They glow orange-white.",
                new[] { "Five pieces of star-coal! Feel that warmth.", "The forge will burn again. Here: payment, nomad style." },
                new[] { "Brakka cried when she saw the star-coal. Don't tell her I told you." });
            Color coal = new Color(3f, 1.9f, 0.9f);
            Item(x, new Vector3(-27f, 0f, -27.5f), "1-2:quest:starcoal", 0, coal, "piece of star-coal");
            Item(x, new Vector3(-36f, 0f, -10f), "1-2:quest:starcoal", 1, coal, "piece of star-coal");
            Item(w, new Vector3(6.5f, 0f, 21f), "1-2:quest:starcoal", 2, coal, "piece of star-coal");
            Item(x, new Vector3(-35.5f, 6f, 24.3f), "1-2:quest:starcoal", 3, coal, "piece of star-coal");
            Item(x, new Vector3(-18.5f, 0f, -12f), "1-2:quest:starcoal", 4, coal, "piece of star-coal");

            // Geyser vent (launch pad) up to the chimney ledge.
            Pad(x, new Vector3(-35f, 0f, 19f), 24f, fire);
            P.Block("Chimney Ledge", x, new Vector3(-35f, 6f, 23f), new Vector3(3.5f, 0.5f, 4.5f), basalt);
            Chest(x, new Vector3(-35.5f, 6f, 22f), 90f, "1-2:chest:chimney", 15);

            // Forge rune puzzle (three runes) opening the Obsidian vault.
            TreasureChest vault = Chest(x, new Vector3(-25f, 0f, -27.5f), 0f, "1-2:chest:obsidian", 30, true, "Sealed with three forge runes, back on the crater floor.", "Obsidian vault");
            Runes(x, new[] { new Vector3(-31f, 0f, -9f), new Vector3(-27f, 0f, -10f), new Vector3(-23f, 0f, -9f) },
                  new[] { "Sun", "Moon", "Star" }, new[] { RuneColors[0], RuneColors[1], RuneColors[2] }, new[] { 2, 0, 1 }, vault, "1-2:runes:forge");
            Lore(x, new Vector3(-20f, 0f, -10.5f), 300f, "The Smith's Oath", Gold,
                 "\"Strike the STAR to wake the iron, the SUN to heat it, the MOON to cool it.\"", "\"So is every blade of the Ember Forge made.\"", "(The obsidian vault answers to the same oath.)");

            // Ring run and target range.
            Rings(x, new Vector3(-20f, 0f, 9f), 270f, "1-2:rings:ember", "Ember Dash", 28f, 15, fire,
                  new Vector3(-23f, 1.5f, 11f), new Vector3(-30f, 1.8f, 12f), new Vector3(-34f, 1.5f, 6f), new Vector3(-33f, 1.5f, -3f),
                  new Vector3(-27f, 1.5f, -7f), new Vector3(-20f, 1.6f, -4f), new Vector3(-19f, 1.6f, 4f));
            Targets(x, "1-2:targets:lava", "Lava target range", 12,
                    new Vector3(-33f, 3.5f, -18f), new Vector3(-27f, 4.5f, -19f), new Vector3(-21f, 3.5f, -18f), new Vector3(-30f, 5.5f, -21f), new Vector3(-24f, 5.5f, -21f), new Vector3(-27f, 3f, -15f));

            // Lore and chests.
            Lore(x, new Vector3(-36f, 0f, 14f), 90f, "The Ember Forge", Gold,
                 "Here the rock nomads forged the tools that carved Cinder-4's canyons.", "Its fire came from a sliver of the Star-Heart. When the Heart dimmed, the forge went cold.");
            Lore(x, new Vector3(-18f, 0f, 18f), 240f, "Brakka's Shield Wall", new Color(1f, 0.5f, 0.3f),
                 "Scratched marks: one for every day Brakka has guarded the cold forge.", "There are more than three thousand.");
            Lore(x, new Vector3(-13f, 0f, 9f), 0f, "Crater Sign", Gold,
                 "THE ANVIL CRATER. Imps, lava, an old knight. Visitors welcome (mostly).");
            Chest(x, new Vector3(-36f, 0f, -14.5f), 45f, "1-2:chest:crater", 10, false, null, "Ash-covered chest");
            P.Npc(Models.Species.Nomad, x, new Vector3(-20.5f, 0f, -15f), 200f, "Raft-keeper Tuff", new Color(1f, 0.7f, 0.45f), new[]
            {
                "Lava rafts! Basalt slabs that float on the hot stuff. Step on, ride across.",
                "Wait for one to come to you. They don't stop for anyone.",
                "Floating ki targets out there too. Face one and press E to flick a ki shot. Six to light.",
            });
        }

        // =====================================================================
        // 1-3 WHISPER-RING: THE FESTIVAL STAGE (south-west) and THE SKY BARGE WRECK (south-east)
        // =====================================================================

        public static void WhisperRing(Transform w)
        {
            SkyGauntletDoor(w);
            Material grass = Mat("Ring_Grass", new Color(0.5f, 0.8f, 0.55f), 0.2f);
            Material stone = Mat("Ring_Stone", new Color(0.78f, 0.76f, 0.85f), 0.3f);
            Material cloud = Mat("Cloud_White", new Color(0.97f, 0.97f, 1f), 0.1f);
            Material wood = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
            Material hull = Mat("Barge_Hull", new Color(0.38f, 0.3f, 0.26f), 0.3f);
            Material metal = Mat("Barge_Metal", new Color(0.4f, 0.42f, 0.48f), 0.6f, null, 0.7f);
            Material frame = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            Material windGlow = Glow("Festival_Wind", new Color(1.4f, 2.8f, 2.6f));
            Material redGlow = Glow("Barge_Red", new Color(3f, 0.5f, 0.35f));
            Color sky = new Color(0.8f, 1.8f, 3f);
            Transform x = Empty("Festival and Wreck (expansion)", w, Vector3.zero).transform;

            // ---- Festival Stage ----
            P.Island("Festival Isle", x, new Vector3(-20f, 2f, -14f), 6f, grass, stone, 0.8f);
            Mover(x, "Festival Cloud", new Vector3(-8.4f, 0f, -4.4f), new Vector3(3f, 0.5f, 3f), cloud, new Vector3(-7f, 2f, -7f), 3.5f);
            P.Block("Stage Floor", x, new Vector3(-20f, 2.3f, -15f), new Vector3(7f, 0.6f, 4f), wood);
            for (int s = -1; s <= 1; s += 2)
            {
                P.Solid(PrimitiveType.Cylinder, "Stage Pole", x, new Vector3(-20f + s * 3.2f, 4.3f, -16.6f), new Vector3(0.25f, 2f, 0.25f), frame);
                NoShadow(Prim(PrimitiveType.Sphere, "Stage Light", x, new Vector3(-20f + s * 3.2f, 6.4f, -16.6f), Vector3.one * 0.5f, windGlow));
            }
            for (int i = 0; i < 9; i++)
                NoShadow(Prim(PrimitiveType.Cube, "Festival Ribbon", x, new Vector3(-23.2f + i * 0.8f, 6.1f - Mathf.Sin(i / 8f * Mathf.PI) * 0.6f, -16.6f), new Vector3(0.5f, 0.06f, 0.06f), windGlow));
            P.FightDoor(x, new Vector3(-20f, 2.6f, -16.2f), 180f, ZephyraScene, "Dance with Zephyra", ZephyraFlag, "THE FESTIVAL STAGE", frame, windGlow);
            P.ReturnSpawn(x, ZephyraSpawn, new Vector3(-20f, 2.7f, -12f), 180f);
            P.Npc(Models.Species.Bird, x, new Vector3(-17f, 2f, -11f), 230f, "Stagehand Coda", new Color(1f, 0.7f, 0.9f), new[]
            {
                "The Sky Festival is cancelled. The Storm-Crow's song turned dark, and nobody dances anymore.",
                "Except Zephyra. She was Volt's dance partner, before he became the Storm-Crow.",
                "She won't let anyone near him who can't keep up with her. Wanna try?",
                "Tip: her wind blades can be hit back with your J rush. That knocks her right off her feet!",
            }, null, new[] { "You out-danced Zephyra! The festival might come back after all." });

            // ---- Sky Barge Wreck ----
            P.Island("Wreck Isle", x, new Vector3(21f, 1.5f, -16f), 6f, grass, stone, 0.8f);
            Mover(x, "Barge Lift", new Vector3(8.5f, 0f, -3.6f), new Vector3(3f, 0.5f, 3f), metal, new Vector3(8f, 1.5f, -9f), 3.8f);
            P.Solid(PrimitiveType.Capsule, "Barge Hull", x, new Vector3(22f, 2.6f, -18f), new Vector3(3f, 4.5f, 2.5f), hull, new Vector3(0f, 0f, 80f));
            P.Solid(PrimitiveType.Cube, "Barge Mast", x, new Vector3(19f, 4.5f, -17f), new Vector3(0.3f, 5f, 0.3f), wood, new Vector3(0f, 0f, 20f));
            NoShadow(Prim(PrimitiveType.Cube, "Torn Sail", x, new Vector3(18.4f, 5.5f, -16.6f), new Vector3(2.2f, 2f, 0.05f), cloud));
            NoShadow(Prim(PrimitiveType.Sphere, "Scanner Light", x, new Vector3(23.5f, 4.8f, -18f), Vector3.one * 0.4f, redGlow));
            P.FightDoor(x, new Vector3(21f, 1.5f, -20.5f), 180f, KestrelScene, "Confront the scout android", KestrelFlag, "THE BARGE WRECK", metal, redGlow);
            P.ReturnSpawn(x, KestrelSpawn, new Vector3(21f, 1.6f, -13f), 180f);
            P.Npc(Models.Species.Bird, x, new Vector3(17.5f, 1.5f, -12.5f), 140f, "Salvager Rivet", new Color(0.7f, 0.85f, 1f), new[]
            {
                "Shh! There's something in the wreck. A machine. It's been scanning everything with a red eye.",
                "It calls itself K-7. Said it was 'tracking Power Core energy since Glimmermarsh'.",
                "That's YOU, isn't it? It fires little red missiles that bend toward you. Hit one back with J and it'll short-circuit!",
            }, null, new[] { "K-7 just... sits there now, watching the clouds. Weird robot." });

            // ---- Sky garden (launch pad) ----
            Pad(x, new Vector3(6f, 0f, 4.5f), 24f, sky);
            P.Disc("Sky Garden", x, new Vector3(7.5f, 8f, 6f), 2.6f, 0.5f, grass);
            Chest(x, new Vector3(8f, 8f, 6.5f), 210f, "1-3:chest:skygarden", 15);
            Item(x, new Vector3(6.5f, 8f, 5f), "1-3:quest:notes", 0, new Color(2.6f, 1.6f, 3f), "lost music note");

            // Critters and quests.
            Critter(x, new Vector3(-19f, 2f, -10f), ExploreCritter.Kind.Puff);
            Critter(x, new Vector3(-23f, 2f, -12f), ExploreCritter.Kind.Puff);
            Critter(x, new Vector3(20f, 1.5f, -12f), ExploreCritter.Kind.Puff);
            Critter(x, new Vector3(24f, 1.5f, -14f), ExploreCritter.Kind.Puff, 4, 3);
            Critter(w, new Vector3(24f, 3.2f, -2f), ExploreCritter.Kind.Puff);
            Critter(w, new Vector3(-22f, 5f, 8f), ExploreCritter.Kind.Puff, 4, 3);
            Quest(w, new Vector3(-4f, 0f, 3.5f), 130f, "Weathervane Wren", FolkLook.Bird, new Color(0.7f, 0.85f, 1f), QuestGiver.Mode.Hunt, "1-3:quest:puffs", 5,
                ExploreCritter.Kind.Puff, 20,
                new[] { "Storm puffs! Little thunderclouds that broke off the Storm-Crow's song.", "They bump visitors right off the islands! Pop FIVE of them, please." },
                "Storm puffs popped: {0}/{1}.",
                new[] { "The breeze is gentle again. Thank you!" },
                new[] { "Not a single puff. Clear skies forever!" });
            Quest(w, new Vector3(4.5f, 0f, -4f), 330f, "Conductor Lark", FolkLook.Bird, new Color(1f, 0.85f, 0.5f), QuestGiver.Mode.Gather, "1-3:quest:notes", 6,
                ExploreCritter.Kind.Puff, 30,
                new[] { "My festival score blew away! SIX notes, glowing violet, scattered over the islands.", "One on each little island, one on the festival stage, one at the wreck... and one way up in the sky garden!", "Without them, the festival can never start again." },
                "Notes found: {0}/{1}. The melody is coming back!",
                new[] { "All six notes! Listen... la, la-la, LAAA!", "The festival will play again. Here, for you." },
                new[] { "When the festival returns, you'll have the best seat." });
            Color note = new Color(2.6f, 1.6f, 3f);
            Item(x, new Vector3(-21.5f, 2.9f, -15f), "1-3:quest:notes", 1, note, "lost music note");
            Item(x, new Vector3(25f, 1.5f, -15f), "1-3:quest:notes", 2, note, "lost music note");
            Item(w, new Vector3(26.5f, 3.2f, 1.5f), "1-3:quest:notes", 3, note, "lost music note");
            Item(w, new Vector3(-24.5f, 5f, 11.5f), "1-3:quest:notes", 4, note, "lost music note");
            Item(w, new Vector3(1.5f, 6.2f, 29f), "1-3:quest:notes", 5, note, "lost music note");

            // Wind-harp rune puzzle (on the Festival Isle).
            TreasureChest vault = Chest(x, new Vector3(-24f, 2f, -12f), 120f, "1-3:chest:harpvault", 30, true, "The harps must be played in the right order.", "Festival vault");
            Runes(x, new[] { new Vector3(-24.5f, 2f, -15.5f), new Vector3(-23.8f, 2f, -10.5f), new Vector3(-16f, 2f, -16f), new Vector3(-15.5f, 2f, -11.5f) },
                  Glyphs4, RuneColors, new[] { 1, 3, 0, 2 }, vault, "1-3:runes:harps");
            Lore(x, new Vector3(-21f, 2f, -9f), 0f, "The Festival Song", Gold,
                 "\"The festival opens at night: the MOON rises first.\"", "\"Then the LEAVES dance, then the SUN comes up, and the last STAR waves goodbye.\"");

            // Ring run around the landing isle, ki targets in the sky.
            Rings(w, new Vector3(-3f, 0f, -6.5f), 90f, "1-3:rings:slalom", "Cloud Slalom", 24f, 15, sky,
                  new Vector3(2f, 1.6f, -6.5f), new Vector3(6.5f, 1.6f, -3f), new Vector3(7f, 2.2f, 2.5f), new Vector3(3f, 1.6f, 6.5f),
                  new Vector3(-3f, 1.6f, 6.5f), new Vector3(-6.5f, 2.2f, 2f), new Vector3(-6.5f, 1.6f, -3f));
            // On the Range Islet (PlanetBuilders), mounted on posts round its rim.
            Targets(w, "1-3:targets:sky", "Sky target range", 12,
                    new Vector3(9f, 4.2f, 12.2f), new Vector3(10.8f, 4.8f, 10.6f), new Vector3(13.2f, 4.4f, 11f), new Vector3(13.9f, 4f, 13.9f), new Vector3(9.4f, 4.6f, 15.6f));

            // Lore and chests.
            Lore(w, new Vector3(-6.5f, 0f, -1.5f), 90f, "The Whisper-Ring", Gold,
                 "The ring of light in the sky is the oldest song in the galaxy, frozen into beads.", "The bird-folk say every bead is one note. Nobody has ever played the whole thing.");
            Lore(x, new Vector3(23.5f, 1.5f, -12f), 240f, "Barge Log", new Color(0.7f, 0.85f, 1f),
                 "\"Day 12. Something with a red eye followed us out of the Hollow. It wants the Core signal.\"", "\"Day 13. Engines gone. We're going down near the Ring. If anyone finds this: it is NOT friendly.\"");
            Chest(x, new Vector3(25.5f, 1.5f, -17f), 270f, "1-3:chest:wreck", 12, false, null, "Barge strongbox");
        }

        // =====================================================================
        // F THE HOLLOW CORE: the shard vaults inside the chamber
        // =====================================================================

        public static void HollowCore(Transform w)
        {
            Color violet = new Color(1.5f, 0.8f, 3f);
            Transform x = Empty("Shard Vaults (expansion)", w, Vector3.zero).transform;
            Critter(x, new Vector3(-9f, 0f, -2f), ExploreCritter.Kind.Shardling, 4, 3);
            Critter(x, new Vector3(9f, 0f, -1f), ExploreCritter.Kind.Shardling, 4, 3);
            Critter(x, new Vector3(-6f, 0f, 6f), ExploreCritter.Kind.Shardling, 4, 3);
            Critter(x, new Vector3(10f, 0f, 6f), ExploreCritter.Kind.Shardling, 4, 3);
            Critter(x, new Vector3(-11f, 0f, -8f), ExploreCritter.Kind.Shardling, 5, 4);
            TreasureChest vault = Chest(x, new Vector3(6f, 0f, -14f), 20f, "F:chest:echovault", 40, true, "Three crystal runes guard this vault.", "Echo vault");
            Runes(x, new[] { new Vector3(8.5f, 0f, -12.5f), new Vector3(10.5f, 0f, -10.5f), new Vector3(12.5f, 0f, -8.5f) },
                  new[] { "Sun", "Moon", "Star" }, new[] { RuneColors[0], RuneColors[1], RuneColors[2] }, new[] { 1, 2, 0 }, vault, "F:runes:echo");
            Lore(x, new Vector3(5.5f, 0f, -11.5f), 140f, "The Warden's Echo", violet,
                 "\"I was made to keep the Star-Heart safe. I kept it so safe, nobody could reach it. Not even the light.\"", "\"The MOON hid it, the STAR forgot it, the SUN never found it again.\"");
            Lore(x, new Vector3(8.5f, 0f, -7f), 300f, "The Makers", violet,
                 "The Hollow built guardians: the Warden, and little scouts to find lost Core energy.", "One scout, K-7, never came home.");
            Targets(x, "F:targets:crystal", "Crystal target range", 15,
                    new Vector3(-6f, 5f, 10f), new Vector3(0f, 6.5f, 11f), new Vector3(6f, 5f, 10f), new Vector3(-10f, 4f, 4f), new Vector3(10f, 4f, 4f));
            Chest(x, new Vector3(13.5f, 0f, 0.5f), 270f, "F:chest:shard", 15, false, null, "Crystal chest");
            P.CoinRing(x, new Vector3(0f, 0.8f, 0f), 6f, 8);
        }
    }
}
