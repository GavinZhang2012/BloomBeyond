using System;
using System.Collections;
using BloomBeyond.Core;
using UnityEngine;
using Slide = BloomBeyond.Story.StoryIntroDirector.Slide;
using Panel = BloomBeyond.Story.StoryIntroDirector.Panel;

namespace BloomBeyond.Story
{
    /// <summary>
    /// The illustrated story chapters (same manga-panel style as the opening story), each played once, right
    /// before the game introduces something new:
    ///   training    Cold open, before Corvus's lessons: J, K, Shift and holding I.
    ///   planet_1-1  First landing on Glimmermarsh: exploring (bop critters, E to talk, help villagers).
    ///   core_1      Galaxy Map after the first Power Core: L, the Vanish Strike (cracks armor).
    ///   planet_1-2  First landing on Cinder-4: Sensei Obsidian's five combo moves.
    ///   core_2      Galaxy Map after the second Power Core: the Star-Bloom Burst (hold / tap I).
    ///   planet_1-3  First landing on Whisper-Ring: Flash-Step through the Storm-Crow's shockwaves.
    ///   core_3      Galaxy Map after the third Power Core: the Bloom Supernova (;).
    ///   planet_F    First landing in the Hollow Core: Lumen's warning about the Hollow Knights.
    /// The game is paused underneath; Esc / SKIP skips. Each chapter is saved as seen (story flag "chapter_id").
    /// To change the art, swap the PNG in Resources/Story (same name).
    /// </summary>
    public static class StoryChapters
    {
        public static readonly string[] Ids =
        {
            "training", "planet_1-1", "core_1", "planet_1-2", "core_2", "planet_1-3", "core_3", "planet_F",
            // Chapter 2: the Verdant Reach.
            "chapter2", "planet_2-1", "seed_1", "planet_2-2", "seed_2", "planet_2-3", "seed_3", "planet_2F",
        };

        /// <summary>Off for the automated playthrough (-bbtest), which can't press through story pictures.</summary>
        public static bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-bbtest") < 0;

        public static bool Playing => current != null;
        private static StoryIntroDirector current;

        public static string Flag(string id) => "chapter_" + id;

        /// <summary>
        /// Plays the chapter if it hasn't been seen, then calls done. If it has been seen (or doesn't exist), calls
        /// done right away. Returns true if the chapter is playing.
        /// </summary>
        public static bool Play(string id, Action done = null)
        {
            Slide[] slides = Get(id);
            if (!Enabled || slides == null || current != null || GameFlow.Instance == null || StoryFlags.Has(Flag(id)))
            {
                done?.Invoke();
                return false;
            }
            StoryFlags.Set(Flag(id));   // Seen as soon as it starts, so skipping (or quitting) never replays it.
            current = StoryIntroDirector.PlayChapter(slides, () => { current = null; done?.Invoke(); });
            return true;
        }

        /// <summary>For coroutines: plays the chapter (if unseen) and waits until the game is back.</summary>
        public static IEnumerator PlayAndWait(string id)
        {
            bool back = false;
            Play(id, () => back = true);
            while (!back) yield return null;
        }

        private static Texture2D Art(string name) => Resources.Load<Texture2D>("Story/" + name);

        /// <summary>Chapter 2 art: its own picture if one has been added to Resources/Story, else a stand-in from chapter 1.</summary>
        private static Texture2D Art(string name, string standIn) => Art(name) ?? Art(standIn);

        private static Panel P2(string art, string standIn, string name, string title, int line, bool right, Color accent)
        {
            Panel p = P(art, name, title, line, right, accent);
            p.image = Art(art, standIn);
            return p;
        }

        private static Slide Card2(string art, string standIn, string stamp, string sub, Vector2 pan)
        {
            Slide s = TitleCard(art, stamp, sub, pan);
            s.image = Art(art, standIn);
            return s;
        }

