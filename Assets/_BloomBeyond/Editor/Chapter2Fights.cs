using UnityEngine;
using BloomBeyond.Core;
using static BloomBeyond.EditorTools.GauntletBuilder;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Chapter 2's 2D STORY FIGHTS (Gauntlet scenes), built by GauntletBuilder.Build like every other one.
    /// Each one is behind a fight door on its planet; winning opens the cage around one of that world's objectives.
    /// They use chapter 2's tougher foes too (Bomber, Mender, Burster, Knight, Lancer: GauntletBuilder.Verdant.cs).
    ///
    ///   Coralume       The Collector's Toll (Snagtooth, King Grogg's gang is back)  -> pearl 2 (coral grove)
    ///                  The Bilge Grotto     (First Mate Barnacle)                    -> pearl 3 (wreck rocks)
    ///   Frostveil      [duel] The Royal Collector (King Grogg himself: Chapter2Duels) -> prison 1 (west floe)
    ///                  The Black Ice Mine   (Overseer Glaze)                          -> prison 2 (ice pillars)
    ///                  The Howling Den      (the Frost-Fang Alpha)                    -> prison 3 (den rocks)
    ///   Clockwood      The Cuckoo Barracks  (Drill-Sergeant Cuckoo)                   -> bell 2 (gear staircase)
    ///                  The Hour of Thorns   (Siege-Master Burr)                       -> bell 1 (west plateau)
    ///                  The Gearworks        (Foreman Sprocket)                        -> bell 3 (clock square)
    ///   Withered Crown The Thorn Guard      (Root-Warden Gnarl)                       -> root-bed 1
    ///                  The Briar Prison     (Lady Nightshade: free Corvus!)           -> root-bed 2   (after the Thorn Guard)
    ///                  The Heartwood Gate   (Sir Bramblethorn, with Corvus AND Grogg) -> root-bed 3   (after the Briar Prison)
    /// Side quests (replayable, the first win grants an upgrade): the Tide, Aurora and Mainspring Trials.
    /// </summary>
    internal static class Chapter2Fights
    {
        private static Foe F(Kind k, float dx, int hp, string name = null, float size = 1f) => new Foe { Kind = k, Dx = dx, Hp = hp, Name = name, Size = size };

        // =====================================================================
        // Themes
        // =====================================================================

        private static readonly Theme Reef = new Theme
        {
            Prefix = "GReef", Sky = new Color(0.03f, 0.08f, 0.14f), Floor = new Color(0.14f, 0.2f, 0.26f), Top = new Color(0.85f, 0.55f, 0.55f),
            Wall = new Color(0.16f, 0.24f, 0.32f), Glow = new Color(0.7f, 1.9f, 2.8f), Light = new Color(0.55f, 0.85f, 1f),
            People = Folk.Raider, Skin = new Color(0.9f, 0.4f, 0.32f), Cloth = new Color(0.18f, 0.22f, 0.35f),
        };
        private static readonly Theme TollReef = new Theme
        {
            Prefix = "GToll", Sky = new Color(0.05f, 0.1f, 0.16f), Floor = new Color(0.2f, 0.22f, 0.2f), Top = new Color(0.75f, 0.6f, 0.5f),
            Wall = new Color(0.22f, 0.26f, 0.24f), Glow = new Color(1.4f, 2.4f, 1.6f), Light = new Color(0.6f, 0.95f, 0.85f),
            People = Folk.Toad, Skin = new Color(0.45f, 0.55f, 0.28f), Cloth = new Color(0.45f, 0.3f, 0.2f), Indoor = false,
        };
        private static readonly Theme Frost = new Theme
        {
            Prefix = "GFrost", Sky = new Color(0.12f, 0.15f, 0.25f), Floor = new Color(0.55f, 0.65f, 0.75f), Top = new Color(0.9f, 0.94f, 1f),
            Wall = new Color(0.38f, 0.45f, 0.58f), Glow = new Color(1.2f, 2f, 3.2f), Light = new Color(0.8f, 0.9f, 1f),
            People = Folk.Echo, Skin = new Color(0.7f, 0.82f, 0.95f), Cloth = new Color(0.3f, 0.38f, 0.55f), Indoor = false,
        };
        private static readonly Theme Mine = new Theme
        {
            Prefix = "GMine", Sky = new Color(0.03f, 0.04f, 0.08f), Floor = new Color(0.12f, 0.14f, 0.2f), Top = new Color(0.3f, 0.36f, 0.48f),
            Wall = new Color(0.1f, 0.12f, 0.18f), Glow = new Color(0.9f, 1.4f, 3.2f), Light = new Color(0.6f, 0.75f, 1f),
            People = Folk.Echo, Skin = new Color(0.5f, 0.6f, 0.8f), Cloth = new Color(0.12f, 0.14f, 0.22f),
        };
        private static readonly Theme Gears = new Theme
        {
            Prefix = "GGears", Sky = new Color(0.12f, 0.08f, 0.05f), Floor = new Color(0.3f, 0.2f, 0.12f), Top = new Color(0.72f, 0.55f, 0.3f),
            Wall = new Color(0.35f, 0.24f, 0.15f), Glow = new Color(3f, 2.1f, 0.6f), Light = new Color(1f, 0.8f, 0.5f),
            People = Folk.Knight, Skin = new Color(0.8f, 0.6f, 0.28f), Cloth = new Color(0.35f, 0.18f, 0.12f),
        };
        private static readonly Theme SiegeTheme = new Theme
        {
            Prefix = "GSiege", Sky = new Color(0.5f, 0.36f, 0.26f), Floor = new Color(0.32f, 0.24f, 0.16f), Top = new Color(0.5f, 0.55f, 0.3f),
            Wall = new Color(0.3f, 0.22f, 0.16f), Glow = new Color(1.6f, 2.6f, 0.6f), Light = new Color(1f, 0.85f, 0.6f),
            People = Folk.Crow, Skin = new Color(0.18f, 0.16f, 0.14f), Cloth = new Color(0.35f, 0.22f, 0.35f), Indoor = false,
        };
        private static readonly Theme Thorns = new Theme
        {
            Prefix = "GThorn", Sky = new Color(0.05f, 0.07f, 0.03f), Floor = new Color(0.22f, 0.16f, 0.12f), Top = new Color(0.42f, 0.34f, 0.22f),
            Wall = new Color(0.26f, 0.2f, 0.15f), Glow = new Color(1.3f, 2.6f, 0.7f), Light = new Color(0.75f, 1f, 0.55f),
            People = Folk.Crow, Skin = new Color(0.18f, 0.16f, 0.14f), Cloth = new Color(0.35f, 0.22f, 0.35f),
        };
        private static readonly Theme BriarTheme = new Theme
        {
            Prefix = "GBriar", Sky = new Color(0.04f, 0.02f, 0.05f), Floor = new Color(0.16f, 0.1f, 0.14f), Top = new Color(0.36f, 0.22f, 0.3f),
            Wall = new Color(0.2f, 0.12f, 0.18f), Glow = new Color(2.4f, 0.8f, 2.2f), Light = new Color(0.9f, 0.6f, 1f),
            People = Folk.Crow, Skin = new Color(0.14f, 0.1f, 0.16f), Cloth = new Color(0.4f, 0.15f, 0.35f),
        };

        // =====================================================================
        // Flags
        // =====================================================================

        public const string GrottoFlag = "2-1:grotto", TollFlag = "2-1:toll";
        public const string DenFlag = "2-2:den", MineFlag = "2-2:mine", CollectorFlag = "2-2:collector";
        public const string GearworksFlag = "2-3:gearworks", BarracksFlag = "2-3:barracks", SiegeFlag = "2-3:siege";
        public const string ThornGuardFlag = "2F:thornguard", BriarFlag = "2F:briar", HeartwoodFlag = "2F:heartwood";
        public const string TideTrialFlag = "sq:tide-trial", AuroraTrialFlag = "sq:aurora-trial", MainspringTrialFlag = "sq:mainspring-trial";

        // =====================================================================
        // 2-1  CORALUME
        // =====================================================================

        public static readonly Spec Toll = new Spec
        {
            Scene = "Fight_2-1_CollectorsToll", LevelId = "2-1", DoneFlag = TollFlag, ReturnSpawn = "after_toll", Theme = TollReef,
            Title = "THE COLLECTOR'S TOLL", Subtitle = "Coralume  ·  a toll gate across the coral grove", Objective = "Get the second Moon Pearl back →",
            Intro = new[]
            {
                "PIP|A toll gate... on a coral reef? Those are toad bandits. Wait. I KNOW those red bandanas.",
                "Grogg|(somewhere up ahead) Ha-HA! Welcome to the Reach, sprout! The toll is one Moon Pearl.",
                "Grogg|Oh, wait. I already took it! BWAHAHA! Boys! Collect from the sprout too!",
                "PIP|King Grogg?! The Marsh-Toad Bandit? He's supposed to be giving the lanterns BACK!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Toll Booth", Objective = "Beat the toll collectors",
                    Lines = new[] { "Toad Collector|Pay up, weed! Coins, pearls, shiny pebbles!", "PIP|That one's throwing bombs! You CAN'T punch those back. Dodge!" },
                    PipClear = "Toll booth's closed! Permanently.",
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Toad Collector"), F(Kind.Fighter, 3f, 6, "Toad Collector"), F(Kind.Bomber, 6.5f, 5, "Toad Bomber") },
                },
                new Wave
                {
                    Name = "Mudjaw's Second Revenge", Objective = "Beat Mudjaw (AGAIN) and his medic",
                    Lines = new[]
                    {
                        "Mudjaw|YOU! The weed! I followed the boss through a WARP GATE for this!",
                        "Mudjaw|It made me sick. TWICE. And now I'm gonna flatten you. Medic! Keep me standing!",
                        "PIP|A healer! It'll patch Mudjaw up. Hit it while its staff glows to stop the spell!",
                    },
                    PipClear = "Mudjaw's down! Third time's the charm. For US.",
                    Foes = new[] { F(Kind.Brute, 4f, 14, "Mudjaw", 1.25f), F(Kind.Mender, 7f, 6, "Toad Medic") },
                },
                new Wave
                {
                    Name = "The Collection Crew", Objective = "Beat the collection crew",
                    Lines = new[] { "Toad Harpooner|Long spears, short sprout! Hyuk!", "PIP|They reach far. Bait the lunge, then punish it. And pop those spore bombs from range!" },
                    Foes = new[] { F(Kind.Lancer, -3f, 7, "Toad Harpooner"), F(Kind.Lancer, 3f, 7, "Toad Harpooner"), F(Kind.Burster, 6.5f, 3, "Spore Puffer") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 30, Name = "Snagtooth", Size = 1.3f, Combo = 3, Dodger = true },
            ChampionName = "SNAGTOOTH", ChampionTitle = "The Royal Collector's right hand", ChampionObjective = "Beat Snagtooth",
            ChampionLines = new[]
            {
                "Snagtooth|Long time, sprout. The boss got a promotion. ROYAL Collector. Fancy, huh?",
                "Snagtooth|The Wilt King says every light in the Reach is his. We just... collect it. For a cut.",
                "PIP|Three swings now. He's been training. So have we!",
            },
            VictoryTitle = "THE TOLL GATE FALLS!", VictorySubtitle = "The pearl cage on the coral swings open",
            Victory = new[]
            {
                "Snagtooth|Ugh. Not AGAIN. Fine. The pearl cage is open.",
                "Snagtooth|Listen. The boss went on to Frostveil. Set up a toll booth on the ice.",
                "Snagtooth|He's not sleeping, sprout. That King's got him scared. I've never seen the boss scared.",
                "PIP|Grogg... scared? Let's get that pearl. And then let's find out what's going on.",
            },
            ExitLabel = "Back to the coral grove →", ExitObjective = "Head back to the coral grove →",
        };

        public static readonly Spec Grotto = new Spec
        {
            Scene = "Fight_2-1_BilgeGrotto", LevelId = "2-1", DoneFlag = GrottoFlag, ReturnSpawn = "after_grotto", Theme = Reef,
            Title = "THE BILGE GROTTO", Subtitle = "Coralume  ·  the pirates' sea-cave", Objective = "Win back the third Moon Pearl →",
            Intro = new[]
            {
                "PIP|A sea-cave under the reef. The Tidebreaker pirates stash their loot down here.",
                "Corvus|(radio) Clawdette's crew. Loud, salty, and not very bright. Mind the ones with shields.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Smugglers' Dock", Objective = "Beat the dock pirates",
                    Lines = new[] { "Tidebreaker|Arr! A land-lubber in OUR grotto?", "Tidebreaker|Feed 'em to the eels, lads!" },
                    PipClear = "Dock's clear! The cave goes deeper...",
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Tidebreaker"), F(Kind.Fighter, 4f, 6, "Tidebreaker"), F(Kind.Burster, 6.5f, 3, "Puffer Mine") },
                },
                new Wave
                {
                    Name = "The Cannon Deck", Objective = "Beat the cannon crew",
                    Lines = new[] { "PIP|Pearl-cannons AND bombs! Knock the pearls back with J... and dodge the black bombs!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 8, Name = "Shell Shield" }, F(Kind.Slinger, 6f, 5, "Pearl Gunner"), F(Kind.Bomber, -4f, 5, "Powder Monkey") },
                },
                new Wave
                {
                    Name = "The Brig", Objective = "Beat the brig guards",
                    Lines = new[] { "Tidebreaker|Nobody gets past the brig! Except prisoners! Going IN!" },
                    Foes = new[] { F(Kind.Brute, 4f, 12, "Big Kelp", 1.25f), new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 7, Name = "Cutlass Duelist", Dodger = true }, F(Kind.Mender, 7f, 6, "Ship's Surgeon") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 28, Name = "First Mate Barnacle", Size = 1.25f, Combo = 3, Dodger = true },
            ChampionName = "FIRST MATE BARNACLE", ChampionTitle = "Clawdette's right claw", ChampionObjective = "Beat First Mate Barnacle",
            ChampionLines = new[]
            {
                "Barnacle|The Cap'n said nobody touches the pearls. NOBODY.",
                "Barnacle|Some king in a crown of sticks paid us good gold for 'em. His tax-toad brought the gold. Said he'd drain the whole reef dry after.",
                "PIP|The Wilt King hired them... through GROGG. Three swings, then an opening. You know the drill!",
            },
            VictoryTitle = "THE GROTTO IS CLEAR!", VictorySubtitle = "The pirates' cage swings open",
            Victory = new[]
            {
                "Barnacle|Blast it... take yer pearl. Cage is open.",
                "Barnacle|Between you and me, the Cap'n never liked that king. Too much frowning. And that toad of his counts EVERYTHING.",
                "PIP|Back up to the reef! The third pearl is free.",
            },
            ExitLabel = "Back to the reef →", ExitObjective = "Head back up to the reef →",
        };

        // =====================================================================
        // 2-2  FROSTVEIL
        // =====================================================================

        public static readonly Spec IceMine = new Spec
        {
            Scene = "Fight_2-2_BlackIceMine", LevelId = "2-2", DoneFlag = MineFlag, ReturnSpawn = "after_mine", Theme = Mine,
            Title = "THE BLACK ICE MINE", Subtitle = "Frostveil  ·  where the black ice is dug", Objective = "Shut down the mine's frost cage →",
            Intro = new[]
            {
                "PIP|So THIS is where the black ice comes from. They're digging it out of the planet. Block by block.",
                "Glimmer|(radio) The cage on the ice pillars is fed from down there! My auntie's in that prison!",
                "PIP|Careful. It's dark, it's cold, and something down here is hitting harder than anything on the reef.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Shaft", Objective = "Beat the miners",
                    Lines = new[] { "Frostbound Miner|Dig... dig... the King wants... MORE...", "PIP|Ice lances! Long reach. Stay just out of range, then strike when they lunge!" },
                    PipClear = "The shaft's clear. Deeper we go...",
                    Foes = new[] { F(Kind.Lancer, -3f, 7, "Ice Lancer"), F(Kind.Lancer, 3f, 7, "Ice Lancer"), F(Kind.Burster, 6.5f, 3, "Frost Puffer") },
                },
                new Wave
                {
                    Name = "The Ice Kilns", Objective = "Beat the kiln guards",
                    Lines = new[]
                    {
                        "PIP|A knight in full black-ice plate! J and K will just CLANK. Break the armor with L first!",
                        "PIP|And bombers behind him. Busy room!",
                    },
                    Foes = new[] { F(Kind.Knight, 2f, 10, "Black Ice Knight"), F(Kind.Bomber, -4f, 5, "Ice Bomber"), F(Kind.Bomber, 6.5f, 5, "Ice Bomber") },
                },
                new Wave
                {
                    Name = "The Deep Vein", Objective = "Beat the deep crew",
                    Lines = new[] { "Mine Boss|Every block we dig is one more light gone out. The King pays by the BLOCK.", "PIP|A healer again! Take it out first!" },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 11, Name = "Mine Boss", Combo = 3 }, F(Kind.Brute, 4f, 13, "Ice Hauler", 1.3f), F(Kind.Mender, 7f, 6, "Frost Mender") },
                },
            },
            Champion = new Foe { Kind = Kind.Knight, Dx = 6f, Hp = 34, Name = "Overseer Glaze", Size = 1.45f, Combo = 3 },
            ChampionName = "OVERSEER GLAZE", ChampionTitle = "Master of the Black Ice Mine", ChampionObjective = "Crack Glaze's armor with L, then beat him",
            ChampionLines = new[]
            {
                "Glaze|A little green thing. Down in MY mine. Do you know what black ice is, sprout?",
                "Glaze|It's light, frozen so deep it forgets it ever shone. The King keeps it. The Collector counts it. I dig it.",
                "PIP|Full plate, three swings. L to break the armor, then everything you've got!",
            },
            VictoryTitle = "THE MINE GOES DARK!", VictorySubtitle = "The frost cage on the ice pillars melts",
            Victory = new[]
            {
                "Glaze|...My armor. It's melting. It's... warm. Was it always this warm inside?",
                "Glimmer|(radio) The cage is melting! Auntie's prison is open! Go smash it!",
                "PIP|Every block of black ice was a light. We'll get them all back. Up we go.",
            },
            ExitLabel = "Back to the pine grove →", ExitObjective = "Head back up to the pine grove →",
        };

        public static readonly Spec Den = new Spec
        {
            Scene = "Fight_2-2_HowlingDen", LevelId = "2-2", DoneFlag = DenFlag, ReturnSpawn = "after_den", Theme = Frost,
            Title = "THE HOWLING DEN", Subtitle = "Frostveil  ·  Rimefang's pack", Objective = "Break the frost cage's power →",
            Intro = new[]
            {
                "PIP|The wind's carrying howls from this cave. Rimefang's pack keeps the last ice prison frozen.",
                "Lumen|(radio) My little brother is in that last block of ice. Please, Botanist.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Snowdrift", Objective = "Beat the frost-bound",
                    Lines = new[] { "Frostbound|Cold... so cold... stay... and be cold with us...", "PIP|They're frozen echoes! Warm them up with a punch or two!" },
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Frostbound"), F(Kind.Fighter, 3f, 6, "Frostbound"), F(Kind.Burster, 6f, 3, "Snow Puffer") },
                },
                new Wave
                {
                    Name = "The Icicle Hall", Objective = "Beat the ice throwers",
                    Lines = new[] { "PIP|Ice throwers! Bat the icicles back with J! The big black ones, though... dodge those!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 5, "Icicle Thrower"), F(Kind.Bomber, 5f, 5, "Black-Ice Thrower"), new Foe { Kind = Kind.Guard, Dx = 1.5f, Hp = 8, Name = "Glacier Shield" } },
                },
                new Wave
                {
                    Name = "The Pack", Objective = "Beat the pack hunters",
                    Lines = new[] { "Frost Hunter|The pack hunts together. The pack never stops." },
                    Foes = new[] { new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 7, Name = "Frost Hunter", Dodger = true }, F(Kind.Lancer, 3f, 7, "Fang Lancer"), F(Kind.Brute, 5.5f, 12, "Snowback", 1.25f) },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 32, Name = "Frost-Fang Alpha", Size = 1.55f, Shell = true },
            ChampionName = "FROST-FANG ALPHA", ChampionTitle = "Rimefang's packleader", ChampionObjective = "Crack its ice armor with L, then beat it",
            ChampionLines = new[]
            {
                "Frost-Fang Alpha|GRRRRR. The master says: no light. No song. No moths.",
                "PIP|It's covered in ice armor. Smash it with a heavy hit (L) first!",
            },
            VictoryTitle = "THE DEN FALLS QUIET", VictorySubtitle = "The frost cage melts away",
            Victory = new[]
            {
                "Frost-Fang Alpha|...Warm. It's... warm. I forgot.",
                "Lumen|(radio) The cage is gone! Go break that last block of ice, Botanist!",
                "PIP|Back to the forest!",
            },
            ExitLabel = "Back to the forest →", ExitObjective = "Head back to the forest →",
        };

        // =====================================================================
        // 2-3  CLOCKWOOD
        // =====================================================================

        public static readonly Spec Barracks = new Spec
        {
            Scene = "Fight_2-3_CuckooBarracks", LevelId = "2-3", DoneFlag = BarracksFlag, ReturnSpawn = "after_barracks", Theme = Gears,
            Title = "THE CUCKOO BARRACKS", Subtitle = "Clockwood  ·  where the clock-soldiers wind up", Objective = "Unjam the gear-staircase bell →",
            Intro = new[]
            {
                "PIP|Cogsworth's clockwork guards sleep in here between shifts. The Wilt King rewound ALL of them.",
                "Cogsworth|(radio) They jammed the bell on the gear staircase! The key-gear is in their barracks. Gently, please! I made them!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Reveille", Objective = "Beat the cuckoo cadets",
                    Lines = new[] { "Cuckoo Cadet|CUCKOO! CUCKOO! INTRUDER O'CLOCK!", "PIP|And a lancer in the back. Watch that reach!" },
                    PipClear = "Cadets down! Their springs need a rest.",
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Cuckoo Cadet"), F(Kind.Fighter, 3f, 6, "Cuckoo Cadet"), F(Kind.Lancer, 6.5f, 7, "Pike Cuckoo") },
                },
                new Wave
                {
                    Name = "The Armory", Objective = "Beat the armory",
                    Lines = new[] { "PIP|A clockwork KNIGHT. Full plate. L breaks it! And there are bolt-bombers on the racks!" },
                    Foes = new[] { F(Kind.Knight, 2f, 11, "Clockwork Knight"), F(Kind.Bomber, -4f, 5, "Bolt Bomber"), F(Kind.Bomber, 6.5f, 5, "Bolt Bomber") },
                },
                new Wave
                {
                    Name = "The Drill Hall", Objective = "Beat the drill squad",
                    Lines = new[] { "Clock Corporal|Left, right, TICK, TOCK! Oil-medic, keep us wound!" },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 11, Name = "Clock Corporal", Combo = 3 }, new Foe { Kind = Kind.Captain, Dx = 3f, Hp = 11, Name = "Clock Corporal", Combo = 3, Dodger = true }, F(Kind.Mender, 7f, 6, "Oil Medic") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 34, Name = "Drill-Sergeant Cuckoo", Size = 1.35f, Combo = 3, Dodger = true },
            ChampionName = "DRILL-SERGEANT CUCKOO", ChampionTitle = "Keeper of the clockwork barracks", ChampionObjective = "Beat Drill-Sergeant Cuckoo",
            ChampionLines = new[]
            {
                "Cuckoo|ATTEN-TION! A SPROUT in my barracks! Drop and give me twenty TICKS!",
                "Cuckoo|The new king says spring is CANCELLED. And orders are orders. CUCKOO!",
                "PIP|Three swings and a hop back. Stay patient!",
            },
            VictoryTitle = "THE BARRACKS STAND DOWN!", VictorySubtitle = "The gear-staircase bell is free",
            Victory = new[]
            {
                "Cuckoo|...cuckoo. (A very small cuckoo.) At ease. The bell is free.",
                "Cuckoo|Sprout. When the King marched in, he was wearing Master Cogsworth's crown. The clockwork one. Ask the old man about it.",
                "PIP|Cogsworth's crown? On the Wilt King? Okay. We are DEFINITELY asking about that.",
            },
            ExitLabel = "Back to the forest →", ExitObjective = "Head back to the forest →",
        };

        public static readonly Spec Siege = new Spec
        {
            Scene = "Fight_2-3_HourOfThorns", LevelId = "2-3", DoneFlag = SiegeFlag, ReturnSpawn = "after_siege", Theme = SiegeTheme,
            Title = "THE HOUR OF THORNS", Subtitle = "Clockwood  ·  the Wilt King's army at the edge of the wood", Objective = "Break the siege around the west bell →",
            Intro = new[]
            {
                "PIP|Thorns! A whole ARMY of them, marching on the west plateau. They've wrapped the bell in brambles!",
                "Tock|(radio) Tweet-tick! They came out of the dead trees at midnight! The King sent them to make sure the clocks NEVER start!",
                "PIP|Four waves of them. Charge up some Bloom Energy. You'll need every bit.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Outskirts", Objective = "Beat the thorn scouts",
                    Lines = new[] { "Thorn Raven|The little gardener! Pop it like a seed pod!" },
                    PipClear = "Scouts gone. Here comes the real army...",
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Thorn Raven"), F(Kind.Burster, 3f, 3, "Spore Bomb"), F(Kind.Burster, 6.5f, 3, "Spore Bomb") },
                },
                new Wave
                {
                    Name = "The Siege Line", Objective = "Break the siege line",
                    Lines = new[] { "PIP|Plate armor in front, bombs behind. L the knight, dodge the bombs!" },
                    Foes = new[] { F(Kind.Knight, 1.5f, 11, "Thorn Knight"), F(Kind.Bomber, -4f, 5, "Thorn Bomber"), F(Kind.Bomber, 6.5f, 5, "Thorn Bomber") },
                },
                new Wave
                {
                    Name = "Grogg's Mercenaries", Objective = "Beat the toad mercenaries",
                    Lines = new[]
                    {
                        "Toad Merc|Oi! Collector's orders! ...Well. OLD orders.",
                        "Toad Merc|The boss went real quiet after Frostveil. Says he's 'thinking'. He never thinks! It's weird!",
                        "PIP|Grogg's having second thoughts? Interesting...",
                    },
                    Foes = new[] { F(Kind.Lancer, -3f, 7, "Toad Merc"), new Foe { Kind = Kind.Captain, Dx = 3f, Hp = 11, Name = "Merc Captain", Combo = 3, Dodger = true }, F(Kind.Mender, 7f, 6, "Toad Medic") },
                },
                new Wave
                {
                    Name = "The Thorn Vanguard", Objective = "Beat the vanguard",
                    Lines = new[] { "Thorn Captain|For the King! For the last light! For... wait, why are we doing this?", "Thorn Raven|FOR THE KING!" },
                    Foes = new[] { F(Kind.Lancer, -3f, 7, "Thorn Lancer"), F(Kind.Lancer, 3f, 7, "Thorn Lancer"), F(Kind.Mender, 7f, 6, "Thorn Druid") },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 36, Name = "Siege-Master Burr", Size = 1.65f, Shell = true },
            ChampionName = "SIEGE-MASTER BURR", ChampionTitle = "The Wilt King's battering ram", ChampionObjective = "Crack Burr's bark armor with L, then beat him",
            ChampionLines = new[]
            {
                "Burr|BURRRR. Clocks tick. Seasons change. Change means LOSS. The King stops ALL of it.",
                "PIP|Bark armor! L first, then jump the charge and pile on!",
            },
            VictoryTitle = "THE SIEGE IS BROKEN!", VictorySubtitle = "The brambles around the west bell wither",
            Victory = new[]
            {
                "Burr|...burr. The King said if nothing changes, nothing is lost. But nothing GROWS, either.",
                "Tock|(radio) The brambles are dying! The west bell is free! Tick-TWEET!",
                "PIP|Back to the plateau. Let's give this forest its time back.",
            },
            ExitLabel = "Back to the forest →", ExitObjective = "Head back to the west plateau →",
        };

        public static readonly Spec Gearworks = new Spec
        {
            Scene = "Fight_2-3_Gearworks", LevelId = "2-3", DoneFlag = GearworksFlag, ReturnSpawn = "after_gearworks", Theme = Gears,
            Title = "THE GEARWORKS", Subtitle = "Clockwood  ·  inside the great machine", Objective = "Unjam the third clock bell →",
            Intro = new[]
            {
                "PIP|The forest's clockwork heart. Someone jammed the gears and boxed in the third bell.",
                "Cogsworth|(radio) My Cog Knights! The Wilt King rewound them to obey HIM. Please, don't break them too badly.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Spring Room", Objective = "Beat the cog knights",
                    Lines = new[] { "Cog Knight|TICK. INTRUDER. TOCK. REMOVE." },
                    Foes = new[] { F(Kind.Fighter, -3f, 6, "Cog Knight"), F(Kind.Fighter, 4f, 6, "Cog Knight"), new Foe { Kind = Kind.Guard, Dx = 6f, Hp = 8, Name = "Gear Shield" } },
                },
                new Wave
                {
                    Name = "The Pendulum Hall", Objective = "Beat the bolt flingers",
                    Lines = new[] { "PIP|Bolt flingers! Swat the bolts right back at them!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 5, "Bolt Flinger"), F(Kind.Slinger, 1f, 5, "Bolt Flinger"), F(Kind.Bomber, 6.5f, 5, "Rivet Bomber"), F(Kind.Brute, 4f, 12, "Piston", 1.2f) },
                },
                new Wave
                {
                    Name = "The Escapement", Objective = "Beat the clock guard",
                    Lines = new[] { "Clock Captain|Every second you stay, a second you lose." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 11, Name = "Clock Captain", Combo = 3 }, F(Kind.Knight, 4f, 11, "Escapement Knight") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 34, Name = "Foreman Sprocket", Size = 1.4f, Combo = 3, Dodger = true },
            ChampionName = "FOREMAN SPROCKET", ChampionTitle = "Keeper of the Gearworks", ChampionObjective = "Beat Foreman Sprocket",
            ChampionLines = new[]
            {
                "Sprocket|Cogsworth built me to keep time. The Wilt King rebuilt me to STOP it.",
                "Sprocket|Spring never comes again. That is the new schedule.",
                "PIP|Three swings this time! Count them... then strike!",
            },
            VictoryTitle = "THE GEARS TURN AGAIN!", VictorySubtitle = "The third bell is free",
            Victory = new[]
            {
                "Sprocket|...Tick. Tock. Oh. I remember now. I liked spring.",
                "Cogsworth|(radio) The third bell is free! Ring them all and time will start again!",
                "PIP|Back up to the forest!",
            },
            ExitLabel = "Back to the forest →", ExitObjective = "Head back up to the forest →",
        };

        // =====================================================================
        // 2F  THE WITHERED CROWN (in story order: Thorn Guard -> Briar Prison -> Heartwood Gate)
        // =====================================================================

        public static readonly Spec ThornGuard = new Spec
        {
            Scene = "Fight_2F_ThornGuard", LevelId = "2F", DoneFlag = ThornGuardFlag, ReturnSpawn = "after_thornguard", Theme = Thorns,
            Title = "THE THORN GUARD", Subtitle = "The Withered Crown  ·  the roots of the world-tree", Objective = "Break the vines around the first root-bed →",
            Intro = new[]
            {
                "PIP|The roots of the world-tree. And the King's Thorn Guard, feeding the vines on the root-beds.",
                "Grogg|(radio, whispering) Psst. Sprout. Three vine-wraps, three guard posts. Beat this lot and the first bed opens.",
                "Grogg|Your bird's two floors down, in the Briar Prison. One thing at a time. ...And I'm only helping because the King owes me money.",
                "PIP|Sure, Grogg. Sure.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Root Gate", Objective = "Beat the thorn ravens",
                    Lines = new[] { "Thorn Raven|The sprout! The one the King fears! Get it!" },
                    Foes = new[] { F(Kind.Fighter, -4f, 7, "Thorn Raven"), F(Kind.Lancer, -1f, 7, "Thorn Lancer"), new Foe { Kind = Kind.Guard, Dx = 3f, Hp = 9, Name = "Bramble Shield" }, F(Kind.Slinger, 6.5f, 5, "Spore Slinger") },
                },
                new Wave
                {
                    Name = "The Bramble Maze", Objective = "Beat the bramble wall",
                    Lines = new[] { "PIP|Two shields and a plate knight! Make them swing, or smash through with L!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 9, Name = "Bramble Shield" }, F(Kind.Knight, 2f, 12, "Bramble Knight"), F(Kind.Burster, 6f, 3, "Spore Bomb") },
                },
                new Wave
                {
                    Name = "The Sap Wells", Objective = "Beat the sap guard",
                    Lines = new[] { "Thorn Captain|The King drinks first. The King drinks LAST. The King drinks ALL." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 12, Name = "Thorn Captain", Combo = 3, Dodger = true }, F(Kind.Bomber, 2f, 5, "Thorn Bomber"), F(Kind.Mender, 6.5f, 7, "Sap Druid") },
                },
            },
            Champion = new Foe { Kind = Kind.Knight, Dx = 6f, Hp = 40, Name = "Root-Warden Gnarl", Size = 1.55f, Combo = 3 },
            ChampionName = "ROOT-WARDEN GNARL", ChampionTitle = "Keeper of the deep roots", ChampionObjective = "Crack Gnarl's bark plate with L, then beat him",
            ChampionLines = new[]
            {
                "Gnarl|Hrrrm. A seed-carrier. The King said you would come. He said you would take the LAST of the light.",
                "PIP|We're here to GIVE light back! ...Okay, he's not listening. Bark plate: L first!",
            },
            VictoryTitle = "THE FIRST VINES WITHER", VictorySubtitle = "Root-bed 1 is open",
            Victory = new[]
            {
                "Gnarl|Hrrrm... the vines are letting go. They never wanted to strangle. They wanted to CLIMB.",
                "Grogg|(radio) Nice. Okay. The Briar Prison's open now. Your bird's down there. ...Hurry. They're not gentle with prisoners.",
                "PIP|Hold on, Corvus. We're coming.",
            },
            ExitLabel = "Back to the Crown →", ExitObjective = "Head back up into the Crown →",
        };

        public static readonly Spec Briar = new Spec
        {
            Scene = "Fight_2F_BriarPrison", LevelId = "2F", DoneFlag = BriarFlag, ReturnSpawn = "after_briar", Theme = BriarTheme,
            Title = "THE BRIAR PRISON", Subtitle = "The Withered Crown  ·  the King's dungeon of thorns", Objective = "Free Corvus! →",
            Intro = new[]
            {
                "PIP|The Briar Prison. Cells made of living thorns. And at the end of the hall... is that...",
                "Corvus|(faintly, from far away) ...Sprout? Don't. It's a trap. It's ALWAYS a trap. ...Please come anyway.",
                "PIP|We're coming, Corvus! Hang on!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Gatehouse", Objective = "Beat the jailers",
                    Lines = new[] { "Thorn Jailer|Visiting hours are OVER. Forever!" },
                    PipClear = "Gatehouse clear. The cells are further in.",
                    Foes = new[] { F(Kind.Fighter, -3f, 7, "Thorn Jailer"), F(Kind.Lancer, 3f, 8, "Briar Pike"), F(Kind.Bomber, 6.5f, 5, "Thorn Bomber") },
                },
                new Wave
                {
                    Name = "The Cell Block", Objective = "Beat the cell guards",
                    Lines = new[] { "Corvus|(closer now) Watch the plated one! Don't waste punches on it! L!" },
                    Foes = new[] { F(Kind.Knight, -2f, 12, "Briar Knight"), F(Kind.Knight, 3f, 12, "Briar Knight"), F(Kind.Mender, 7f, 7, "Briar Druid") },
                },
                new Wave
                {
                    Name = "The Torture Garden", Objective = "Beat the garden",
                    Lines = new[] { "PIP|It's full of spore bombs! Pop them from range with K!", "Corvus|...They made me watch them grow these. For days." },
                    Foes = new[] { F(Kind.Burster, -3f, 3, "Spore Bomb"), F(Kind.Burster, 1f, 3, "Spore Bomb"), F(Kind.Burster, 4f, 3, "Spore Bomb"), F(Kind.Bomber, 7f, 6, "Spore Lobber") },
                },
                new Wave
                {
                    Name = "The Warden's Hall", Objective = "Beat the hall guard",
                    Lines = new[] { "Thorn Captain|The bird stays caged. Lady Nightshade's orders." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 13, Name = "Thorn Captain", Combo = 3, Dodger = true }, F(Kind.Lancer, 2f, 8, "Briar Pike"), F(Kind.Mender, 7f, 7, "Briar Druid") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 42, Name = "Lady Nightshade", Size = 1.4f, Combo = 3, Dodger = true },
            ChampionName = "LADY NIGHTSHADE", ChampionTitle = "The Wilt King's jailer", ChampionObjective = "Beat Lady Nightshade",
            ChampionLines = new[]
            {
                "Nightshade|Ahh. The sprout who broke the Hollow Warden. And now you come for your little crow.",
                "Nightshade|He sang so sweetly in his cage. About YOU. How proud he is. How sorry he is. How brave you are.",
                "Nightshade|Let's see how brave you are with THORNS in you.",
                "Corvus|Sprout! Three cuts and a step back. Every time. Wait for the step!",
            },
            VictoryTitle = "CORVUS IS FREE!", VictorySubtitle = "Root-bed 2 is open",
            Victory = new[]
            {
                "Nightshade|...Impossible. The King promised nothing could ever grow past my thorns.",
                "Corvus|Things grow past thorns all the time. That's what thorns are FOR.",
                "Corvus|...Sprout. You came. You actually came. After everything I did to you on Whisper-Ring.",
                "Corvus|I'm all right. Bruised feathers. Let's finish this. Together.",
                "PIP|The second vine-wrap is gone! One more!",
            },
            ExitLabel = "Back to the Crown →", ExitObjective = "Head back up into the Crown →",
        };

        public static readonly Spec Heartwood = new Spec
        {
            Scene = "Fight_2F_HeartwoodGate", LevelId = "2F", DoneFlag = HeartwoodFlag, ReturnSpawn = "after_heartwood", Theme = Thorns,
            Title = "THE HEARTWOOD GATE", Subtitle = "The Withered Crown  ·  the last guard before the King", Objective = "Break the last vine-wrap →",
            Intro = new[]
            {
                "Corvus|So. Here we are again, sprout. You, me, and an army between us and a door.",
                "Grogg|You, me, the bird and an army. Don't leave me out. I came all this way.",
                "Corvus|...Grogg. You stole the Bloom Sector's lanterns. You worked for the King. You put me in a CAGE.",
                "Grogg|I SOLD you to the King. Different thing. And I'm un-selling you now. Look, are we fighting or not?",
                "PIP|We're fighting. ALL of us. Let's go!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Outer Roots", Objective = "Beat the outer guard",
                    Lines = new[] { "Thorn Raven|The traitor crow AND the traitor toad?!", "Grogg|Traitor's a strong word. I prefer 'recently reformed'." },
                    Foes = new[] { F(Kind.Fighter, -4f, 7, "Thorn Raven"), F(Kind.Lancer, -1f, 8, "Thorn Lancer"), F(Kind.Knight, 3f, 12, "Thorn Knight"), F(Kind.Bomber, 6.5f, 5, "Thorn Bomber") },
                },
                new Wave
                {
                    Name = "The Bramble Wall", Objective = "Beat the bramble wall",
                    Lines = new[] { "Corvus|A shield wall. Make them swing, or smash through with L. You know this!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 9, Name = "Bramble Shield" }, F(Kind.Knight, 1.5f, 12, "Bramble Knight"), new Foe { Kind = Kind.Guard, Dx = 5f, Hp = 9, Name = "Bramble Shield" } },
                },
                new Wave
                {
                    Name = "The Spore Storm", Objective = "Survive the spore storm",
                    Lines = new[] { "Grogg|Spore bombs! Oh, I HATE those. I mean. I sold them those. Sorry." },
                    Foes = new[] { F(Kind.Burster, -3f, 3, "Spore Bomb"), F(Kind.Burster, 2f, 3, "Spore Bomb"), F(Kind.Bomber, 5f, 6, "Spore Lobber"), F(Kind.Mender, 7.5f, 7, "Thorn Druid") },
                },
                new Wave
                {
                    Name = "The King's Own", Objective = "Beat the King's Own",
                    Lines = new[] { "Thorn Captain|The King's Own has never fallen.", "Corvus|There's a first time for everything." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 13, Name = "King's Own", Combo = 3 }, new Foe { Kind = Kind.Captain, Dx = 3f, Hp = 13, Name = "King's Own", Combo = 3, Dodger = true }, F(Kind.Mender, 7.5f, 7, "Sap Druid") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 46, Name = "Sir Bramblethorn", Size = 1.5f, Combo = 3, Dodger = true },
            ChampionName = "SIR BRAMBLETHORN", ChampionTitle = "The Wilt King's champion", ChampionObjective = "Beat Sir Bramblethorn",
            ChampionLines = new[]
            {
                "Bramblethorn|Corvus. Once you taught us the dark was safe. Now you bring a SEED to the King's door?",
                "Corvus|I was wrong. That's what changed. You can change too.",
                "Bramblethorn|And the TOAD? The King's own Collector, standing with you?",
                "Grogg|Turns out if you take ALL the light, there's nothing left to collect. I'm a bandit, not an idiot.",
                "Bramblethorn|Then let your sprout prove any of it.",
            },
            VictoryTitle = "THE LAST VINES WITHER", VictorySubtitle = "All three root-beds are open",
            Victory = new[]
            {
                "Bramblethorn|...The vines are dying. Good. They always hurt.",
                "Corvus|The root-beds are open. Plant the seeds, sprout. Grogg and I will hold the stairs.",
                "Grogg|We will? ...Fine. We will.",
                "PIP|Let's wake up the Evergreen Heart.",
            },
            ExitLabel = "Back to the Crown →", ExitObjective = "Head back up into the Crown →",
        };

        public static readonly Spec[] All = { Toll, Grotto, IceMine, Den, Barracks, Siege, Gearworks, ThornGuard, Briar, Heartwood };

        // =====================================================================
        // Side quests (replayable; the first win grants the quest's upgrade)
        // =====================================================================

        public static readonly Spec TideTrial = new Spec
        {
            Scene = "SideQuest_TideTrial", Folder = "SideQuests", SideQuest = SideQuests.TideTrial,
            LevelId = "2-1", DoneFlag = TideTrialFlag, ReturnSpawn = "after_tidetrial", Theme = Reef,
            Title = "THE TIDE TRIAL", Subtitle = "Coralume  ·  the old reef-guard proving pool", Objective = "Win the Tide Trial →",
            Intro = new[]
            {
                "Old Shellback|(radio) Heh. Every reef-guard who ever wore the pearl had to survive this pool. Most didn't. Well. They got wet.",
                "Old Shellback|Win, and I'll give you my old Heartwood Bark. Tougher than any shell. An extra heart's worth of tough.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Low Tide", Objective = "Beat the low tide",
                    Lines = new[] { "Tide Cadet|First trial! Splash 'em!" },
                    Foes = new[] { F(Kind.Lancer, -3f, 8, "Tide Lancer"), F(Kind.Fighter, 3f, 7, "Tide Cadet"), F(Kind.Burster, 6.5f, 4, "Puffer Mine") },
                },
                new Wave
                {
                    Name = "Riptide", Objective = "Beat the riptide",
                    Lines = new[] { "PIP|Two knights AND a healer?! Take out the healer first!" },
                    Foes = new[] { F(Kind.Knight, -2f, 12, "Coral Knight"), F(Kind.Knight, 3f, 12, "Coral Knight"), F(Kind.Mender, 7f, 7, "Reef Mender") },
                },
                new Wave
                {
                    Name = "High Tide", Objective = "Beat the high tide",
                    Lines = new[] { "PIP|Bombs and cannons together. Swat the pearls, dodge the black ones!" },
                    Foes = new[] { F(Kind.Bomber, -4f, 6, "Powder Monkey"), F(Kind.Slinger, 6.5f, 6, "Pearl Gunner"), new Foe { Kind = Kind.Captain, Dx = 2f, Hp = 13, Name = "Tide Captain", Combo = 3, Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 40, Name = "The Tidemother", Size = 1.75f, Shell = true },
            ChampionName = "THE TIDEMOTHER", ChampionTitle = "Ancient guardian of the proving pool", ChampionObjective = "Crack the Tidemother's shell with L, then beat her",
            ChampionLines = new[]
            {
                "The Tidemother|Glub. GLUB. (She is the size of a house. She does not look friendly.)",
                "PIP|A shell like a castle wall! L to crack it, then jump the charge!",
            },
            VictoryTitle = "THE TIDE TRIAL IS WON!", VictorySubtitle = "Old Shellback is impressed",
            Victory = new[]
            {
                "Old Shellback|(radio) Well I'll be barnacled. Nobody's beaten the Tidemother since I was a hatchling.",
                "Old Shellback|The Heartwood Bark is yours. One more heart, sprout. You'll need it where you're going.",
            },
            ExitLabel = "Back to the atoll →", ExitObjective = "Head back to the landing atoll →",
        };

        public static readonly Spec AuroraTrial = new Spec
        {
            Scene = "SideQuest_AuroraTrial", Folder = "SideQuests", SideQuest = SideQuests.AuroraTrial,
            LevelId = "2-2", DoneFlag = AuroraTrialFlag, ReturnSpawn = "after_auroratrial", Theme = Frost,
            Title = "THE AURORA TRIAL", Subtitle = "Frostveil  ·  the frozen lake under the lights", Objective = "Win the Aurora Trial →",
            Intro = new[]
            {
                "Skater Sleet|(radio) Wheee! The Aurora Trial! The moth-guards skate it every winter. It's VERY hard. And VERY slippery.",
                "Skater Sleet|Beat it and I'll give you a pouch of Frostbite Seeds. Your shots will bite like midwinter!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "First Light", Objective = "Beat the first skaters",
                    Lines = new[] { "Frost Skater|Race you! Loser gets frostbite!" },
                    Foes = new[] { F(Kind.Lancer, -3f, 8, "Ice Lancer"), F(Kind.Lancer, 3f, 8, "Ice Lancer"), F(Kind.Bomber, 6.5f, 6, "Snow Bomber") },
                },
                new Wave
                {
                    Name = "The Green Veil", Objective = "Beat the veil guard",
                    Lines = new[] { "PIP|A knight with a healer behind him. Classic. Healer first!" },
                    Foes = new[] { F(Kind.Knight, 1.5f, 13, "Aurora Knight"), F(Kind.Mender, 7f, 7, "Frost Mender"), F(Kind.Burster, -3f, 4, "Snow Puffer") },
                },
                new Wave
                {
                    Name = "The Violet Veil", Objective = "Beat the violet veil",
                    Lines = new[] { "Frost Captain|The lights are watching. Don't embarrass yourself." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 13, Name = "Frost Captain", Combo = 3, Dodger = true }, F(Kind.Brute, 4f, 14, "Glacier Brute", 1.3f) },
                },
            },
            Champion = new Foe { Kind = Kind.Knight, Dx = 6f, Hp = 42, Name = "The Aurora Champion", Size = 1.5f, Combo = 3, Dodger = true },
            ChampionName = "THE AURORA CHAMPION", ChampionTitle = "Undefeated for a hundred winters", ChampionObjective = "Crack the Champion's armor with L, then beat it",
            ChampionLines = new[]
            {
                "Aurora Champion|...You skate badly. You fight well. Let us see which matters more.",
                "PIP|Plate armor AND it dodges. L when it's close, then everything!",
            },
            VictoryTitle = "THE AURORA TRIAL IS WON!", VictorySubtitle = "The lights dance for you",
            Victory = new[]
            {
                "Aurora Champion|...A new champion. The lights have chosen.",
                "Skater Sleet|(radio) WHEEE! You did it! The Frostbite Seeds are yours! Your K shots hit harder now. Go freeze something!",
            },
            ExitLabel = "Back to the snowfield →", ExitObjective = "Head back to the snowfield →",
        };

        public static readonly Spec MainspringTrial = new Spec
        {
            Scene = "SideQuest_MainspringTrial", Folder = "SideQuests", SideQuest = SideQuests.MainspringTrial,
            LevelId = "2-3", DoneFlag = MainspringTrialFlag, ReturnSpawn = "after_mainspringtrial", Theme = Gears,
            Title = "THE MAINSPRING TRIAL", Subtitle = "Clockwood  ·  Cogsworth's old testing workshop", Objective = "Win the Mainspring Trial →",
            Intro = new[]
            {
                "Tinker Ratchet|(radio) This is where the Master tests his toughest clockwork. Every machine in here is wound to the LIMIT.",
                "Tinker Ratchet|Survive, and the Mainspring Coil is yours. Your Bloom Energy will charge faster than a cuckoo on a deadline!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Test One: Speed", Objective = "Pass the speed test",
                    Lines = new[] { "Test Bot|TEST ONE. SPEED. BEGIN." },
                    Foes = new[] { new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 7, Name = "Sprint Bot", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 3f, Hp = 7, Name = "Sprint Bot", Dodger = true }, F(Kind.Lancer, 6.5f, 8, "Piston Lancer") },
                },
                new Wave
                {
                    Name = "Test Two: Armor", Objective = "Pass the armor test",
                    Lines = new[] { "Test Bot|TEST TWO. ARMOR. BEGIN.", "PIP|Three plate knights. L, L, L!" },
                    Foes = new[] { F(Kind.Knight, -3f, 12, "Test Knight"), F(Kind.Knight, 2f, 12, "Test Knight"), F(Kind.Knight, 6f, 12, "Test Knight") },
                },
                new Wave
                {
                    Name = "Test Three: Chaos", Objective = "Pass the chaos test",
                    Lines = new[] { "Test Bot|TEST THREE. CHAOS. BEGIN. GOOD LUCK. (THAT WAS NOT IN THE SCRIPT.)" },
                    Foes = new[] { F(Kind.Bomber, -4f, 6, "Rivet Bomber"), F(Kind.Burster, 1f, 4, "Spring Bomb"), F(Kind.Burster, 3f, 4, "Spring Bomb"), F(Kind.Mender, 7f, 7, "Oil Medic") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 44, Name = "Prototype Zero", Size = 1.55f, Combo = 3, Dodger = true },
            ChampionName = "PROTOTYPE ZERO", ChampionTitle = "Cogsworth's first (and angriest) machine", ChampionObjective = "Beat Prototype Zero",
            ChampionLines = new[]
            {
                "Prototype Zero|I WAS THE FIRST. I WAS NEVER FINISHED. I WILL FINISH YOU INSTEAD.",
                "PIP|Three swings and a hop. Its timing's a bit off... use that!",
            },
            VictoryTitle = "THE MAINSPRING TRIAL IS WON!", VictorySubtitle = "Prototype Zero winds down",
            Victory = new[]
            {
                "Prototype Zero|...finished. At last. Thank... you...",
                "Tinker Ratchet|(radio) You beat ZERO?! The Mainspring Coil is yours! Holding I charges even faster now!",
            },
            ExitLabel = "Back to the glade →", ExitObjective = "Head back to the landing glade →",
        };

        public static readonly Spec[] SideQuestsAll = { TideTrial, AuroraTrial, MainspringTrial };
    }
}
