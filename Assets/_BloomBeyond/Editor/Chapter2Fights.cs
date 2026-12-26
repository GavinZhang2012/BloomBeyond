using UnityEngine;
using static BloomBeyond.EditorTools.GauntletBuilder;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Chapter 2's 2D STORY FIGHTS (Gauntlet scenes), built by GauntletBuilder.Build like every other one.
    /// One per world, behind a fight door; winning opens the cage around that world's last objective:
    ///   Coralume       The Bilge Grotto   (First Mate Barnacle; the third Moon Pearl is in the pirates' cage)
    ///   Frostveil      The Howling Den    (the Frost-Fang Alpha; the last ice prison sits in a frost cage)
    ///   Clockwood      The Gearworks      (Foreman Sprocket; the third clock bell is boxed in)
    ///   Withered Crown The Thorn Guard    (Sir Bramblethorn; all three root-beds are wrapped in vines)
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
        private static readonly Theme Frost = new Theme
        {
            Prefix = "GFrost", Sky = new Color(0.12f, 0.15f, 0.25f), Floor = new Color(0.55f, 0.65f, 0.75f), Top = new Color(0.9f, 0.94f, 1f),
            Wall = new Color(0.38f, 0.45f, 0.58f), Glow = new Color(1.2f, 2f, 3.2f), Light = new Color(0.8f, 0.9f, 1f),
            People = Folk.Echo, Skin = new Color(0.7f, 0.82f, 0.95f), Cloth = new Color(0.3f, 0.38f, 0.55f), Indoor = false,
        };
        private static readonly Theme Gears = new Theme
        {
            Prefix = "GGears", Sky = new Color(0.12f, 0.08f, 0.05f), Floor = new Color(0.3f, 0.2f, 0.12f), Top = new Color(0.72f, 0.55f, 0.3f),
            Wall = new Color(0.35f, 0.24f, 0.15f), Glow = new Color(3f, 2.1f, 0.6f), Light = new Color(1f, 0.8f, 0.5f),
            People = Folk.Knight, Skin = new Color(0.8f, 0.6f, 0.28f), Cloth = new Color(0.35f, 0.18f, 0.12f),
        };
        private static readonly Theme Thorns = new Theme
        {
            Prefix = "GThorn", Sky = new Color(0.05f, 0.07f, 0.03f), Floor = new Color(0.22f, 0.16f, 0.12f), Top = new Color(0.42f, 0.34f, 0.22f),
            Wall = new Color(0.26f, 0.2f, 0.15f), Glow = new Color(1.3f, 2.6f, 0.7f), Light = new Color(0.75f, 1f, 0.55f),
            People = Folk.Crow, Skin = new Color(0.18f, 0.16f, 0.14f), Cloth = new Color(0.35f, 0.22f, 0.35f),
        };

        // =====================================================================
        // The fights
        // =====================================================================

        public const string GrottoFlag = "2-1:grotto", DenFlag = "2-2:den", GearworksFlag = "2-3:gearworks", ThornGuardFlag = "2F:thornguard";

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
                    Foes = new[] { F(Kind.Fighter, -3f, 5, "Tidebreaker"), F(Kind.Fighter, 4f, 5, "Tidebreaker"), F(Kind.Slime, 6.5f, 4, "Glow Jelly") },
                },
                new Wave
                {
                    Name = "The Cannon Deck", Objective = "Beat the cannon crew",
                    Lines = new[] { "PIP|Pearl-cannons in the back! Knock their shots right back with J!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 7, Name = "Shell Shield" }, F(Kind.Slinger, 6f, 4, "Pearl Gunner"), F(Kind.Slinger, -4f, 4, "Pearl Gunner") },
                },
                new Wave
                {
                    Name = "The Brig", Objective = "Beat the brig guards",
                    Lines = new[] { "Tidebreaker|Nobody gets past the brig! Except prisoners! Going IN!" },
                    Foes = new[] { F(Kind.Brute, 4f, 11, "Big Kelp", 1.25f), new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 6, Name = "Cutlass Duelist", Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 22, Name = "First Mate Barnacle", Size = 1.25f, Combo = 2, Dodger = true },
            ChampionName = "FIRST MATE BARNACLE", ChampionTitle = "Clawdette's right claw", ChampionObjective = "Beat First Mate Barnacle",
            ChampionLines = new[]
            {
                "Barnacle|The Cap'n said nobody touches the pearls. NOBODY.",
                "Barnacle|Some king in a crown of sticks paid us good gold for 'em. Said he'd drain the whole reef dry after.",
                "PIP|The Wilt King hired them! Two swings, then an opening. You know the drill!",
            },
            VictoryTitle = "THE GROTTO IS CLEAR!", VictorySubtitle = "The pirates' cage swings open",
            Victory = new[]
            {
                "Barnacle|Blast it... take yer pearl. Cage is open.",
                "Barnacle|Between you and me, the Cap'n never liked that king. Too much frowning.",
                "PIP|Back up to the reef! The third pearl is free.",
            },
            ExitLabel = "Back to the reef →", ExitObjective = "Head back up to the reef →",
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
                    Foes = new[] { F(Kind.Fighter, -3f, 5, "Frostbound"), F(Kind.Fighter, 3f, 5, "Frostbound"), F(Kind.Slime, 6f, 4, "Snow Slime") },
                },
                new Wave
                {
                    Name = "The Icicle Hall", Objective = "Beat the ice throwers",
                    Lines = new[] { "PIP|Ice throwers! Bat the icicles back with J!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 4, "Icicle Thrower"), F(Kind.Slinger, 5f, 4, "Icicle Thrower"), new Foe { Kind = Kind.Guard, Dx = 1.5f, Hp = 7, Name = "Glacier Shield" } },
                },
                new Wave
                {
                    Name = "The Pack", Objective = "Beat the pack hunters",
                    Lines = new[] { "Frost Hunter|The pack hunts together. The pack never stops." },
                    Foes = new[] { new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 6, Name = "Frost Hunter", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 3f, Hp = 6, Name = "Frost Hunter", Dodger = true }, F(Kind.Brute, 5.5f, 11, "Snowback", 1.25f) },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 28, Name = "Frost-Fang Alpha", Size = 1.55f, Shell = true },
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
                    Foes = new[] { F(Kind.Fighter, -3f, 5, "Cog Knight"), F(Kind.Fighter, 4f, 5, "Cog Knight"), new Foe { Kind = Kind.Guard, Dx = 6f, Hp = 7, Name = "Gear Shield" } },
                },
                new Wave
                {
                    Name = "The Pendulum Hall", Objective = "Beat the bolt flingers",
                    Lines = new[] { "PIP|Bolt flingers! Swat the bolts right back at them!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 4, "Bolt Flinger"), F(Kind.Slinger, 1f, 4, "Bolt Flinger"), F(Kind.Slinger, 6.5f, 4, "Bolt Flinger"), F(Kind.Brute, 4f, 10, "Piston", 1.2f) },
                },
                new Wave
                {
                    Name = "The Escapement", Objective = "Beat the clock guard",
                    Lines = new[] { "Clock Captain|Every second you stay, a second you lose." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 10, Name = "Clock Captain", Combo = 3 }, new Foe { Kind = Kind.Captain, Dx = 4f, Hp = 10, Name = "Clock Captain", Combo = 3, Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 30, Name = "Foreman Sprocket", Size = 1.4f, Combo = 3, Dodger = true },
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

        public static readonly Spec ThornGuard = new Spec
        {
            Scene = "Fight_2F_ThornGuard", LevelId = "2F", DoneFlag = ThornGuardFlag, ReturnSpawn = "after_thornguard", Theme = Thorns,
            Title = "THE THORN GUARD", Subtitle = "The Withered Crown  ·  the roots of the world-tree", Objective = "Break the vines around the root-beds →",
            Intro = new[]
            {
                "Corvus|So. Here we are again, sprout. You, me, and an army between us and a door.",
                "Corvus|The Thorn Ravens feed the vines around the root-beds. Beat them and the vines wither.",
                "Corvus|They wear my old colors. I trained half of them, before I knew better. Let's teach them something new.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Root Gate", Objective = "Beat the thorn ravens",
                    Lines = new[] { "Thorn Raven|Corvus?! The traitor walks with the sprout?", "Corvus|The traitor walks with the GARDENER. Get them!" },
                    Foes = new[] { F(Kind.Fighter, -4f, 6, "Thorn Raven"), F(Kind.Fighter, -1f, 6, "Thorn Raven"), new Foe { Kind = Kind.Guard, Dx = 3f, Hp = 8, Name = "Bramble Shield" }, F(Kind.Slinger, 6.5f, 5, "Spore Slinger") },
                },
                new Wave
                {
                    Name = "The Bramble Maze", Objective = "Beat the bramble wall",
                    Lines = new[] { "Corvus|A shield wall again. Make them swing, or smash through with L!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 8, Name = "Bramble Shield" }, new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 8, Name = "Bramble Shield" }, F(Kind.Brute, 5f, 12, "Root Brute", 1.25f) },
                },
                new Wave
                {
                    Name = "The Sap Wells", Objective = "Beat the sap guard",
                    Lines = new[] { "Thorn Captain|The King drinks first. The King drinks LAST. The King drinks ALL." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 11, Name = "Thorn Captain", Combo = 3, Dodger = true }, F(Kind.Slinger, 2f, 5, "Spore Slinger"), F(Kind.Slinger, 6f, 5, "Spore Slinger") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 36, Name = "Sir Bramblethorn", Size = 1.5f, Combo = 3, Dodger = true },
            ChampionName = "SIR BRAMBLETHORN", ChampionTitle = "The Wilt King's champion", ChampionObjective = "Beat Sir Bramblethorn",
            ChampionLines = new[]
            {
                "Bramblethorn|Corvus. Once you taught us the dark was safe. Now you bring a SEED to the King's door?",
                "Corvus|I was wrong. That's what changed. You can change too.",
                "Bramblethorn|Then let your sprout prove it.",
            },
            VictoryTitle = "THE VINES WITHER", VictorySubtitle = "All three root-beds are open",
            Victory = new[]
            {
                "Bramblethorn|...The vines are dying. Good. They always hurt.",
                "Corvus|The root-beds are open. Plant the seeds, sprout. I'll watch the stairs.",
                "PIP|Let's wake up the Evergreen Heart.",
            },
            ExitLabel = "Back to the Crown →", ExitObjective = "Head back up into the Crown →",
        };

        public static readonly Spec[] All = { Grotto, Den, Gearworks, ThornGuard };
    }
}