        private static Slide Page2(string art, string standIn, Panel panel, string stamp, string stampSub, params string[] lines) => new Slide
        {
            image = Art(art, standIn), zoomFrom = 1.05f, zoomTo = 1.2f, panFrom = new Vector2(-0.3f, 0.1f), panTo = new Vector2(0.2f, 0f),
            panels = panel != null ? new[] { panel } : new Panel[0], lines = lines,
            stamp = stamp ?? "", stampSub = stampSub ?? "", stampLine = stamp != null ? lines.Length - 1 : 0,
        };

        private static readonly Color Reef = new Color(0.35f, 0.85f, 1f), Frost = new Color(0.75f, 0.9f, 1f), Brass = new Color(1f, 0.75f, 0.35f), Leaf = new Color(0.55f, 1f, 0.45f);

        // Panel spots: a picture on the right or the left of the screen, tilted toward the middle.
        private static readonly Vector2 Right = new Vector2(0.73f, 0.42f), Left = new Vector2(0.26f, 0.42f);
        private static readonly Color Mint = new Color(0.4f, 1f, 0.75f), Gold = new Color(1f, 0.82f, 0.2f), Ember = new Color(1f, 0.5f, 0.2f),
                                      Violet = new Color(0.75f, 0.5f, 1f), Sky = new Color(0.45f, 0.8f, 1f), Moth = new Color(0.8f, 0.7f, 1f);

        private static Panel P(string art, string name, string title, int line, bool right, Color accent) => new Panel
        {
            image = Art(art), name = name, title = title, line = line, at = right ? Right : Left, tilt = right ? -4f : 4f, accent = accent,
        };

        /// <summary>A One Piece-style episode title card: just the picture and a slammed-in title.</summary>
        private static Slide TitleCard(string art, string stamp, string sub, Vector2 pan, float zoom = 1.25f) => new Slide
        {
            image = Art(art), stamp = stamp, stampSub = sub, lines = new string[0], minSeconds = 2.8f,
            zoomFrom = zoom, zoomTo = zoom - 0.15f, panFrom = pan, panTo = new Vector2(pan.x, pan.y * 0.4f),
        };

