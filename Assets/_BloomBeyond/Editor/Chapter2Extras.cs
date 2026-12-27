using UnityEngine;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Explore;
using BloomBeyond.UI;
using static BloomBeyond.EditorTools.Kit;
using static BloomBeyond.EditorTools.PlanetExtras;
using P = BloomBeyond.EditorTools.PlanetKit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Chapter 2's extra content, the same kinds of activity chapter 1's planets have (PlanetExtras): a new area,
    /// local critters (Snappers, Frostbeetles, Cogbugs, Thornlings) with a hunt, a gather quest spread over the
    /// whole planet, a rune puzzle vault, a ring run or a ki target range, sky ledges, chests and lore.
    ///
    /// It also carries the thread between the chapters: old friends from chapter 1 followed Pip through the
    /// warp gate (Lamplighter Mossa, Sergeant Croakley, Maestro Trill), and Grogg's Toad Collectors left their
    /// paperwork everywhere. In the Withered Crown, one of Grogg's own toads (Mudjaw) has changed sides.
    /// Called by each Chapter2Planets.Build*() before the player is placed.
    /// </summary>
    internal static class Chapter2Extras
    {
        private static readonly Color Gold = new Color(1f, 0.85f, 0.45f);
        private static readonly Color ToadGreen = new Color(0.65f, 0.95f, 0.45f);
        private static readonly int[] RuneOrderReef = { 1, 2, 0, 3 };    // Moon, Star, Sun, Leaf
        private static readonly int[] RuneOrderClock = { 0, 2, 3, 1 };   // Sun, Star, Leaf, Moon

        // =====================================================================
        // 2-1 CORALUME: THE TIDEPOOL SHALLOWS (east of the landing atoll, over a plank bridge)
        // =====================================================================

        public static void Coralume(Transform w, Material sand, Material reefRock, Material plank)
        {
            Transform x = Empty("Tidepool Shallows (expansion)", w, Vector3.zero).transform;
            Color reef = new Color(0.5f, 2.4f, 2.2f);

            P.Island("Tidepool Isle", x, new Vector3(21f, 0f, -5f), 6.5f, sand, reefRock);
            P.Block("Tidepool Bridge", x, new Vector3(11.6f, 0.12f, -3f), new Vector3(7.8f, 0.62f, 2.4f), plank);
            // (The coin line along the bridge to this isle is laid by Chapter2Planets.SpreadStandardIsles.)
            P.CoinRing(x, new Vector3(21f, 0.8f, -5f), 3f, 6);
            Particles("Tidepool Sparkle", x, new Vector3(21f, 1.2f, -5f), ParticleGlow("FX_ReefBubble", new Color(0.8f, 1.6f, 2.4f)), new Vector3(12f, 2f, 12f), 8f, 4f, 0.08f, 0.18f, true);
            CreateLight("Tidepool Glow", x, new Vector3(21f, 3f, -5f), LightType.Point, new Color(0.45f, 0.9f, 1f), 2.5f, 14f);

            // Snappers and the hunt.
            Critter(x, new Vector3(18f, 0f, -3f), ExploreCritter.Kind.Snapper);
            Critter(x, new Vector3(23.5f, 0f, -2f), ExploreCritter.Kind.Snapper);
            Critter(x, new Vector3(19f, 0f, -8f), ExploreCritter.Kind.Snapper);
            Critter(x, new Vector3(24f, 0f, -6.5f), ExploreCritter.Kind.Snapper, 4, 3);
            Critter(x, new Vector3(21f, 0f, -2.5f), ExploreCritter.Kind.Snapper);
            Critter(w, new Vector3(-26f, 0f, -4.5f), ExploreCritter.Kind.Snapper, 4, 3);   // One more on the west reef.
            Quest(x, new Vector3(16.8f, 0f, -2f), 250f, "Shellmonger Brine", FolkLook.Frog, new Color(0.45f, 0.9f, 1f), QuestGiver.Mode.Hunt, "2-1:quest:snappers", 5,
                ExploreCritter.Kind.Snapper, 22,
                new[] { "Psst. Botanist. The Snappers have taken over my tidepools. Nasty reef crabs, all claws and opinions.", "Pop FIVE of them for me. Jump on their shells: their claws only point forward.", "When one rears up and clacks, it's about to charge. Step aside!" },
                "Snappers popped: {0}/{1}. Mind the claws!",
                new[] { "Five! My tidepools are mine again.", "Here. Pearls are for the queen; coins are for heroes." },
                new[] { "Not a clack to be heard. Bliss." });

            // Lamplighter Mossa from Glimmermarsh followed the toads through the warp gate to get her lanterns back.
            Quest(w, new Vector3(6.6f, 0f, -3.4f), 230f, "Lamplighter Mossa", FolkLook.Frog, new Color(0.9f, 1f, 0.5f), QuestGiver.Mode.Gather, "2-1:quest:lanterns", 5,
                ExploreCritter.Kind.Snapper, 30,
                new[] { "Botanist! It's me, Mossa! From Glimmermarsh! I lit the lanterns on the boardwalk, remember?", "Grogg's toads came back through the gate and took them AGAIN. 'Tax', they said. Tax!", "They dropped FIVE on the way through this reef. Little green lanterns. Help me bring them home?" },
                "{0} of {1} lanterns. They glow green, like home.",
                new[] { "All five! Glimmermarsh will glow again. Thank you!", "Take these coins. And if you see Grogg... tell him Mossa wants a WORD." },
                new[] { "When this is over I'm lighting every lantern in the Reach. Even the toads'." });
            Color lantern = new Color(1.6f, 2.8f, 0.8f);
            Item(x, new Vector3(25f, 0f, -9f), "2-1:quest:lanterns", 0, lantern, "Glimmermarsh lantern");
            Item(w, new Vector3(-28.5f, 0f, 0.5f), "2-1:quest:lanterns", 1, lantern, "Glimmermarsh lantern");
            Item(w, new Vector3(17.5f, 0f, 23.5f), "2-1:quest:lanterns", 2, lantern, "Glimmermarsh lantern");
            Item(w, new Vector3(-4.5f, 0f, 39.5f), "2-1:quest:lanterns", 3, lantern, "Glimmermarsh lantern");
            Item(x, new Vector3(26.4f, 6.5f, -1.8f), "2-1:quest:lanterns", 4, lantern, "Glimmermarsh lantern");   // On the gull's nest.

            // The coral rune puzzle and the tide vault.
            TreasureChest vault = Chest(x, new Vector3(25.6f, 0f, -4.8f), 270f, "2-1:chest:tidevault", 30, true, "Sealed by the four tide stones...", "Tide vault");
            Runes(x, new[] { new Vector3(18.6f, 0f, -9.8f), new Vector3(20.2f, 0f, -10.6f), new Vector3(21.8f, 0f, -10.6f), new Vector3(23.4f, 0f, -9.8f) },
                  Glyphs4, RuneColors, RuneOrderReef, vault, "2-1:runes:tide");
            Lore(x, new Vector3(16.6f, 0f, -7.6f), 70f, "The Tide Chart", Gold,
                 "\"The MOON pulls the tide in. The STARS steer the fishers home.\"", "\"The SUN wakes the reef, and the kelp LEAF drinks it last.\"", "(Strike the tide stones in that order.)");

            // A launch pad up to a gull's nest of driftwood over the water.
            Pad(x, new Vector3(23.6f, 0f, 0.2f), 24f, reef);
            P.Block("Gull's Nest", x, new Vector3(26.4f, 6f, -1.8f), new Vector3(3f, 0.5f, 3f), plank);
            Chest(x, new Vector3(27.2f, 6f, -2.6f), 200f, "2-1:chest:gullnest", 12, false, null, "Driftwood chest");
            P.CoinRing(x, new Vector3(23.6f, 3.5f, 0.2f), 1f, 4);

            // Paperwork from the Collector, and the reef's own story.
            Lore(w, new Vector3(3.4f, 0f, -7.6f), 200f, "Toll Notice", ToadGreen,
                 "\"BY ORDER OF THE ROYAL COLLECTOR: every shiny thing in the Reach is TAXED.\"", "\"Pearls. Lanterns. Buttons. Especially buttons.\"", "\"Pay up or croak. Signed, K. G.\"  (K. G.? ...King Grogg?)");
            Lore(x, new Vector3(25.8f, 0f, -8.4f), 300f, "Old Shellback's Carving", Gold,
                 "Before the wilting, the reef sang at night. Every coral glowed.", "Then a cold wind came from the old tree at the heart of the Reach, and the songs went quiet one by one.", "Someone has scratched underneath: \"The tree isn't dead. Something is SITTING in it.\"");
        }

        // =====================================================================
        // 2-2 FROSTVEIL: THE FROZEN POND (east of the landing snowfield, over an ice bridge)
        // =====================================================================

        public static void Frostveil(Transform w, Material snow, Material rock, Material ice)
        {
            Transform x = Empty("Frozen Pond (expansion)", w, Vector3.zero).transform;
            Color aurora = new Color(0.6f, 2.4f, 1.5f);

            P.Island("Frozen Pond Isle", x, new Vector3(21f, 0f, -5f), 6.5f, snow, rock, 1.2f);
            P.Block("Pond Ice Bridge", x, new Vector3(11.6f, 0.12f, -3f), new Vector3(7.8f, 0.62f, 2.4f), ice);
            P.Disc("Frozen Pond", x, new Vector3(21f, 0.03f, -5f), 3.2f, 0.06f, ice);
            // (The coin line along the bridge to this isle is laid by Chapter2Planets.SpreadStandardIsles.)
            CreateLight("Pond Glow", x, new Vector3(21f, 3f, -5f), LightType.Point, new Color(0.6f, 0.9f, 1f), 2.5f, 14f);

            // Frostbeetles and the hunt: Sergeant Croakley (chapter 1's Gloop hunt) came through the gate after them.
            Critter(x, new Vector3(18f, 0f, -2.5f), ExploreCritter.Kind.Frostbeetle);
            Critter(x, new Vector3(23.5f, 0f, -2f), ExploreCritter.Kind.Frostbeetle);
            Critter(x, new Vector3(18.5f, 0f, -8.5f), ExploreCritter.Kind.Frostbeetle);
            Critter(x, new Vector3(24.5f, 0f, -7f), ExploreCritter.Kind.Frostbeetle, 4, 3);
            Critter(x, new Vector3(21f, 0f, -9.5f), ExploreCritter.Kind.Frostbeetle);
            Critter(w, new Vector3(-26f, 0f, -4.5f), ExploreCritter.Kind.Frostbeetle, 4, 3);
            Quest(x, new Vector3(16.8f, 0f, -2f), 250f, "Sergeant Croakley", FolkLook.Frog, new Color(0.55f, 1f, 0.6f), QuestGiver.Mode.Hunt, "2-2:quest:beetles", 5,
                ExploreCritter.Kind.Frostbeetle, 22,
                new[] { "Botanist! Sergeant Croakley, Glimmermarsh guard. We bopped Gloops together, remember?", "I followed Grogg's tax-toads through the gate. Lost them in the snow. Found BEETLES instead.", "Frostbeetles. Cold, cranky, and they bite ankles. Pop FIVE and I'll call it a fair trade." },
                "Frostbeetles popped: {0}/{1}. My toes thank you.",
                new[] { "Five! Now I can stand still without being nibbled.", "Payment, as is proper. A sergeant always settles his tab." },
                new[] { "Still no sign of the toads. When you find Grogg, tell him Croakley is WAITING." });

            // The Snow Moths' lantern wicks, scattered by the Collector's sled.
            Quest(w, new Vector3(6.6f, 0f, -3.4f), 230f, "Wickkeeper Ember", FolkLook.Moth, new Color(0.82f, 0.75f, 1f), QuestGiver.Mode.Gather, "2-2:quest:wicks", 5,
                ExploreCritter.Kind.Frostbeetle, 28,
                new[] { "Oh! A warm one. Hello. I'm Ember. I keep the wicks for the moth-lanterns.", "The Collector's sled went by so fast it scattered FIVE of my wicks all over Frostveil.", "Without wicks, no lanterns. Without lanterns... we moths get very, very confused." },
                "{0} of {1} wicks. They glow like little candles!",
                new[] { "Every wick! The lanterns will burn all winter.", "Take these. And please, stay warm. You're the only warm thing out here." },
                new[] { "Look at the lanterns. Moths dance under them all night now." });
            Color wick = new Color(2.6f, 2.0f, 1.0f);
            Item(x, new Vector3(25f, 0f, -9f), "2-2:quest:wicks", 0, wick, "lantern wick");
            Item(w, new Vector3(-28.5f, 0f, 0.5f), "2-2:quest:wicks", 1, wick, "lantern wick");
            Item(w, new Vector3(17.5f, 0f, 23.5f), "2-2:quest:wicks", 2, wick, "lantern wick");
            Item(w, new Vector3(-4.5f, 0f, 39.5f), "2-2:quest:wicks", 3, wick, "lantern wick");
            Item(w, new Vector3(3f, 0f, 28f), "2-2:quest:wicks", 4, wick, "lantern wick");

            // The Aurora Loop: a ring run round the pond.
            Rings(x, new Vector3(16f, 0f, -4f), 0f, "2-2:rings:aurora", "Aurora Loop", 26f, 15, aurora,
                  new Vector3(17.5f, 1.6f, -0.5f), new Vector3(21.5f, 2.0f, 1.2f), new Vector3(25.6f, 1.7f, -1.5f), new Vector3(26.5f, 1.9f, -6f),
                  new Vector3(23.5f, 1.6f, -10.5f), new Vector3(19f, 1.6f, -10.5f), new Vector3(16.2f, 1.5f, -7.5f));

            // Icicle targets hanging over the void.
            Targets(x, "2-2:targets:icicles", "Icicle target range", 12,
                    new Vector3(29.5f, 3f, -3f), new Vector3(30.5f, 4.2f, -7.5f), new Vector3(28.5f, 4.8f, 1.5f), new Vector3(28f, 3.2f, -12f), new Vector3(31f, 5.6f, -5f));
            P.Npc(Models.Species.Moth, x, new Vector3(25.2f, 0f, -3.4f), 80f, "Scout Flicker", new Color(0.82f, 0.75f, 1f), new[]
            {
                "See the glowing icicles out there? Practice targets. We moths can't throw, so we just... look at them.",
                "You can't reach them. Face one and press E: you'll flick a ki shot right at it!",
                "Hit all five and the scouts' prize is yours.",
            });

            // A sky ledge, a chest on the pond, and lore.
            Pad(x, new Vector3(18.4f, 0f, -11f + 1.2f), 24f, aurora);
            P.Block("Frost Ledge", x, new Vector3(15.6f, 6f, -12.6f), new Vector3(3f, 0.5f, 3f), ice);
            Chest(x, new Vector3(15.2f, 6f, -13.2f), 30f, "2-2:chest:frostledge", 14, false, null, "Frosted chest");
            Chest(x, new Vector3(21f, 0.05f, -5f), 180f, "2-2:chest:pond", 10, false, null, "Chest frozen in the pond");
            Lore(x, new Vector3(25.6f, 0f, -8.2f), 300f, "The Moth Lullaby", Gold,
                 "\"Hush now, little wing, the aurora's on its way,\"", "\"the lanterns keep the dark at bay, till spring comes back to stay.\"", "Underneath, smaller: \"Spring hasn't come back in a hundred days.\"");
            Lore(w, new Vector3(3.4f, 0f, -7.6f), 200f, "Collector's Ledger (dropped)", ToadGreen,
                 "\"FROSTVEIL: 40 moth-lanterns. 12 snowglobes. 1 very nice scarf.\"", "\"Paid: none. Moths: 'confused'. Royal Collector's cut: ALL OF IT.\"", "\"Deliver to: the Thorned One, the Withered Crown.\"  (Grogg works for someone...)");
        }

        // =====================================================================
        // 2-3 CLOCKWOOD: THE TINKER'S YARD (east of the clock square, inside the forest wall)
        // =====================================================================

        public static void Clockwood(Transform w, Material stone, Material brass, Material wood)
        {
            Transform x = Empty("Tinker's Yard (expansion)", w, Vector3.zero).transform;
            Color tick = new Color(3f, 2.0f, 0.6f);

            P.Disc("Tinker's Yard", x, new Vector3(15.5f, 0.02f, 27f), 5.5f, 0.1f, stone);
            P.Block("Yard Fence", x, new Vector3(19.6f, 0.7f, 27f), new Vector3(0.3f, 0.7f, 9f), wood);
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cylinder, "Fence Post", x, new Vector3(19.6f, 0.8f, 23f + i * 2f), new Vector3(0.22f, 0.8f, 0.22f), brass);
            P.CoinRing(x, new Vector3(15.5f, 0.8f, 27f), 3f, 6);
            CreateLight("Yard Lamp", x, new Vector3(15.5f, 3.5f, 27f), LightType.Point, new Color(1f, 0.8f, 0.5f), 2.5f, 14f);

            // Cogbugs and the hunt.
            Critter(x, new Vector3(13.5f, 0f, 23f), ExploreCritter.Kind.Cogbug);
            Critter(x, new Vector3(17.5f, 0f, 24f), ExploreCritter.Kind.Cogbug);
            Critter(x, new Vector3(13f, 0f, 29.5f), ExploreCritter.Kind.Cogbug);
            Critter(x, new Vector3(17.5f, 0f, 30f), ExploreCritter.Kind.Cogbug, 4, 3);
            Critter(x, new Vector3(15.5f, 0f, 21.5f), ExploreCritter.Kind.Cogbug);
            Critter(w, new Vector3(-16f, 0f, -4f), ExploreCritter.Kind.Cogbug, 4, 3);
            Quest(x, new Vector3(12f, 0f, 25f), 100f, "Clocksmith Tally", FolkLook.Bird, new Color(1f, 0.78f, 0.4f), QuestGiver.Mode.Hunt, "2-3:quest:cogbugs", 5,
                ExploreCritter.Kind.Cogbug, 22,
                new[] { "Tick! You there! My Cogbugs got wound too tight when the clocks stopped. Now they just... charge.", "Pop FIVE of them. Jump on the wind-up key on their backs: it unwinds them for good.", "When the eye flashes amber, it's winding up to ram. Hop over it!" },
                "Cogbugs unwound: {0}/{1}. Tick, tock, keep going!",
                new[] { "Five! My yard is quiet again. Well, ticking. The GOOD kind of ticking.", "For your trouble. Exact change, of course." },
                new[] { "I'm building a NICE Cogbug. It fetches. Slowly." });

            // Maestro Trill (chapter 1's Whisper-Ring conductor) chased the music through the gate.
            Quest(x, new Vector3(13.4f, 0f, 32.6f), 150f, "Maestro Trill", FolkLook.Bird, new Color(0.7f, 0.9f, 1f), QuestGiver.Mode.Gather, "2-3:quest:whistles", 5,
                ExploreCritter.Kind.Cogbug, 28,
                new[] { "Botanist! Bravissimo, it is you! Maestro Trill, of the Whisper-Ring festival!", "I heard Clockwood had the finest cuckoos in the galaxy. Then the clocks stopped, and the cuckoos dropped their WHISTLES.", "FIVE golden whistles, scattered all over the wood. Without them... the cuckoos only cough. Find them?" },
                "{0} of {1} whistles. I can almost hear the overture!",
                new[] { "All five! Listen... no, wait for it... PERFECT pitch.", "Your fee, maestro. And a front-row seat at the next concert." },
                new[] { "The cuckoos sing on the hour now. In harmony! I may never leave." });
            Color whistle = new Color(3f, 2.4f, 0.8f);
            Item(x, new Vector3(18f, 0f, 33f), "2-3:quest:whistles", 0, whistle, "golden whistle");
            Item(w, new Vector3(-15f, 2.7f, 9.6f), "2-3:quest:whistles", 1, whistle, "golden whistle");
            Item(w, new Vector3(-7f, 0f, 4f), "2-3:quest:whistles", 2, whistle, "golden whistle");
            Item(w, new Vector3(-12f, 0f, 16.5f), "2-3:quest:whistles", 3, whistle, "golden whistle");
            Item(w, new Vector3(8.6f, 0f, 21f), "2-3:quest:whistles", 4, whistle, "golden whistle");

            // The chime-stone puzzle and the clocksmith's vault.
            TreasureChest vault = Chest(x, new Vector3(15.5f, 0f, 35.2f), 180f, "2-3:chest:chimevault", 30, true, "Locked by the four chime stones...", "Clocksmith's vault");
            Runes(x, new[] { new Vector3(12.8f, 0f, 30.2f + 1.6f), new Vector3(14.4f, 0f, 32.8f), new Vector3(16.6f, 0f, 32.8f), new Vector3(18.2f, 0f, 31.8f) },
                  Glyphs4, RuneColors, RuneOrderClock, vault, "2-3:runes:chimes");
            Lore(x, new Vector3(18.6f, 0f, 35f), 230f, "The Clocksmith's Rhyme", Gold,
                 "\"The SUN rings noon, the STARS ring late,\"", "\"the LEAF rings autumn at the gate, and last the MOON, to close the day.\"", "(Strike the chime stones in that order.)");

            // Ki targets: old pendulum weights hung over the yard.
            Targets(x, "2-3:targets:pendulums", "Pendulum target range", 12,
                    new Vector3(18.5f, 4f, 21.5f), new Vector3(19f, 5.2f, 25f), new Vector3(18.5f, 3.6f, 28.5f), new Vector3(19f, 5.8f, 31f), new Vector3(18.5f, 4.4f, 34f));

            // A sky ledge on top of a giant cog, reached from the yard.
            Pad(x, new Vector3(12.2f, 0f, 21.4f), 24f, tick);
            P.Disc("Giant Cog Ledge", x, new Vector3(11.2f, 6f, 18.4f), 1.7f, 0.3f, brass);
            Chest(x, new Vector3(11.2f, 6f, 18.4f), 160f, "2-3:chest:cogledge", 14, false, null, "Brass chest");

            Lore(w, new Vector3(-3.6f, 0f, -6.4f), 20f, "Tax Receipt (crumpled)", ToadGreen,
                 "\"RECEIVED from Clockwood: 300 cogs, 7 cuckoo clocks, the Grand Mainspring.\"", "\"Note to self: the Thorned One says the trees must stop growing. Why stop the CLOCKS?\"", "\"...Not my business. I am just the Collector. Ribbit.\"");
        }

        // =====================================================================
        // 2F THE WITHERED CROWN: thornlings on the heartwood floor, a toad who changed sides
        // =====================================================================

        public static void WitheredCrown(Transform w)
        {
            Transform x = Empty("Crown Extras", w, Vector3.zero).transform;
            Critter(x, new Vector3(-11f, 0f, 8f), ExploreCritter.Kind.Thornling);
            Critter(x, new Vector3(11.5f, 0f, 9f), ExploreCritter.Kind.Thornling);
            Critter(x, new Vector3(12.5f, 0f, -7f), ExploreCritter.Kind.Thornling, 4, 3);
            Critter(x, new Vector3(-11.5f, 0f, -8f), ExploreCritter.Kind.Thornling);
            Critter(x, new Vector3(-2.5f, 0f, 3f), ExploreCritter.Kind.Thornling, 4, 3);
            Critter(x, new Vector3(3f, 0f, 13f), ExploreCritter.Kind.Thornling);
            Quest(x, new Vector3(-3.2f, 0f, -7.2f), 200f, "Mudjaw (off duty)", FolkLook.Frog, ToadGreen, QuestGiver.Mode.Hunt, "2F:quest:thornlings", 5,
                ExploreCritter.Kind.Thornling, 30,
                new[] { "Don't hit me! I'm Mudjaw. Grogg's biggest toad. FORMER biggest toad. I quit.", "The Thorned One promised us all the shiny things in the Reach. He never said the trees would DIE.", "His Thornlings sprout out of the floor here. Pop FIVE, and I'll know I picked the right side." },
                "Thornlings popped: {0}/{1}. Ribbit. That means 'well done'.",
                new[] { "Five! You're tougher than you look. And you look small.", "Here. The Collector's tax money. I think it should go to someone who's FIXING things." },
                new[] { "When this is over, I'm carrying every lantern home myself. All of them. It's the least I can do." });
            Chest(x, new Vector3(-13f, 0f, 5f), 110f, "2F:chest:rootnook", 16, false, null, "Root-wrapped chest");
            Chest(x, new Vector3(13.5f, 0f, -3.5f), 250f, "2F:chest:sapnook", 16, false, null, "Sap-sealed chest");
            Lore(x, new Vector3(13.4f, 0f, 2.6f), 260f, "The First Wilting", Gold,
                 "The Evergreen Heart fed every world in the Reach: reefs, snow, clocks, all of it.", "A seed of thorns fell into it from somewhere very far and very dark, and began to drink.", "\"The Heart is not dying,\" someone has carved. \"It is being EATEN.\"");
            Lore(x, new Vector3(-9.4f, 0f, -10.4f), 40f, "Grogg's Crown Receipt", ToadGreen,
                 "\"ONE (1) crown of thorns, given to K. Grogg, in exchange for: everything shiny, forever.\"", "\"Small print: the Thorned One may also keep the frogs' home planet.\"", "Under it, in very shaky handwriting: \"...I didn't read the small print.\"");
        }
    }
}