        public static Slide[] Get(string id)
        {
            switch (id)
            {
                case "training": return new[]
                {
                    TitleCard("ch_coldopen", "CHAPTER 1", "THE WANDERER'S LESSON", new Vector2(-0.3f, 0f)),
                    new Slide
                    {
                        image = Art("ch_coldopen"), zoomFrom = 1.0f, zoomTo = 1.15f, panFrom = new Vector2(-0.4f, 0f), panTo = new Vector2(0.3f, 0.1f),
                        panels = new[] { P("corvus", "CORVUS", "The Wanderer", 0, true, Gold) },
                        lines = new[]
                        {
                            "Deep in the swamp, MUDJAW knocked the Botanist flat. Then a cloaked stranger stepped in and sent him flying: CORVUS.",
                            "\"You fight like a seedling in a storm. If you mean to walk this swamp, you'll need to stand your ground.\"",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_coldopen"), stamp = "LEARN TO FIGHT!", stampSub = "J  ·  K  ·  SHIFT  ·  HOLD I", stampLine = 1,
                        zoomFrom = 1.3f, zoomTo = 1.15f, panFrom = new Vector2(0.4f, -0.2f), panTo = new Vector2(0.1f, 0.1f),
                        panels = new[] { P("botanist", "THE BOTANIST", "Not a Fighter... Yet", 0, false, Mint) },
                        lines = new[]
                        {
                            "Every fighter starts with nothing. Right now, every one of the Botanist's move boxes is crossed out.",
                            "Watch Corvus, then copy him: J to strike, K to shoot seeds, Shift to Flash-Step, and hold I to gather Bloom Energy.",
                        },
                    },
                };

                case "planet_1-1": return new[]
                {
                    TitleCard("ch_village", "CHAPTER 2", "THE LANTERN VILLAGE", new Vector2(0f, 0.3f)),
                    new Slide
                    {
                        image = Art("ch_village"), zoomFrom = 1.05f, zoomTo = 1.2f, panFrom = new Vector2(0f, 0.5f), panTo = new Vector2(0.2f, 0.2f),
                        panels = new[] { P("ribbit", "ELDER RIBBIT", "Keeper of Glimmermarsh", 1, true, Mint) },
                        lines = new[]
                        {
                            "Glimmermarsh: a mushroom village in the fen, under a night sky with no lanterns left.",
                            "ELDER RIBBIT watches over what's left. The villagers are in trouble, and they need a helping hand.",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_village"), stamp = "EXPLORE!", stampSub = "SPACE TO BOP  ·  E TO TALK", stampLine = 1,
                        zoomFrom = 1.3f, zoomTo = 1.15f, panFrom = new Vector2(-0.4f, -0.2f), panTo = new Vector2(-0.1f, 0.1f),
                        panels = new[] { P("gloop", "GLOOPS", "Wobbly Swamp Critters", 0, false, Gold) },
                        lines = new[]
                        {
                            "On a planet, you don't fight with your fists. Jump on critters like the wobbly GLOOPS to bop them.",
                            "Press E to talk to anyone with a \"!\" and help them out. Help enough of them, and the way forward opens.",
                        },
                    },
                };

                case "core_1": return new[]
                {
                    TitleCard("ch_hideout", "POWER UP!", "THE VANISH STRIKE", new Vector2(0.2f, 0.2f)),
                    new Slide
                    {
                        image = Art("ch_hideout"), zoomFrom = 1.0f, zoomTo = 1.15f, panFrom = new Vector2(-0.3f, 0f), panTo = new Vector2(0.3f, 0.1f),
                        panels = new[] { P("toadguard", "THE TOAD GANG", "Beaten... For Now", 0, true, Mint) },
                        lines = new[]
                        {
                            "King Grogg's gang ran for the reeds, and Glimmermarsh's lanterns shone again.",
                            "But the next world is tougher. On Cinder-4, the enemies wear ARMOR.",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_forge"), stamp = "PRESS L!", stampSub = "VANISH STRIKE", stampLine = 1,
                        zoomFrom = 1.2f, zoomTo = 1.05f, panFrom = new Vector2(0.4f, 0f), panTo = new Vector2(0f, 0.1f),
                        panels = new[] { P("brakka", "BRAKKA", "The Forge Knight", 0, false, Ember) },
                        lines = new[]
                        {
                            "Normal hits just CLANK off slag shells and cracked rock. And BRAKKA the Forge Knight is waiting.",
                            "So vanish, and strike with everything. Press L: the VANISH STRIKE cracks armor wide open.",
                        },
                    },
                };

                case "planet_1-2": return new[]
                {
                    TitleCard("slide3_cinder", "CHAPTER 3", "THE BURNING CANYON", new Vector2(1f, 0.2f), 1.65f),
                    new Slide
                    {
                        image = Art("slide3_cinder"), zoomFrom = 1.35f, zoomTo = 1.5f, panFrom = new Vector2(1f, 0.3f), panTo = new Vector2(1f, 0f),   // Keeps the bright wall at the left out of frame.
                        panels = new[] { P("obsidian", "SENSEI OBSIDIAN", "Master of Cinder-4", 1, true, Ember) },
                        lines = new[]
                        {
                            "Cinder-4: a canyon of ash and lava, home of the Rock Nomads.",
                            "Their old master, SENSEI OBSIDIAN, taught them to break boulders with their bare fists.",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_forge"), stamp = "COMBO ARTS!", stampSub = "W OR SHIFT + J · K · L", stampLine = 1,
                        zoomFrom = 1.05f, zoomTo = 1.2f, panFrom = new Vector2(-0.3f, 0f), panTo = new Vector2(0.2f, 0.1f),
                        panels = new[] { P("botanist", "THE BOTANIST", "Ready to Learn", 0, false, Mint) },
                        lines = new[]
                        {
                            "Find him, and he'll show you five combo moves: Meteor Smash, Rising Dragon, Comet Rush, Spirit Barrage and Phantom Step.",
                            "Hold W or Shift while you strike. Mix the moves together, and nothing will stand in your way.",
                        },
                    },
                };

                case "core_2": return new[]
                {
                    TitleCard("ch_galaxy", "POWER UP!", "THE STAR-BLOOM BURST", new Vector2(0f, 0f)),
                    new Slide
                    {
                        image = Art("ch_galaxy"), zoomFrom = 1.0f, zoomTo = 1.2f, panFrom = new Vector2(-0.3f, 0f), panTo = new Vector2(0.2f, 0f),
                        panels = new[] { P("corvus", "CORVUS", "Watching From Afar", 1, true, Gold) },
                        lines = new[]
                        {
                            "Two Power Cores now hum inside the little ship. Their light is seeping into the Botanist.",
                            "Far away, CORVUS smiles. \"Good. The seed is starting to bloom.\"",
                        },
                    },
                    new Slide
                    {
                        image = Art("slide5_title"), stamp = "HOLD I, TAP I!", stampSub = "STAR-BLOOM BURST", stampLine = 1,
                        zoomFrom = 1.25f, zoomTo = 1.05f, panFrom = new Vector2(0.3f, -0.2f), panTo = new Vector2(0f, 0.15f),
                        panels = new[] { P("botanist", "THE BOTANIST", "Blooming Brighter", 0, false, Mint) },
                        lines = new[]
                        {
                            "The Cores' light pours into the Bloom Gauge, and now the Botanist can set it free.",
                            "Hold I to charge the Bloom Gauge. When it's full, tap I to BURST!",
                        },
                    },
                };

                case "planet_1-3": return new[]
                {
                    TitleCard("ch_ring", "CHAPTER 4", "THE CLOUD KINGDOM", new Vector2(0f, 0.4f)),
                    new Slide
                    {
                        image = Art("ch_ring"), zoomFrom = 1.05f, zoomTo = 1.2f, panFrom = new Vector2(-0.2f, 0.5f), panTo = new Vector2(0.2f, 0.3f),
                        lines = new[]
                        {
                            "Whisper-Ring: a kingdom of floating islands and white temples, high above the clouds.",
                            "But the sky is restless. Something up there is singing a storm.",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_crowarena"), stamp = "FLASH-STEP!", stampSub = "PRESS SHIFT", stampLine = 1,
                        zoomFrom = 1.2f, zoomTo = 1.05f, panFrom = new Vector2(-0.4f, 0f), panTo = new Vector2(0f, 0.1f),
                        panels = new[] { P("crow", "THE STORM-CROW", "Singer of the Storm", 0, true, Sky) },
                        lines = new[]
                        {
                            "The STORM-CROW sings shockwaves too tall to jump.",
                            "Don't jump. Flash-Step! Shift makes you untouchable for a moment, so dash right through them.",
                        },
                    },
                };

                case "core_3": return new[]
                {
                    TitleCard("slide1_galaxy", "POWER UP!", "THE BLOOM SUPERNOVA", new Vector2(0f, 0.3f)),
                    new Slide
                    {
                        image = Art("slide1_galaxy"), zoomFrom = 1.0f, zoomTo = 1.15f, panFrom = new Vector2(0f, 0.4f), panTo = new Vector2(0f, 0f),
                        panels = new[] { P("botanist", "THE BOTANIST", "Full Bloom", 1, true, Mint) },
                        lines = new[]
                        {
                            "All three Power Cores! The whole sector hums with light again.",
                            "And the Botanist's bloom has grown too big to hold in.",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_galaxy"), stamp = "PRESS ;", stampSub = "BLOOM SUPERNOVA", stampLine = 1,
                        zoomFrom = 1.3f, zoomTo = 1.1f, panFrom = new Vector2(0f, 0f), panTo = new Vector2(0.2f, 0f),
                        lines = new[]
                        {
                            "Press ; to unleash the BLOOM SUPERNOVA. It blasts every enemy around you.",
                            "But it burns bright and fast. After one, it needs a long rest.",
                        },
                    },
                };

                case "planet_F": return new[]
                {
                    TitleCard("ch_hollowcore", "FINAL CHAPTER", "THE HOLLOW CORE", new Vector2(0f, 0.2f)),
                    new Slide
                    {
                        image = Art("ch_hollowcore"), zoomFrom = 1.05f, zoomTo = 1.2f, panFrom = new Vector2(-0.3f, 0.2f), panTo = new Vector2(0.2f, 0f),
                        panels = new[] { P("lumen", "LUMEN THE MOTH", "Follower of Every Light", 0, true, Moth) },
                        lines = new[]
                        {
                            "LUMEN flutters close, wings trembling. \"Botanist... the pedestals here are locked in crystal.\"",
                            "\"The HOLLOW KNIGHTS feed the locks. Once, they guarded the Star-Heart. Now they guard the dark.\"",
                        },
                    },
                    new Slide
                    {
                        image = Art("ch_barracks"), stamp = "BEWARE!", stampSub = "THE HOLLOW KNIGHTS", stampLine = 1,
                        zoomFrom = 1.2f, zoomTo = 1.05f, panFrom = new Vector2(0.3f, 0f), panTo = new Vector2(-0.1f, 0.1f),
                        panels = new[] { P("warden", "THE HOLLOW WARDEN", "Waiting in the Dark", 0, false, Violet) },
                        lines = new[]
                        {
                            "Three halls, three locks, and Knights in every one. Break the locks, then set the three Power Cores on their pedestals.",
                            "Then the crystal door will open... and behind it, the WARDEN is waking.",
                        },
                    },
                };

                // =============== CHAPTER 2: THE VERDANT REACH ===============

                case "chapter2": return new[]
                {
                    Card2("ch2_reach", "slide1_galaxy", "CHAPTER 2", "THE VERDANT REACH", new Vector2(0f, 0.3f)),
                    Page2("ch2_reach", "slide1_galaxy", P2("ch2_sprout", "lumen", "THE SPROUT", "Born from the Warden's Seed", 0, true, Leaf), null, null,
                        "The lonely seed at the heart of the Hollow Core sprouted at last. Its very first leaf turned, and pointed past the warp gate.",
                        "Beyond the gate lay the VERDANT REACH: a sector of reefs, snowfields and clockwork forests, all fed by one great tree."),
                    Page2("ch2_crown", "ch_hollowcore", P2("ch2_wiltking", "warden", "THE WILT KING", "Self-Crowned Gardener", 0, false, Leaf), "A NEW JOURNEY!", "SEEK THE VERDANT SEEDS",
                        "But the tree's heart, the EVERGREEN HEART, is being drained. A king of thorns sits in its crown, drinking its light.",
                        "Three worlds hide three VERDANT SEEDS. Gather them, and the Withered Crown can bloom again."),
                };

                case "planet_2-1": return new[]
                {
                    Card2("ch2_coralume", "ch_village", "CHAPTER 2-1", "THE GLOWING REEF", new Vector2(0f, 0.3f)),
                    Page2("ch2_coralume", "ch_village", P2("ch2_nacre", "ribbit", "QUEEN NACRE", "Keeper of the Pearl Lagoon", 1, true, Reef), null, null,
                        "Coralume: an atoll of glowing coral, tide pools and shell houses, under a sky full of jellyfish lights.",
                        "QUEEN NACRE's three Moon Pearls keep the reef glowing. CAPTAIN CLAWDETTE's crew stole every one."),
                    Page2("ch2_coralume", "ch_village", P2("ch2_clawdette", "toadguard", "CAPTAIN CLAWDETTE", "Terror of the Tides", 0, false, Ember), "FIND THE PEARLS!", "3 MOON PEARLS",
                        "The pirates scattered the pearls across the atoll. One even sits in their bilge-cave, behind their toughest crew.",
                        "Find all three, and the Queen will part the tide to Clawdette's wrecked flagship."),
                    Page2("ch2_coralume", "ch_village", P2("ch2_grogg", "toadguard", "KING GROGG", "The Royal Collector", 1, true, Ember), "HE'S BACK!", "THE TOAD RETURNS",
                        "Then a croak rolled across the lagoon. A very familiar croak. The Marsh-Toad Bandit, King Grogg, now in a crown of thorns.",
                        "\"Royal Collector to the Wilt King,\" he grins. \"Every light in the Reach pays a toll. And YOU, sprout, owe me lanterns.\""),
                };

                case "seed_1": return new[]
                {
                    Card2("ch2_seed", "ch_galaxy", "SEED #1", "IT TAKES ROOT", new Vector2(0f, 0f)),
                    Page2("ch2_seed", "ch_galaxy", P2("ch2_corvus", "corvus", "CORVUS", "An Uneasy Ally", 1, true, Gold), "+1 HEART!", "VERDANT SEEDS GROW YOU",
                        "The first Verdant Seed hums in the Botanist's hands, then sinks in like warm sunlight.",
                        "\"Keep them close,\" Corvus says over the radio. \"Every seed you carry makes you harder to wilt.\""),
                    Page2("ch2_seed", "ch_galaxy", P2("ch2_corvus", "corvus", "CORVUS", "Worried", 0, false, Gold), null, null,
                        "\"Grogg, working for a king? That toad never worked for anyone.\" A long pause on the radio.",
                        "\"Unless somebody promised him more than lanterns. Watch your back, sprout. I'll watch the sky.\""),
                };

                case "planet_2-2": return new[]
                {
                    Card2("ch2_frostveil", "ch_ring", "CHAPTER 2-2", "THE SILENT SNOW", new Vector2(0f, 0.4f)),
                    Page2("ch2_frostveil", "ch_ring", P2("lumen", "lumen", "LUMEN THE MOTH", "Home at Last", 0, true, Moth), null, null,
                        "Frostveil: pine forests under endless snow, lit by the lamps of the Snow Moths. Lumen's home.",
                        "But the lamps are out. The moths are sealed inside blocks of black ice, and the forest has gone silent."),
                    Page2("ch2_frostveil", "ch_crowarena", P2("ch2_rimefang", "crow", "RIMEFANG", "The Frost Wolf", 0, false, Frost), "BREAK THE ICE!", "SMASH 3 ICE PRISONS",
                        "RIMEFANG, the Wilt King's frost wolf, froze them so their light can't reach the sky.",
                        "Smash the ice prisons (E) and free the moths. Then follow the howling to the wolf's den."),
                    Page2("ch2_frostveil", "ch_ring", P2("ch2_grogg", "toadguard", "KING GROGG", "Collecting the Toll", 1, true, Ember), "A REMATCH!", "THE ROYAL COLLECTOR",
                        "And on the western floe, guarding the first ice prison like a toll booth, sits King Grogg himself.",
                        "\"Last time you got lucky, sprout. This time I've got a KING behind me.\""),
                };

                case "seed_2": return new[]
                {
                    Card2("ch2_seed", "slide5_title", "SEED #2", "GROWING STRONGER", new Vector2(0.2f, 0f)),
                    Page2("ch2_seed", "slide5_title", P2("ch2_sprout", "botanist", "THE BOTANIST", "Rooted and Ready", 0, true, Mint), null, null,
                        "Two seeds now, and two new hearts. The Snow Moths' lamps light up the whole sky over Frostveil.",
                        "Lumen stays behind to rebuild with her people. \"Go,\" she says. \"Clockwood needs you more than we do.\""),
                    Page2("ch2_seed", "slide5_title", P2("ch2_grogg", "toadguard", "KING GROGG", "Beaten Twice", 1, true, Ember), null, null,
                        "Grogg limped away across the ice, muttering. \"The King promised me every light in two sectors. Two!\"",
                        "\"...He never said what happens to the places that go DARK.\" For the first time, the toad looked back."),
                };

                case "planet_2-3": return new[]
                {
                    Card2("ch2_clockwood", "slide3_cinder", "CHAPTER 2-3", "THE WOUND-UP FOREST", new Vector2(0.6f, 0.2f)),
                    Page2("ch2_clockwood", "ch_forge", P2("ch2_cogsworth", "obsidian", "MASTER COGSWORTH", "Clockmaker of the Wood", 1, true, Brass), null, null,
                        "Clockwood: a forest where the trees grow gears and the birds keep time. Its great clocks wind the seasons.",
                        "MASTER COGSWORTH built them all. Now they're jammed, and spring will never come."),
                    Page2("ch2_clockwood", "ch_forge", P2("ch2_ticktock", "brakka", "TICK-TOCK", "The Clockwork Mantis", 0, false, Brass), "RING THE BELLS!", "3 GREAT CLOCK BELLS",
                        "The Wilt King's clockwork mantis, TICK-TOCK, cut the bell ropes and caged the great clocks.",
                        "Ring the three clock bells (E) to restart time. Then the mantis has nowhere left to hide."),
                    Page2("ch2_clockwood", "ch_forge", P2("ch2_cogsworth", "obsidian", "MASTER COGSWORTH", "Keeper of a Secret", 0, false, Brass), "THE TRUTH", "WHO IS THE WILT KING?",
                        "\"He was the Reach's Head Gardener, once. My oldest friend. I built him a crown of clockwork that counted the Heart's years.\"",
                        "\"One day it told him the Heart was growing old. He stopped sleeping. Then he stopped sharing. Then he stopped being HIM.\""),
                };

                case "seed_3": return new[]
                {
                    Card2("ch2_seed", "slide1_galaxy", "SEED #3", "THE CROWN AWAITS", new Vector2(0f, 0.3f)),
                    Page2("ch2_crown", "ch_hollowcore", P2("ch2_corvus", "corvus", "CORVUS", "Waiting at the Crown", 1, true, Gold), "TO THE CROWN!", "PLANT THE SEEDS",
                        "Three Verdant Seeds. The Withered Crown's bark cracks open, and a path winds into the world-tree.",
                        "\"I'll be at the roots,\" Corvus says. \"Last time I stood against you. This time I stand beside you.\""),
                    Page2("ch2_crown", "ch_barracks", P2("ch2_grogg", "toadguard", "A CROAKY VOICE", "On Corvus's Radio", 0, false, Ember), "CORVUS!", "TAKEN",
                        "Then the radio screeches. Thorns. A struggle. Silence. And a new voice, low and croaky, on Corvus's channel:",
                        "\"The King's got your bird, sprout. Briar Prison, under the Crown. ...You didn't hear it from me.\""),
                };

                case "planet_2F": return new[]
                {
                    Card2("ch2_crown", "ch_hollowcore", "CHAPTER 2 FINALE", "THE WITHERED CROWN", new Vector2(0f, 0.2f)),
                    Page2("ch2_crown", "ch_hollowcore", P2("ch2_grogg", "toadguard", "KING GROGG", "Changing Sides?", 0, true, Ember), null, null,
                        "Inside the world-tree, the air smells of dry leaves. Three root-beds, wrapped in thorny vines. Corvus is nowhere. Just one dark feather.",
                        "And by the ship, hat in his hands, waits King Grogg. \"Don't look at me like that. I came to HELP. ...Probably.\""),
                    Page2("ch2_crown", "ch_barracks", P2("ch2_wiltking", "warden", "THE WILT KING", "Waiting in the Crown", 0, false, Leaf), "BEWARE!", "THE WILT KING",
                        "Plant all three seeds, and the heartwood door will open.",
                        "Behind it, the WILT KING tends the last of the Evergreen Heart's light, and he won't share it."),
                };
            }
            return null;
        }
    }
}
