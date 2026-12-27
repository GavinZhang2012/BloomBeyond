using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.Level;
using BloomBeyond.UI;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds the 2D STORY FIGHTS (Gauntlet scenes) entered from the planets through fight doors.
    /// Each one: an intro talk, a few waves of foes (most of them PEOPLE with weapons: Duelists),
    /// a champion with a health bar, and a way back to the planet. All the content is in Specs below.
    ///
    ///   Glimmermarsh   Bandit Hideout   (Snagtooth; lantern 3 is locked in a bandit cage until you win)
    ///   Cinder-4       Scorch Camp      (Captain Cinderclaw; the raiders' palisade blocks the last boulder)
    ///   Whisper-Ring   Belfry, Echo Gallery, Overture Stage  (the Squall, the Storm-Crow's band: one per chime)
    ///   Hollow Core    Barracks, Hall of Echoes, Vanguard     (the Hollow Knights: one per pedestal)
    /// </summary>
    internal static partial class GauntletBuilder
    {
        // =====================================================================
        // Data
        // =====================================================================

        // Bomber .. Lancer are chapter 2's tougher foes (built in GauntletBuilder.Verdant.cs).
        internal enum Kind { Slime, Frog, Brute, Fighter, Guard, Captain, Slinger, Bomber, Mender, Burster, Knight, Lancer }
        internal enum Folk { Toad, Raider, Crow, Knight, Echo }

        internal class Foe
        {
            public Kind Kind; public float Dx; public int Hp; public string Name; public float Size = 1f; public bool Shell; public int Combo = 1; public bool Dodger;
        }

        internal class Wave
        {
            public string Name, Objective, PipStart = "", PipClear = "";
            public string[] Lines = new string[0];
            public Foe[] Foes;
        }

        internal class Theme
        {
            public string Prefix;
            public Color Sky, Floor, Top, Wall, Glow, Light;
            public Folk People;
            public Color Skin, Cloth;
            public bool Indoor = true;
        }

        internal class Spec
        {
            public string Scene, LevelId, DoneFlag, ReturnSpawn;
            public string Folder = "Story";     // Under Scenes/.
            public string SideQuest = "";       // A SideQuests id: replayable, and the first win grants its upgrade.
            public string Title, Subtitle, Objective;
            public string[] Intro = new string[0];
            public Wave[] Waves;
            public Foe Champion;
            public string ChampionName, ChampionTitle, ChampionObjective;
            public string[] ChampionLines = new string[0];
            public string VictoryTitle, VictorySubtitle, ExitLabel, ExitObjective;
            public string[] Victory = new string[0];
            public Theme Theme;
            public string Path => Root + "/Scenes/" + Folder + "/" + Scene + ".unity";
            public string ReturnScene => Levels.Get(LevelId).PlanetScene;
        }

        private static Foe F(Kind k, float dx, int hp, string name = null, float size = 1f) => new Foe { Kind = k, Dx = dx, Hp = hp, Name = name, Size = size };

        // =====================================================================
        // Themes
        // =====================================================================

        private static readonly Theme Swamp = new Theme
        {
            Prefix = "GSwamp", Sky = new Color(0.04f, 0.08f, 0.07f), Floor = new Color(0.16f, 0.22f, 0.17f), Top = new Color(0.32f, 0.5f, 0.3f),
            Wall = new Color(0.2f, 0.17f, 0.13f), Glow = new Color(1.4f, 2.4f, 0.9f), Light = new Color(0.7f, 1f, 0.6f),
            People = Folk.Toad, Skin = new Color(0.45f, 0.55f, 0.28f), Cloth = new Color(0.45f, 0.3f, 0.2f),
        };
        private static readonly Theme Scorch = new Theme
        {
            Prefix = "GScorch", Sky = new Color(0.12f, 0.05f, 0.04f), Floor = new Color(0.2f, 0.14f, 0.13f), Top = new Color(0.55f, 0.36f, 0.27f),
            Wall = new Color(0.3f, 0.17f, 0.14f), Glow = new Color(3f, 1.1f, 0.25f), Light = new Color(1f, 0.55f, 0.3f),
            People = Folk.Raider, Skin = new Color(0.85f, 0.35f, 0.2f), Cloth = new Color(0.25f, 0.2f, 0.2f), Indoor = false,
        };
        private static readonly Theme Clouds = new Theme
        {
            Prefix = "GSky", Sky = new Color(0.45f, 0.6f, 0.85f), Floor = new Color(0.7f, 0.7f, 0.8f), Top = new Color(0.92f, 0.92f, 1f),
            Wall = new Color(0.55f, 0.55f, 0.7f), Glow = new Color(1.6f, 1.2f, 2.8f), Light = new Color(0.85f, 0.85f, 1f),
            People = Folk.Crow, Skin = new Color(0.16f, 0.17f, 0.25f), Cloth = new Color(0.5f, 0.25f, 0.6f), Indoor = false,
        };
        private static readonly Theme Hollow = new Theme
        {
            Prefix = "GHollow", Sky = new Color(0.03f, 0.02f, 0.06f), Floor = new Color(0.14f, 0.1f, 0.2f), Top = new Color(0.3f, 0.24f, 0.42f),
            Wall = new Color(0.22f, 0.17f, 0.35f), Glow = new Color(1.3f, 0.7f, 3f), Light = new Color(0.75f, 0.6f, 1f),
            People = Folk.Knight, Skin = new Color(0.4f, 0.32f, 0.65f), Cloth = new Color(0.12f, 0.1f, 0.18f),
        };

        // =====================================================================
        // The fights
        // =====================================================================

        public const string HideoutFlag = "1-1:hideout", ScorchFlag = "1-2:scorchcamp";
        public const string BelfryFlag = "1-3:belfry", GalleryFlag = "1-3:gallery", OvertureFlag = "1-3:overture";
        public const string BarracksFlag = "F:barracks", EchoesFlag = "F:echoes", VanguardFlag = "F:vanguard";

        public static readonly Spec Hideout = new Spec
        {
            Scene = "Fight_1-1_Hideout", LevelId = "1-1", DoneFlag = HideoutFlag, ReturnSpawn = "after_hideout", Theme = Swamp,
            Title = "THE BANDIT HIDEOUT", Subtitle = "Glimmermarsh  ·  under the Den Isle", Objective = "Get the lantern back from the bandits →",
            Intro = new[]
            {
                "PIP|A tunnel under the Den Isle! The bandits dragged the last lantern down here.",
                "PIP|Smells like swamp gas and bad decisions. Let's go get it back.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Hideout Entrance", Objective = "Beat the bandit lookouts",
                    Lines = new[] { "Toad Lookout|OI! Nobody comes in the hideout! Boss's orders!", "Toad Lookout|Get the sprout, lads!" },
                    PipClear = "Lookouts down! The tunnel keeps going...",
                    Foes = new[] { F(Kind.Fighter, -3f, 4, "Toad Lookout"), F(Kind.Fighter, 4f, 4, "Toad Lookout"), F(Kind.Frog, 6.5f, 3) },
                },
                new Wave
                {
                    Name = "The Loot Cave", Objective = "Beat the loot guards",
                    Lines = new[]
                    {
                        "Toad Guard|Halt! This is the LOOT cave. Stolen things only!",
                        "PIP|A shield! J and K will clank off it. Wait for him to swing, then hit him while his guard is down...",
                        "PIP|Be patient. He can only hide behind it until he swings!",
                    },
                    PipClear = "Look at all this stolen stuff... Lanterns, umbrellas, a bathtub?!",
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = 3f, Hp = 5, Name = "Toad Guard" }, F(Kind.Slinger, -4f, 3, "Toad Slinger"), F(Kind.Slinger, 6.5f, 3, "Toad Slinger") },
                },
                new Wave
                {
                    Name = "Mudjaw's Revenge", Objective = "Beat Mudjaw (again)",
                    Lines = new[]
                    {
                        "Mudjaw|YOU! The weed from the swamp!",
                        "Mudjaw|I landed in the mud. Face first. Do you know how long it takes to get mud out of your EARS?",
                        "Mudjaw|And that bird isn't here to save you this time!",
                        "PIP|He's right, Corvus isn't here. But you've been training since then. Show him!",
                    },
                    PipClear = "Ha! Back to the mud with you, Mudjaw!",
                    Foes = new[] { F(Kind.Brute, 4f, 10, "Mudjaw", 1.2f), F(Kind.Fighter, -3f, 4, "Toad Lookout") },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 16, Name = "Snagtooth", Size = 1.2f, Combo = 2, Dodger = true },
            ChampionName = "SNAGTOOTH", ChampionTitle = "The Bandit's right hand", ChampionObjective = "Beat Snagtooth",
            ChampionLines = new[]
            {
                "Snagtooth|Heh. So YOU'RE the sprout Mudjaw keeps crying about.",
                "Snagtooth|Name's Snagtooth. I guard the boss's loot. I guard his lanterns. I guard his snacks.",
                "Snagtooth|And I don't lose to vegetables.",
                "PIP|He swings TWICE. Dodge the second swing, then strike while he catches his breath!",
            },
            VictoryTitle = "THE HIDEOUT IS CLEAR!", VictorySubtitle = "The bandits drop their loot and run",
            Victory = new[]
            {
                "Snagtooth|Ugh... fine... take your lantern. The bandit cage is open.",
                "Snagtooth|Hey. Sprout. The boss wasn't always like this, you know.",
                "Snagtooth|One night a voice came out of the dark sky. It promised him every light in the marsh... if he gave it the Power Core.",
                "PIP|A voice in the dark... Let's remember that.",
                "PIP|Back up top! The last lantern is free.",
            },
            ExitLabel = "Back to the marsh →", ExitObjective = "Head back up to the marsh →",
        };

        public static readonly Spec ScorchCamp = new Spec
        {
            Scene = "Fight_1-2_ScorchCamp", LevelId = "1-2", DoneFlag = ScorchFlag, ReturnSpawn = "after_scorch", Theme = Scorch,
            Title = "THE SCORCH CAMP", Subtitle = "Cinder-4  ·  the raiders' palisade", Objective = "Drive the Scorch Raiders out →",
            Intro = new[]
            {
                "PIP|The Scorch Raiders built a wooden wall right across the canyon, in front of the last boulder.",
                "PIP|The Magma Beetle hired them to guard it. Time to give them their notice!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Palisade", Objective = "Beat the raiders",
                    Lines = new[] { "Scorch Raider|Halt! This canyon belongs to the Magma Beetle now!", "Scorch Raider|...He pays us in warm rocks. Very generous." },
                    Foes = new[] { F(Kind.Fighter, -3f, 4, "Scorch Raider"), F(Kind.Fighter, 4f, 4, "Scorch Raider"), F(Kind.Slime, 6.5f, 3, "Magma Slime") },
                },
                new Wave
                {
                    Name = "The Fire Line", Objective = "Beat the fire throwers",
                    Lines = new[] { "PIP|Fire throwers in the back, a shield in front. Knock the fireballs back with J!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 6, Name = "Raider Shieldbearer" }, F(Kind.Slinger, 6f, 3, "Fire Thrower"), F(Kind.Slinger, -4f, 3, "Fire Thrower") },
                },
                new Wave
                {
                    Name = "The Hot Springs", Objective = "Beat the raiders",
                    Lines = new[] { "Scorch Raider|You'll never get past the Hot Springs! They're... very hot!" },
                    Foes = new[] { F(Kind.Slime, 5f, 7, "Big Magma Slime", 1.7f), new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 5, Name = "Raider Duelist", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 3f, Hp = 5, Name = "Raider Duelist", Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 18, Name = "Captain Cinderclaw", Size = 1.25f, Combo = 3 },
            ChampionName = "CAPTAIN CINDERCLAW", ChampionTitle = "Leader of the Scorch Raiders", ChampionObjective = "Beat Captain Cinderclaw",
            ChampionLines = new[]
            {
                "Cinderclaw|So. The little gardener wants my canyon.",
                "Cinderclaw|The Beetle pays us in warm rocks, sprout. Do you know how rare warm rocks are?",
                "Cinderclaw|...Very rare. EN GARDE!",
                "PIP|Three swings in a row! Back off, count to three, then hit him!",
            },
            VictoryTitle = "THE RAIDERS FLEE!", VictorySubtitle = "The palisade comes down",
            Victory = new[]
            {
                "Cinderclaw|Bah! Keep your canyon. The Beetle's been acting strange anyway.",
                "Cinderclaw|Sitting on that glowing core like an egg... talking to the dark sky every night. Gives me the shivers.",
                "PIP|Talking to the dark... just like the Bandit. Something out there wants those Power Cores.",
                "PIP|The palisade is down. The last boulder is right behind it!",
            },
            ExitLabel = "Back to the canyon →", ExitObjective = "Head back to the canyon →",
        };

        public static readonly Spec Belfry = new Spec
        {
            Scene = "Fight_1-3_Belfry", LevelId = "1-3", DoneFlag = BelfryFlag, ReturnSpawn = "after_belfry", Theme = Clouds,
            Title = "THE BELFRY", Subtitle = "Whisper-Ring  ·  the Squall's drum stage", Objective = "Free the east chime from the Squall →",
            Intro = new[]
            {
                "PIP|The Storm-Crow's band, the Squall, locked the east chime in a storm cage. The key is up here in their belfry.",
                "Maestro Trill|(on the radio) Careful, little one! The Squall plays LOUD. And they don't play fair.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Soundcheck", Objective = "Beat the crow cadets",
                    Lines = new[] { "Crow Cadet|Soundcheck, one two! Oh look, a heckler!", "Crow Cadet|Squall cadets, ATTACK! On the beat!" },
                    Foes = new[] { F(Kind.Fighter, -3f, 4, "Crow Cadet"), F(Kind.Fighter, 3f, 4, "Crow Cadet"), F(Kind.Fighter, 6f, 4, "Crow Cadet") },
                },
                new Wave
                {
                    Name = "The Horn Section", Objective = "Beat the horn section",
                    Lines = new[] { "PIP|They're shooting music notes! Bat them back with J... they hate their own tunes." },
                    Foes = new[] { F(Kind.Slinger, -4f, 3, "Horn Crow"), F(Kind.Slinger, 6f, 3, "Horn Crow"), new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 6, Name = "Cymbal Crow" } },
                },
                new Wave
                {
                    Name = "Backup Dancers", Objective = "Beat the backup dancers",
                    Lines = new[] { "Crow Dancer|Five, six, seven, eight! Dodge, spin, peck!" },
                    Foes = new[] { new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 5, Name = "Crow Dancer", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 3f, Hp = 5, Name = "Crow Dancer", Dodger = true }, F(Kind.Slinger, 6.5f, 3, "Horn Crow") },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 16, Name = "Rattatat", Size = 1.3f },
            ChampionName = "RATTATAT", ChampionTitle = "The Squall's drummer", ChampionObjective = "Beat Rattatat",
            ChampionLines = new[]
            {
                "Rattatat|BA-DUM-TSSS! Who's ready for a DRUM SOLO?!",
                "Rattatat|The boss says the loudest song in the sky is gonna be OURS. And it starts with me drumming on YOU!",
                "PIP|He charges like a drumroll after the red glow. Jump or dash past, then whack him while he's panting!",
            },
            VictoryTitle = "THE BELFRY FALLS SILENT", VictorySubtitle = "The east chime's storm cage opens",
            Victory = new[]
            {
                "Rattatat|Ow... my sticks... Okay, okay, the east cage is open.",
                "Rattatat|Look, the boss used to be nice. He was Maestro Trill's best student. Then he lost the Sky Song festival.",
                "Rattatat|After that, a voice started singing to him from the dark. Said it could make him the LOUDEST.",
                "PIP|That voice again. Bandit, Beetle, and now the Storm-Crow...",
                "PIP|Back to the clouds! Go ring that east chime!",
            },
            ExitLabel = "Back to the clouds →", ExitObjective = "Head back to the east isle →",
        };

        public static readonly Spec Gallery = new Spec
        {
            Scene = "Fight_1-3_Gallery", LevelId = "1-3", DoneFlag = GalleryFlag, ReturnSpawn = "after_gallery", Theme = Clouds,
            Title = "THE ECHO GALLERY", Subtitle = "Whisper-Ring  ·  where every sound comes back", Objective = "Free the west chime from the Squall →",
            Intro = new[]
            {
                "PIP|The Echo Gallery. Every sound in here bounces back twice as loud.",
                "Old Hum|(humming over the radio) Hmmm-hmm. Hmm. (He sounds worried.)",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Echo Hall", Objective = "Beat the echo guards",
                    Lines = new[] { "Echo Guard|Who goes there? ...there? ...there?", "PIP|Two shields. Make them swing first!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 6, Name = "Echo Guard" }, new Foe { Kind = Kind.Guard, Dx = 4f, Hp = 6, Name = "Echo Guard" } },
                },
                new Wave
                {
                    Name = "The Choir Loft", Objective = "Beat the choir",
                    Lines = new[] { "Choir Crow|La-la-LAAA! Our notes will knock you right off the cloud!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 3, "Choir Crow"), F(Kind.Slinger, 2f, 3, "Choir Crow"), F(Kind.Slinger, 6.5f, 3, "Choir Crow"), F(Kind.Fighter, 4f, 4, "Crow Cadet") },
                },
                new Wave
                {
                    Name = "The Duet", Objective = "Beat the duet",
                    Lines = new[] { "Crow Twin|We're the Duet! Two crows, one song!", "Crow Twin|...and two beaks!" },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 7, Name = "Crow Twin", Combo = 2 }, new Foe { Kind = Kind.Captain, Dx = 4f, Hp = 7, Name = "Crow Twin", Combo = 2 } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 18, Name = "Diva Shrike", Size = 1.2f, Combo = 2, Dodger = true },
            ChampionName = "DIVA SHRIKE", ChampionTitle = "The Squall's lead singer", ChampionObjective = "Beat Diva Shrike",
            ChampionLines = new[]
            {
                "Diva Shrike|Darling. You're standing on MY stage.",
                "Diva Shrike|When the boss sings the loudest song in the sky, I'll be right beside him. Center stage. Forever.",
                "Diva Shrike|You? You'll be... the audience. Lying down.",
                "PIP|She dodges when you combo her! Two hits, then wait for her to come back to you.",
            },
            VictoryTitle = "THE GALLERY IS QUIET", VictorySubtitle = "The west chime's storm cage opens",
            Victory = new[]
            {
                "Diva Shrike|...My feathers. My beautiful feathers. Fine! The west cage is open.",
                "Diva Shrike|Between us? I don't like the boss's new song. It doesn't sound like HIM anymore. It sounds... hollow.",
                "PIP|Hollow. Like the Hollow Core, where we're taking the Power Cores...",
                "PIP|Back to the clouds! The west chime is free.",
            },
            ExitLabel = "Back to the clouds →", ExitObjective = "Head back to the west isle →",
        };

        public static readonly Spec Overture = new Spec
        {
            Scene = "Fight_1-3_Overture", LevelId = "1-3", DoneFlag = OvertureFlag, ReturnSpawn = "after_overture", Theme = Clouds,
            Title = "THE OVERTURE STAGE", Subtitle = "Whisper-Ring  ·  the Squall's main stage", Objective = "Free the north chime from the Squall →",
            Intro = new[]
            {
                "PIP|The Squall's main stage, way up high. This is where they rehearse the Storm-Crow's big song.",
                "Arpeggia|(on the radio) Their bass player is SO big. Like a whole cloud with a beak. Be careful!",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Roadies", Objective = "Beat the roadies",
                    Lines = new[] { "Roadie Crow|Hey! No fans backstage!" },
                    Foes = new[] { F(Kind.Fighter, -3f, 5, "Roadie Crow"), F(Kind.Fighter, 3f, 5, "Roadie Crow"), new Foe { Kind = Kind.Guard, Dx = 6f, Hp = 6, Name = "Bouncer Crow" } },
                },
                new Wave
                {
                    Name = "The Light Show", Objective = "Beat the light crew",
                    Lines = new[] { "Light Crew|Hit the lights! Hit the... wait, hit HIM!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 3, "Light Crew"), F(Kind.Slinger, 6.5f, 3, "Light Crew"), new Foe { Kind = Kind.Fighter, Dx = 2f, Hp = 5, Name = "Crow Dancer", Dodger = true } },
                },
                new Wave
                {
                    Name = "The Encore", Objective = "Beat the encore",
                    Lines = new[] { "Crow Cadet|ENCORE! ENCORE! Everybody, one more time!", "PIP|Everybody?! Oh no. Charge up some Bloom Energy!" },
                    Foes = new[] { F(Kind.Fighter, -4f, 4, "Crow Cadet"), F(Kind.Fighter, -1f, 4, "Crow Cadet"), F(Kind.Slinger, 6.5f, 3, "Horn Crow"), new Foe { Kind = Kind.Guard, Dx = 3f, Hp = 6, Name = "Cymbal Crow" } },
                },
                new Wave
                {
                    Name = "The Tour Bus", Objective = "Beat the tour managers",
                    Lines = new[] { "Tour Manager|You're not on the guest list! You're not on ANY list!" },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 8, Name = "Tour Manager", Combo = 2 }, new Foe { Kind = Kind.Captain, Dx = 4f, Hp = 8, Name = "Tour Manager", Combo = 2, Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 22, Name = "Basso Profundo", Size = 1.6f, Shell = true },
            ChampionName = "BASSO PROFUNDO", ChampionTitle = "The Squall's bass player", ChampionObjective = "Crack Basso's armor with L, then beat him",
            ChampionLines = new[]
            {
                "Basso Profundo|Doooooong. (That is the lowest note you have ever heard.)",
                "Basso Profundo|The boss... sings high. I sing... low. Together... we shake... the sky... apart.",
                "PIP|He's wearing a thundercloud like armor! J and K bounce off. Crack it with L first!",
            },
            VictoryTitle = "THE SQUALL IS BROKEN UP!", VictorySubtitle = "The north chime's storm cage opens",
            Victory = new[]
            {
                "Basso Profundo|...Doong. (A sad, small note.) The north cage... is open.",
                "Basso Profundo|The voice in the dark... told the boss... bring the core... to the Hollow. Then... the whole sky... would hear him.",
                "PIP|The Hollow. Everyone who stole a core was told to take it THERE. I think we've found who's really behind this.",
                "PIP|Ring the last chime. Then let's go and talk some sense into that Storm-Crow.",
            },
            ExitLabel = "Back to the clouds →", ExitObjective = "Head back to the north isle →",
        };

        public static readonly Spec Barracks = new Spec
        {
            Scene = "Fight_F_Barracks", LevelId = "F", DoneFlag = BarracksFlag, ReturnSpawn = "after_barracks", Theme = Hollow,
            Title = "THE HOLLOW BARRACKS", Subtitle = "The Hollow Core  ·  where the knights sleep", Objective = "Break the first pedestal's crystal lock →",
            Intro = new[]
            {
                "PIP|The pedestals are locked in crystal. The locks are fed by... knights? Living knights, down here?",
                "Lumen|(on the radio) The Hollow Knights. They guarded the Star-Heart once, long ago. Before the light went out.",
                "Lumen|The dark got into their armor. They don't remember who they were. Please... be gentle. As gentle as you can.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Sentry Post", Objective = "Beat the sentries",
                    Lines = new[] { "Hollow Sentry|...Intruder. Light-bringer. The Warden... forbids... light." },
                    Foes = new[] { F(Kind.Fighter, -3f, 5, "Hollow Sentry"), F(Kind.Fighter, 3f, 5, "Hollow Sentry"), new Foe { Kind = Kind.Guard, Dx = 6f, Hp = 7, Name = "Hollow Shield" } },
                },
                new Wave
                {
                    Name = "The Armory", Objective = "Beat the armory guards",
                    Lines = new[] { "PIP|Crystal archers! Their bolts bounce back if you hit them with J." },
                    Foes = new[] { F(Kind.Slinger, -4f, 4, "Crystal Archer"), F(Kind.Slinger, 6.5f, 4, "Crystal Archer"), new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 7, Name = "Hollow Shield" }, F(Kind.Fighter, 4.5f, 5, "Hollow Sentry") },
                },
                new Wave
                {
                    Name = "The Drill Yard", Objective = "Beat the drill squad",
                    Lines = new[] { "Hollow Sergeant|Squad... form up. Strike... as one." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 8, Name = "Hollow Sergeant", Combo = 2 }, new Foe { Kind = Kind.Fighter, Dx = 2f, Hp = 5, Name = "Hollow Sentry", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 5f, Hp = 5, Name = "Hollow Sentry", Dodger = true } },
                },
                new Wave
                {
                    Name = "The Mess Hall", Objective = "Beat the hollow brutes",
                    Lines = new[] { "PIP|Big ones! Watch for the red glow, then get out of the way!" },
                    Foes = new[] { F(Kind.Brute, -3f, 9, "Hollow Brute", 1.15f), F(Kind.Brute, 5f, 9, "Hollow Brute", 1.15f) },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 24, Name = "Knight-Captain Quartz", Size = 1.3f, Combo = 3, Dodger = true },
            ChampionName = "KNIGHT-CAPTAIN QUARTZ", ChampionTitle = "First of the Hollow Knights", ChampionObjective = "Beat Knight-Captain Quartz",
            ChampionLines = new[]
            {
                "Quartz|I... am Quartz. Captain. Of the... of the...",
                "Quartz|I do not remember what we guarded. Only that the Warden says: no light. Never again.",
                "Quartz|Raise your fists, light-bringer.",
                "PIP|Three swings and a dodge. Patience! Wait for the opening.",
            },
            VictoryTitle = "THE BARRACKS FALL", VictorySubtitle = "The first crystal lock shatters",
            Victory = new[]
            {
                "Quartz|...The fog... lifts. I remember now. We guarded the Star-Heart. We kept it SAFE.",
                "Quartz|The Warden was one of us once. The bravest. But it was afraid of the dark between the stars. So afraid...",
                "Quartz|It started taking light. Then hoarding it. Then whispering to anyone greedy enough to bring it more.",
                "PIP|The Bandit. The Beetle. The Storm-Crow. It was the Warden whispering to all of them!",
                "Quartz|Free my knights, light-bringer. Free the Warden, if you can.",
            },
            ExitLabel = "Back to the chamber →", ExitObjective = "Head back to the chamber →",
        };

        public static readonly Spec Echoes = new Spec
        {
            Scene = "Fight_F_Echoes", LevelId = "F", DoneFlag = EchoesFlag, ReturnSpawn = "after_echoes", Theme = Hollow,
            Title = "THE HALL OF ECHOES", Subtitle = "The Hollow Core  ·  the Warden remembers its enemies", Objective = "Break the second pedestal's crystal lock →",
            Intro = new[]
            {
                "PIP|These crystals are showing... us. Everything we've done. The marsh, the canyon, the clouds.",
                "PIP|The Warden has been watching the whole time. And it's made COPIES.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Echo of the Marsh", Objective = "Beat the marsh echoes",
                    Lines = new[] { "Echo of Mudjaw|YOU! The weed from the swamp! ...the weed... the weed... (it only knows that one line)" },
                    Foes = new[] { F(Kind.Brute, 4f, 10, "Echo of Mudjaw", 1.2f), F(Kind.Fighter, -3f, 5, "Echo of a Lookout"), F(Kind.Frog, 6.5f, 4) },
                },
                new Wave
                {
                    Name = "Echo of the Canyon", Objective = "Beat the canyon echoes",
                    Lines = new[] { "Echo of Cinderclaw|En garde! En garde! En garde!" },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = 3f, Hp = 9, Name = "Echo of Cinderclaw", Combo = 3 }, F(Kind.Slime, -3f, 4, "Echo Slime"), F(Kind.Slime, 6.5f, 4, "Echo Slime") },
                },
                new Wave
                {
                    Name = "Echo of the Clouds", Objective = "Beat the cloud echoes",
                    Lines = new[] { "Echo of Shrike|Darling... darling... darling..." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = 2f, Hp = 9, Name = "Echo of Shrike", Combo = 2, Dodger = true }, F(Kind.Slinger, -4f, 4, "Echo Horn"), F(Kind.Slinger, 6.5f, 4, "Echo Horn") },
                },
                new Wave
                {
                    Name = "Echo of the Training Ground", Objective = "Beat the echoes",
                    Lines = new[]
                    {
                        "PIP|Wait. That one looks like... Corvus?!",
                        "Echo of Corvus|Run home, little sprout. You are not ready. You will never be ready.",
                        "PIP|That's not what he'd say. That's what the WARDEN wants you to think. Break it!",
                    },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = 3f, Hp = 12, Name = "Echo of Corvus", Combo = 3, Dodger = true }, new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 7, Name = "Hollow Shield" } },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 26, Name = "Echo of Clinker", Size = 1.6f, Shell = true },
            ChampionName = "ECHO OF CLINKER", ChampionTitle = "The Warden's copy of the slag golem", ChampionObjective = "Crack the echo's armor with L, then beat it",
            ChampionLines = new[]
            {
                "Echo of Clinker|Rock... does not... break. Rock... does not... break.",
                "PIP|We've heard that one before. You know what to do: L first!",
            },
            VictoryTitle = "THE ECHOES FADE", VictorySubtitle = "The second crystal lock shatters",
            Victory = new[]
            {
                "PIP|They were just copies. Shadows of shadows. The Warden is scared of you, you know that?",
                "Corvus|(on the radio, crackly) ...Sprout? Can you hear me? I followed your ship's trail.",
                "Corvus|I saw those echoes. Including the one of me. For the record: you WERE ready. You've always been ready.",
                "Corvus|I'm coming down. Save me a fight.",
            },
            ExitLabel = "Back to the chamber →", ExitObjective = "Head back to the chamber →",
        };

        public static readonly Spec Vanguard = new Spec
        {
            Scene = "Fight_F_Vanguard", LevelId = "F", DoneFlag = VanguardFlag, ReturnSpawn = "after_vanguard", Theme = Hollow,
            Title = "THE WARDEN'S VANGUARD", Subtitle = "The Hollow Core  ·  the last line before the Warden", Objective = "Break the last pedestal's crystal lock →",
            Intro = new[]
            {
                "Corvus|There you are. Look at you: four moves, a beam, and a Supernova. Not bad for a sprout.",
                "Corvus|Obsidian says you were his fastest student. Yes, he works for me. Who did you think sent you a teacher?",
                "Corvus|Long ago, I came here to stop the Warden. I lost. I've been running from that ever since.",
                "Corvus|Not this time. Its whole army is between us and the last lock. Ready?",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Outer Guard", Objective = "Beat the outer guard",
                    Lines = new[] { "Hollow Sentry|The Warden... commands... NO LIGHT!", "Corvus|We'll see about that. Go, sprout! I'll keep their friends busy!" },
                    Foes = new[] { F(Kind.Fighter, -4f, 5, "Hollow Sentry"), F(Kind.Fighter, -1f, 5, "Hollow Sentry"), new Foe { Kind = Kind.Guard, Dx = 3f, Hp = 7, Name = "Hollow Shield" }, F(Kind.Slinger, 6.5f, 4, "Crystal Archer") },
                },
                new Wave
                {
                    Name = "The Crystal Wall", Objective = "Beat the shield wall",
                    Lines = new[] { "Corvus|A shield wall! Make them swing, or smash through with L. You know this!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = -3f, Hp = 7, Name = "Hollow Shield" }, new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 7, Name = "Hollow Shield" }, new Foe { Kind = Kind.Guard, Dx = 5f, Hp = 7, Name = "Hollow Shield" } },
                },
                new Wave
                {
                    Name = "The Storm of Bolts", Objective = "Beat the archers",
                    Lines = new[] { "Corvus|Archers! Bat their bolts right back at them!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 4, "Crystal Archer"), F(Kind.Slinger, 1f, 4, "Crystal Archer"), F(Kind.Slinger, 6.5f, 4, "Crystal Archer"), F(Kind.Brute, 4f, 9, "Hollow Brute", 1.15f) },
                },
                new Wave
                {
                    Name = "The Honor Guard", Objective = "Beat the honor guard",
                    Lines = new[] { "Hollow Sergeant|The Honor Guard... has never fallen.", "Corvus|There's a first time for everything." },
                    Foes = new[] { new Foe { Kind = Kind.Captain, Dx = -3f, Hp = 9, Name = "Honor Guard", Combo = 3 }, new Foe { Kind = Kind.Captain, Dx = 4f, Hp = 9, Name = "Honor Guard", Combo = 3, Dodger = true } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 30, Name = "Sentinel Prime", Size = 1.45f, Combo = 3, Dodger = true },
            ChampionName = "SENTINEL PRIME", ChampionTitle = "The Warden's last guardian", ChampionObjective = "Beat Sentinel Prime",
            ChampionLines = new[]
            {
                "Sentinel Prime|Corvus. The bird who ran away.",
                "Corvus|Hello, old friend. I'm done running. And this time, I brought someone.",
                "Sentinel Prime|The sprout? The Warden will drink its light like all the others.",
                "Corvus|Sprout. Everything I taught you. Everything the planets taught you. Now!",
            },
            VictoryTitle = "THE VANGUARD FALLS", VictorySubtitle = "The last crystal lock shatters",
            Victory = new[]
            {
                "Sentinel Prime|...Light. I had forgotten how warm it is. Thank you.",
                "Corvus|All three locks are broken. Place the cores, and the Warden's door will open.",
                "Corvus|It isn't evil, sprout. It's scared. Scared of the dark. Show it there's another way.",
                "PIP|Let's go light up the Hollow Core. For good.",
            },
            ExitLabel = "Back to the chamber →", ExitObjective = "Head back to the chamber →",
        };

        public static readonly Spec[] All = { Hideout, ScorchCamp, Belfry, Gallery, Overture, Barracks, Echoes, Vanguard };

        // =====================================================================
        // Side quests (gauntlets that can be replayed; the first win grants the quest's upgrade)
        // =====================================================================

        public const string IronDuelFlag = "sq:iron-duel", SkyGauntletFlag = "sq:sky-gauntlet";

        public static readonly Spec IronDuel = new Spec
        {
            Scene = "SideQuest_IronDuel", Folder = "SideQuests", SideQuest = SideQuests.IronDuel,
            LevelId = "1-2", DoneFlag = IronDuelFlag, ReturnSpawn = "after_ironduel", Theme = Scorch,
            Title = "THE IRON DUEL", Subtitle = "Cinder-4  ·  the old forge proving ground", Objective = "Win the Iron Duel →",
            Intro = new[]
            {
                "Forgemaster Tuff|(on the radio) This is the forge knights' proving ground. Every apprentice who wanted a hammer had to win here.",
                "Forgemaster Tuff|Beat my apprentices, then the Iron Marshal. Win, and I'll forge you a pair of Ember Knuckles.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "The Apprentice Ring", Objective = "Beat the forge apprentices",
                    Lines = new[] { "Forge Apprentice|A challenger! Hammers up, everyone!" },
                    PipClear = "Apprentices down! On to the anvil wall.",
                    Foes = new[] { F(Kind.Fighter, -3f, 4, "Forge Apprentice"), F(Kind.Fighter, 3f, 4, "Forge Apprentice"), F(Kind.Slime, 6.5f, 3, "Magma Slime") },
                },
                new Wave
                {
                    Name = "The Anvil Wall", Objective = "Beat the anvil guards",
                    Lines = new[] { "PIP|Shields! Make them swing first... or smash right through with L!" },
                    Foes = new[] { new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 6, Name = "Anvil Guard" }, new Foe { Kind = Kind.Guard, Dx = 5f, Hp = 6, Name = "Anvil Guard" }, F(Kind.Slinger, -4f, 3, "Spark Thrower") },
                },
            },
            Champion = new Foe { Kind = Kind.Brute, Dx = 6f, Hp = 22, Name = "Iron Marshal", Size = 1.5f, Shell = true },
            ChampionName = "THE IRON MARSHAL", ChampionTitle = "Undefeated champion of the forge", ChampionObjective = "Crack the Iron Marshal's armor with L, then beat it",
            ChampionLines = new[]
            {
                "Iron Marshal|CLANG. CLANG. A new challenger... steps into... the ring.",
                "Iron Marshal|No fist... has dented... this armor... in a hundred years.",
                "PIP|J and K will just bounce off that. L first! Then pile on!",
            },
            VictoryTitle = "THE IRON DUEL IS WON!", VictorySubtitle = "The proving ground has a new champion",
            Victory = new[]
            {
                "Iron Marshal|...Dented. At last. A worthy... champion.",
                "Forgemaster Tuff|(on the radio) HA! I heard that CLANG from the crater! You did it, sprout!",
                "Forgemaster Tuff|The Ember Knuckles are yours. Your L hits harder now, and when it cracks armor... the whole room feels it.",
            },
            ExitLabel = "Back to the crater →", ExitObjective = "Head back to the crater →",
        };

        public static readonly Spec SkyGauntlet = new Spec
        {
            Scene = "SideQuest_SkyGauntlet", Folder = "SideQuests", SideQuest = SideQuests.SkyGauntlet,
            LevelId = "1-3", DoneFlag = SkyGauntletFlag, ReturnSpawn = "after_skygauntlet", Theme = Clouds,
            Title = "THE SKY GAUNTLET", Subtitle = "Whisper-Ring  ·  the wind knights' trial", Objective = "Clear the Sky Gauntlet →",
            Intro = new[]
            {
                "Wing-Captain Aria|(on the radio) Welcome to the Sky Gauntlet! The wind knights trained here before every festival.",
                "Wing-Captain Aria|Three trials, then me. Get through all of it, and the Golden Seed Core is yours.",
            },
            Waves = new[]
            {
                new Wave
                {
                    Name = "Trial of Wings", Objective = "Beat the sky cadets",
                    Lines = new[] { "Sky Cadet|First trial! Try to keep up!" },
                    Foes = new[] { new Foe { Kind = Kind.Fighter, Dx = -3f, Hp = 4, Name = "Sky Cadet", Dodger = true }, new Foe { Kind = Kind.Fighter, Dx = 3f, Hp = 4, Name = "Sky Cadet", Dodger = true }, F(Kind.Fighter, 6f, 4, "Sky Cadet") },
                },
                new Wave
                {
                    Name = "Trial of Arrows", Objective = "Beat the wind archers",
                    Lines = new[] { "PIP|Archers! Bat their shots right back with J!" },
                    Foes = new[] { F(Kind.Slinger, -4f, 3, "Wind Archer"), F(Kind.Slinger, 6.5f, 3, "Wind Archer"), new Foe { Kind = Kind.Guard, Dx = 2f, Hp = 6, Name = "Gust Shield" } },
                },
                new Wave
                {
                    Name = "Trial of Storms", Objective = "Beat the storm squad",
                    Lines = new[] { "PIP|A big one! Watch for the red glow, then Flash-Step right through!" },
                    Foes = new[] { F(Kind.Brute, -2f, 9, "Storm Brute", 1.15f), new Foe { Kind = Kind.Captain, Dx = 4f, Hp = 7, Name = "Gale Sergeant", Combo = 2 } },
                },
            },
            Champion = new Foe { Kind = Kind.Captain, Dx = 6f, Hp = 24, Name = "Wing-Captain Aria", Size = 1.25f, Combo = 3, Dodger = true },
            ChampionName = "WING-CAPTAIN ARIA", ChampionTitle = "Keeper of the Sky Gauntlet", ChampionObjective = "Beat Wing-Captain Aria",
            ChampionLines = new[]
            {
                "Wing-Captain Aria|You made it to the top! Not bad, little sprout.",
                "Wing-Captain Aria|But nobody gets the Golden Seed Core without beating me. En garde!",
                "PIP|Three swings and a dodge. Stay patient and wait for your opening!",
            },
            VictoryTitle = "THE SKY GAUNTLET IS CLEARED!", VictorySubtitle = "Wing-Captain Aria bows",
            Victory = new[]
            {
                "Wing-Captain Aria|Hah... you fight like a storm with roots. I like it.",
                "Wing-Captain Aria|Here: the Golden Seed Core. Your Bloom Gauge can hold a second burst now. Keep charging past the top!",
                "PIP|Two bursts back to back? Oh, this is going to be fun.",
            },
            ExitLabel = "Back to the landing isle →", ExitObjective = "Head back to the landing isle →",
        };

        // =====================================================================
        // Building one fight
        // =====================================================================

        public static void Build(Spec s)
        {
            EnsureFolder(Root + "/Scenes/" + s.Folder);
            var scene = ArenaKit.NewScene();
            Theme th = s.Theme;
            ArenaKit.Lighting(th.Sky, th.Light * 0.7f, th.Light * 0.4f, th.Floor * 0.5f, th.Light, th.Indoor ? 0.95f : 1.25f, new Vector3(40f, -30f, 0f), 30f, 100f);

            const float WaveGap = 20f, FirstWave = 6f;
            float leftX = -14f;
            float bossX = FirstWave + s.Waves.Length * WaveGap + 2f;
            float exitX = bossX + 18f;
            float rightX = exitX + 5f;

            Material floorMat = Mat(th.Prefix + "_Floor", th.Floor, 0.3f);
            Material topMat = Mat(th.Prefix + "_FloorTop", th.Top, 0.15f);
            Material wallMat = Mat(th.Prefix + "_Wall", th.Wall, 0.1f);
            Material glow = Glow(th.Prefix + "_Glow", th.Glow);
            Material puff = Glow("FX_Puff", new Color(1.8f, 1.2f, 0.9f));

            // ---- Ground and walls ----
            Transform t = Empty("Stage", null, Vector3.zero).transform;
            int ground = Layer("Ground");
            float mid = (leftX + rightX) / 2f, length = rightX - leftX;
            var floor = Empty("Floor (collider)", t, new Vector3(mid, 0f, 0f));
            floor.layer = ground;
            Box2D(floor, new Vector2(0f, -1.5f), new Vector2(length, 3f));
            foreach (float wx in new[] { leftX - 0.5f, rightX + 0.5f })
            {
                var wall = Empty("Wall", t, new Vector3(wx, 12f, 0f));
                wall.layer = ground;
                Box2D(wall, Vector2.zero, new Vector2(1f, 30f));
            }
            Prim(PrimitiveType.Cube, "Floor", t, new Vector3(mid, -1.5f, 0.5f), new Vector3(length + 4f, 3f, 5f), floorMat);
            Prim(PrimitiveType.Cube, "Floor Top", t, new Vector3(mid, -0.08f, 0.5f), new Vector3(length + 4f, 0.16f, 5.05f), topMat);
            for (float x = leftX + 3f; x < rightX; x += 7.3f)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Floor Glow", t, new Vector3(x, 0.01f, 1.2f), new Vector3(2.2f, 0.02f, 0.12f), glow), 0f, 20f, 0f));

            // ---- Backdrop ----
            Transform b = Empty("Backdrop", null, Vector3.zero).transform;
            var rng = new System.Random(s.Scene.GetHashCode() & 0xffff);
            if (th.Indoor)
            {
                NoShadow(Prim(PrimitiveType.Cube, "Back Wall", b, new Vector3(mid, 8f, 9f), new Vector3(length + 60f, 20f, 1f), wallMat));
                NoShadow(Prim(PrimitiveType.Cube, "Ceiling", b, new Vector3(mid, 15f, 4f), new Vector3(length + 60f, 1f, 12f), wallMat));
                for (int i = 0; i < length / 10f; i++)
                    NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Stalactite", b, new Vector3(leftX + i * 10f + 3f, 13.2f, 3f), new Vector3(0.6f, 1.8f, 0.6f), wallMat), 0f, 0f, 180f));
            }
            else
            {
                NoShadow(Prim(PrimitiveType.Cube, "Far Haze", b, new Vector3(mid, 6f, 30f), new Vector3(length + 120f, 30f, 1f), Mat(th.Prefix + "_Haze", Color.Lerp(th.Sky, Color.white, 0.25f), 0f)));
            }
            int spires = Mathf.CeilToInt(length / 4.6f) + 4;
            for (int i = 0; i < spires; i++)
            {
                float x = leftX - 8f + i * 4.6f + (float)rng.NextDouble() * 2f;
                float h = 2f + (float)rng.NextDouble() * 6f;
                NoShadow(Prim(th.People == Folk.Crow ? PrimitiveType.Sphere : PrimitiveType.Cube, "Backdrop Piece", b,
                    new Vector3(x, th.People == Folk.Crow ? h * 0.4f : h / 2f, 6f + (float)rng.NextDouble() * 2f),
                    th.People == Folk.Crow ? new Vector3(3.5f, h * 0.6f, 2.5f) : new Vector3(1.4f + (float)rng.NextDouble(), h, 1.4f), th.People == Folk.Crow ? topMat : wallMat));
                if (i % 5 == 2)
                {
                    NoShadow(Prim(PrimitiveType.Cube, "Glow Column", b, new Vector3(x + 1.5f, 7f, 8.3f), new Vector3(0.6f, 14f, 0.2f), glow));
                    CreateLight("Column Glow", b, new Vector3(x + 1.5f, 3f, 6f), LightType.Point, th.Light, 2.5f, 14f);
                }
            }
            Particles("Motes", b, new Vector3(mid, 2f, 1f), ParticleGlow("FX_" + th.Prefix + "Mote", th.Glow), new Vector3(length, 3f, 4f), 24f, 5f, 0.1f, 1.0f, true);
            for (float lx = leftX + 6f; lx < rightX; lx += 16f)
                CreateLight("Stage Light", b, new Vector3(lx, 3f, -3f), LightType.Point, th.Light, 2f, 16f);

            // ---- The player ----
            PlayerController2D player = ArenaKit.Player(new Vector3(-10f, 0.05f, 0f));
            SunkenDojoBuilder.Arch(Empty("Entrance", null, new Vector3(-12.3f, 0f, 1.5f)).transform, wallMat, glow);
            int coin = 0;
            for (int i = 0; i < 4; i++) TestRoomBuilder.Coin(null, new Vector3(-6f + i * 1.4f, 1f + (i % 2) * 0.6f, 0f), $"{s.Scene}:coin:{coin++}");

            // ---- Waves ----
            var gates = new List<Object>();
            var respawns = new List<Object>();
            var waveLines = new List<string>();
            for (int w = 0; w < s.Waves.Length; w++)
            {
                Wave wave = s.Waves[w];
                float gx = FirstWave + w * WaveGap;
                var mobs = new List<Mob>();
                foreach (Foe f in wave.Foes) mobs.Add(MakeFoe(f, gx, th));
                AmbushGate gate = TestRoomBuilder.Gate<AmbushGate>(wave.Name, gx, 2f, new[] { -8f, 8f }, mobs.ToArray(), wallMat, glow, puff, so =>
                {
                    Prop(so, "pipOnStart").stringValue = wave.PipStart ?? "";
                    Prop(so, "pipOnClear").stringValue = wave.PipClear ?? "";
                    Prop(so, "objective").stringValue = wave.Objective;
                });
                gates.Add(gate);
                respawns.Add(Empty($"Respawn (wave {w + 1})", null, new Vector3(gx - 11f, 0.05f, 0f)).transform);
                waveLines.Add(string.Join("\n", wave.Lines));
                TestRoomBuilder.Label(new Vector3(gx, 6.2f, 0f), wave.Name, Hud.Gold);
                for (int i = 0; i < 3; i++)
                    TestRoomBuilder.Coin(null, new Vector3(gx + 10f + i * 1.2f, 2.2f, 0f), $"{s.Scene}:coin:{coin++}");
            }

            // ---- The champion ----
            Mob champion = MakeFoe(s.Champion, bossX, th, out Hurtbox shell, out GameObject shellVisual);
            NoShadow(Prim(PrimitiveType.Cube, "Champion's Dais", b, new Vector3(bossX + 6f, 0.4f, 4f), new Vector3(9f, 0.8f, 3f), wallMat));
            AmbushGate bossGate = TestRoomBuilder.Gate<AmbushGate>(s.ChampionName, bossX, 2f, new[] { -8f, 10f }, new[] { champion }, wallMat, glow, puff, so =>
            {
                Prop(so, "pipOnStart").stringValue = "";
                Prop(so, "pipOnClear").stringValue = "";
                Prop(so, "objective").stringValue = s.ChampionObjective;
            });
            var bossRespawn = Empty("Respawn (champion)", null, new Vector3(bossX - 11f, 0.05f, 0f));
            TestRoomBuilder.Label(new Vector3(bossX + 6f, 6f, 0f), s.ChampionName, Hud.Coral);

            // ---- The way back ----
            var door = Empty("Way Back", null, new Vector3(exitX, 0f, 0f));
            Box2D(door, new Vector2(0f, 1.5f), new Vector2(1.6f, 3f), true);
            SunkenDojoBuilder.Arch(door.transform, wallMat, glow);
            Add<Door2D>(door, so =>
            {
                Prop(so, "targetScene").stringValue = s.ReturnScene;
                Prop(so, "targetSpawn").stringValue = s.ReturnSpawn;
                Prop(so, "prompt").stringValue = "[E] " + s.ExitLabel.Replace(" →", "");
            });
            TestRoomBuilder.Label(new Vector3(exitX, 4f, 0f), s.ExitLabel, Hud.Mint);
            door.SetActive(false);

            // ---- Camera, look, director ----
            ArenaKit.Camera(player.transform, th.Sky);
            // Soft god rays tiled along the whole scrolling level (a pale tint of the theme's sky).
            Color ray = Color.Lerp(th.Sky, new Color(1f, 0.96f, 0.88f), 0.72f);
            int seg = 0;
            for (float cx = leftX + 16f; cx < rightX; cx += 32f, seg++)
                ArenaKit.Shafts(b, 7100 + seg, ray, th.Indoor ? -8f : 16f, 5, th.Indoor ? 0.09f : 0.13f, 10f, false, cx);
            TestRoomBuilder.Set(Object.FindFirstObjectByType<ArenaCamera>(), so =>
            {
                Prop(so, "sideScroll").boolValue = true;
                Prop(so, "minX").floatValue = leftX + 13.3f;
                Prop(so, "maxX").floatValue = rightX - 13.3f;
            });
            GlobalVolume("Volume_" + s.Scene, new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 10f, Contrast = 8f, PostExposure = th.Indoor ? 0.2f : 0f, Vignette = 0.28f });
            var director = new GameObject(s.Title + " (director)");
            Add<Gauntlet>(director, so =>
            {
                Prop(so, "doneFlag").stringValue = s.DoneFlag;
                Prop(so, "sideQuest").stringValue = s.SideQuest ?? "";
                Prop(so, "levelId").stringValue = s.LevelId;
                Prop(so, "title").stringValue = s.Title;
                Prop(so, "subtitle").stringValue = s.Subtitle;
                Prop(so, "objective").stringValue = s.Objective;
                PlanetKit.SetStrings(so, "introLines", s.Intro);
                PlanetKit.SetStrings(so, "waveLines", waveLines.ToArray());
                Ref(so, "player", player);
                Refs(so, "waves", gates.ToArray());
                Refs(so, "waveRespawns", respawns.ToArray());
                Ref(so, "bossGate", bossGate);
                Ref(so, "champion", champion);
                Ref(so, "bossRespawn", bossRespawn.transform);
                Prop(so, "championName").stringValue = s.ChampionName;
                Prop(so, "championTitle").stringValue = s.ChampionTitle;
                Prop(so, "championObjective").stringValue = s.ChampionObjective;
                PlanetKit.SetStrings(so, "championLines", s.ChampionLines);
                if (shell != null) { Ref(so, "championShell", shell); Ref(so, "shellVisual", shellVisual); }
                Prop(so, "victoryTitle").stringValue = s.VictoryTitle;
                Prop(so, "victorySubtitle").stringValue = s.VictorySubtitle;
                PlanetKit.SetStrings(so, "victoryLines", s.Victory);
                Prop(so, "exitObjective").stringValue = s.ExitObjective;
                Ref(so, "exitDoor", door);
            });

            ArenaKit.Save(scene, s.Path);
            Debug.Log($"[Bloom Beyond] {s.Scene}: {s.Waves.Length} waves, {coin} coins, champion {s.ChampionName}");
        }

        // =====================================================================
        // Foes
        // =====================================================================

        private static Mob MakeFoe(Foe f, float gateX, Theme th) => MakeFoe(f, gateX, th, out _, out _);

        private static Mob MakeFoe(Foe f, float gateX, Theme th, out Hurtbox shell, out GameObject shellVisual)
        {
            shell = null;
            shellVisual = null;
            Vector3 pos = new Vector3(gateX + f.Dx, 0f, 0f);
            string name = f.Name ?? f.Kind.ToString();
            switch (f.Kind)
            {
                case Kind.Slime: return MakeSlime(pos, f.Hp, f.Size, name, th);
                case Kind.Frog:
                {
                    SpitFrog frog = TestRoomBuilder.BuildSpitFrog(pos);
                    TestRoomBuilder.Set(frog.GetComponent<Health>(), so => Prop(so, "maxHealth").intValue = f.Hp);
                    return frog;
                }
                case Kind.Slinger: return MakeSlinger(pos, f.Hp, name, th);
                case Kind.Brute: return MakeBrute(pos, f, name, th, out shell, out shellVisual);
                case Kind.Bomber: return MakeBomber(pos, f.Hp, name, th);
                case Kind.Mender: return MakeMender(pos, f.Hp, name, th);
                case Kind.Burster: return MakeBurster(pos, f.Hp, f.Size, name, th);
                case Kind.Knight: return MakeKnight(pos, f, name, th);
                case Kind.Lancer: return MakeLancer(pos, f, name, th);
                default: return MakeDuelist(pos, f, name, th);
            }
        }

        private static MossSlime MakeSlime(Vector3 position, int hp, float size, string name, Theme th)
        {
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, position, hp, new Vector2(0f, 0.4f) * size, new Vector2(1.1f, 0.8f) * size, true);
            body.Visual.localScale = Vector3.one * size;
            if (body.Stars != null) body.Stars.transform.localScale = Vector3.one * size;
            Material gel = Glow(th.Prefix + "_SlimeGel", th.Glow * 0.8f);
            Material crust = Mat(th.Prefix + "_SlimeCrust", th.Wall * 0.7f, 0.4f);
            Material eye = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Prim(PrimitiveType.Sphere, "Gel", body.Visual, new Vector3(0f, 0.38f, 0f), new Vector3(1.2f, 0.78f, 1f), gel);
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Sphere, "Crust", body.Visual, new Vector3(-0.3f + i * 0.2f, 0.7f, -0.1f + (i % 2) * 0.15f), new Vector3(0.36f, 0.16f, 0.34f), crust);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Sphere, "Eye", body.Visual, new Vector3(0.18f * s, 0.5f, 0.42f), new Vector3(0.13f, 0.18f, 0.08f), eye);
            var slime = Add<MossSlime>(body.Root, so => TestRoomBuilder.SetMobParts(so, body, 0.6f * size));
            ArenaKit.FinishBoss(body.Root);
            return slime;
        }

        /// <summary>A person of this theme's people: body, head with their features, feet. Returns the hand (for a weapon).</summary>
        private static Transform Person(Transform v, Folk look, Theme th, float scale)
        {
            var root = Empty("Person", v, Vector3.zero).transform;
            root.localScale = Vector3.one * scale;
            Material skin = Mat(th.Prefix + "_Skin_" + look, look == Folk.Echo ? new Color(0.6f, 0.5f, 0.95f) : th.Skin, look == Folk.Knight || look == Folk.Echo ? 0.85f : 0.4f);
            Material cloth = Mat(th.Prefix + "_Cloth", th.Cloth, 0.2f);
            Material eye = look == Folk.Knight || look == Folk.Echo ? Glow(th.Prefix + "_EyeGlow", th.Glow) : Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Prim(PrimitiveType.Capsule, "Body", root, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.5f, 0.6f), cloth);
            Prim(PrimitiveType.Sphere, "Belt", root, new Vector3(0f, 0.6f, 0f), new Vector3(0.74f, 0.14f, 0.64f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Foot", root, new Vector3(0.18f * s, 0.08f, 0.06f), new Vector3(0.22f, 0.16f, 0.34f), cloth);
                Prim(PrimitiveType.Sphere, "Hand", root, new Vector3(0.42f * s, 0.75f, 0.12f), Vector3.one * 0.2f, skin);
            }
            switch (look)
            {
                case Folk.Toad:
                    Prim(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.38f, 0.02f), new Vector3(0.78f, 0.5f, 0.66f), skin);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye Bump", root, new Vector3(0.2f * s, 1.62f, 0.08f), Vector3.one * 0.2f, skin);
                        Prim(PrimitiveType.Sphere, "Eye", root, new Vector3(0.21f * s, 1.65f, 0.17f), Vector3.one * 0.09f, eye);
                    }
                    Prim(PrimitiveType.Sphere, "Bandana", root, new Vector3(0f, 1.5f, -0.05f), new Vector3(0.8f, 0.14f, 0.7f), Mat("Hideout_Bandana", new Color(0.7f, 0.15f, 0.15f), 0.2f));
                    break;
                case Folk.Raider:
                    Prim(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.4f, 0f), Vector3.one * 0.55f, skin);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Rot(Prim(PrimitiveType.Cylinder, "Horn", root, new Vector3(0.18f * s, 1.72f, 0f), new Vector3(0.08f, 0.16f, 0.08f), Mat("Scorch_Horn", new Color(0.15f, 0.12f, 0.1f), 0.5f)), 0f, 0f, -20f * s);
                        NoShadow(Prim(PrimitiveType.Sphere, "Eye", root, new Vector3(0.12f * s, 1.45f, 0.24f), new Vector3(0.1f, 0.07f, 0.05f), Glow("Scorch_Eye", new Color(3f, 2.2f, 0.4f))));
                    }
                    break;
                case Folk.Crow:
                    Prim(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.4f, 0f), Vector3.one * 0.52f, skin);
                    Rot(Prim(PrimitiveType.Capsule, "Beak", root, new Vector3(0f, 1.36f, 0.33f), new Vector3(0.14f, 0.18f, 0.14f), Mat("Squall_Beak", new Color(0.95f, 0.65f, 0.2f), 0.4f)), 90f, 0f, 0f);
                    Rot(Prim(PrimitiveType.Capsule, "Crest", root, new Vector3(0f, 1.72f, -0.08f), new Vector3(0.1f, 0.18f, 0.1f), cloth), -30f, 0f, 0f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", root, new Vector3(0.13f * s, 1.47f, 0.2f), Vector3.one * 0.08f, Mat("Squall_EyeWhite", Color.white, 0.6f));
                        Rot(Prim(PrimitiveType.Capsule, "Wing", root, new Vector3(0.38f * s, 0.85f, -0.08f), new Vector3(0.18f, 0.38f, 0.4f), skin), 0f, 0f, 10f * s);
                    }
                    break;
                default:   // Knight / Echo: a crystal helmet with a glowing visor.
                    Prim(PrimitiveType.Sphere, "Helmet", root, new Vector3(0f, 1.4f, 0f), new Vector3(0.56f, 0.6f, 0.56f), skin);
                    Rot(Prim(PrimitiveType.Cube, "Crest", root, new Vector3(0f, 1.78f, 0f), new Vector3(0.08f, 0.3f, 0.4f), skin), 0f, 0f, 0f);
                    NoShadow(Prim(PrimitiveType.Cube, "Visor", root, new Vector3(0f, 1.42f, 0.26f), new Vector3(0.36f, 0.06f, 0.05f), eye));
                    for (int s = -1; s <= 1; s += 2)
                        Prim(PrimitiveType.Sphere, "Pauldron", root, new Vector3(0.36f * s, 1.05f, 0f), new Vector3(0.3f, 0.2f, 0.34f), skin);
                    break;
            }
            return root;
        }

        private static Duelist MakeDuelist(Vector3 pos, Foe f, string name, Theme th)
        {
            float size = f.Size;
            bool guard = f.Kind == Kind.Guard;
            bool captain = f.Kind == Kind.Captain;
            Folk look = name.StartsWith("Echo") ? Folk.Echo : th.People;
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, f.Hp, new Vector2(0f, 0.85f) * size, new Vector2(0.9f, 1.7f) * size, false);
            Transform person = Person(body.Visual, look, th, size);

            // The weapon on a pivot at the shoulder (it swings forward around its x axis).
            var pivot = Empty("Weapon Pivot", person, new Vector3(0.42f, 0.8f, 0.12f)).transform;
            Material metal = captain ? Glow(th.Prefix + "_CaptainBlade", th.Glow * 0.7f) : Mat(th.Prefix + "_Blade", new Color(0.75f, 0.75f, 0.8f), 0.85f);
            Prim(PrimitiveType.Cube, "Blade", pivot, new Vector3(0f, 0.45f, 0.05f), new Vector3(0.08f, captain ? 1.0f : 0.8f, 0.05f), metal);
            Prim(PrimitiveType.Cube, "Hilt", pivot, new Vector3(0f, 0.02f, 0.05f), new Vector3(0.26f, 0.06f, 0.08f), Mat(th.Prefix + "_Cloth", th.Cloth, 0.2f));
            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: swing (glow)", pivot, new Vector3(0f, 0.9f, 0.05f), Vector3.one * 0.5f, Glow("Duelist_Tell", new Color(3f, 0.45f, 0.35f)))).transform;
            GameObject shieldGo = null;
            if (guard)
            {
                shieldGo = Empty("Shield", person, new Vector3(-0.1f, 0.85f, 0.42f));
                Prim(PrimitiveType.Cube, "Shield Plate", shieldGo.transform, Vector3.zero, new Vector3(0.75f, 0.95f, 0.1f), Mat(th.Prefix + "_Shield", Color.Lerp(th.Wall, Color.white, 0.25f), 0.6f));
                NoShadow(Prim(PrimitiveType.Sphere, "Shield Boss", shieldGo.transform, new Vector3(0f, 0f, 0.06f), new Vector3(0.25f, 0.25f, 0.06f), Glow(th.Prefix + "_Glow", th.Glow)));
            }
            if (captain)   // A cape.
                Prim(PrimitiveType.Cube, "Cape", person, new Vector3(0f, 0.85f, -0.32f), new Vector3(0.7f, 1.0f, 0.06f), Glow(th.Prefix + "_Cape", th.Glow * 0.35f));

            var weapon = Empty("Weapon Hitbox", body.Root.transform, new Vector3(0.9f, 0f, 0f));
            Box2D(weapon, new Vector2(0f, 0.9f * size), new Vector2(1.4f * size, 1.3f * size), true);
            Hitbox hit = Add<Hitbox>(weapon, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "damage").intValue = 1;
                Prop(so, "knockback").floatValue = 8f;
            });

            var duelist = Add<Duelist>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.45f * size);
                Ref(so, "weaponHitbox", hit);
                Ref(so, "tell", tell);
                Ref(so, "weaponPivot", pivot);
                Ref(so, "hurtbox", body.Hurtbox);
                Prop(so, "shield").boolValue = guard;
                if (shieldGo != null) Ref(so, "shieldVisual", shieldGo);
                Prop(so, "dodger").boolValue = f.Dodger;
                Prop(so, "comboHits").intValue = Mathf.Max(1, f.Combo);
                Prop(so, "attackRange").floatValue = 2.2f * Mathf.Max(1f, size * 0.9f);
                Prop(so, "walkSpeed").floatValue = guard ? 2f : captain ? 3f : 2.6f;
                Prop(so, "windupTime").floatValue = captain ? 0.42f : 0.5f;
                Prop(so, "recoverTime").floatValue = captain ? 0.7f : guard ? 1.0f : 0.8f;
                Prop(so, "knockbackTaken").floatValue = captain ? 0.4f : 0.7f;
                Prop(so, "wakeRange").floatValue = 16f;
            });
            ArenaKit.FinishBoss(body.Root);
            return duelist;
        }

        /// <summary>A ranged person: the Spit-Frog brain (aims an arcing shot after a swell), with a person's body.</summary>
        private static SpitFrog MakeSlinger(Vector3 pos, int hp, string name, Theme th)
        {
            Folk look = name.StartsWith("Echo") ? Folk.Echo : th.People;
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, hp, new Vector2(0f, 0.85f), new Vector2(0.9f, 1.7f), false);
            Transform person = Person(body.Visual, look, th, 0.95f);
            Prim(PrimitiveType.Cylinder, "Launcher", person, new Vector3(0.3f, 1.0f, 0.3f), new Vector3(0.16f, 0.3f, 0.16f), Mat(th.Prefix + "_Blade", new Color(0.75f, 0.75f, 0.8f), 0.85f));
            var mouth = Empty("Mouth", body.Root.transform, new Vector3(0f, 1.2f, 0f));
            GameObject pop = ArenaKit.Pop(th.Prefix + "ShotPop", th.Glow, 12);
            Projectile shot = ArenaKit.Shot(th.Prefix + "Shot", 0.3f, 3f, true, Glow("FX_" + th.Prefix + "Shot", th.Glow), Glow("FX_BubbleReflected", new Color(2.8f, 2f, 0.5f)), pop);
            var slinger = Add<SpitFrog>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.45f);
                Ref(so, "bubblePrefab", shot);
                Ref(so, "mouth", mouth.transform);
                Prop(so, "spitInterval").floatValue = 2.8f;
                Prop(so, "spitRange").floatValue = 12f;
            });
            ArenaKit.FinishBoss(body.Root);
            return slinger;
        }

        /// <summary>A big charger (the Bog Brute brain): red glow, charge, pant. Optionally armored until an L hit.</summary>
        private static BogBrute MakeBrute(Vector3 pos, Foe f, string name, Theme th, out Hurtbox shell, out GameObject shellVisual)
        {
            float size = Mathf.Max(1f, f.Size);
            Folk look = name.StartsWith("Echo") ? Folk.Echo : th.People;
            TestRoomBuilder.Body body = TestRoomBuilder.MobBody(name, pos, f.Hp, new Vector2(0f, 0.95f) * size, new Vector2(1.5f, 1.9f) * size, true, armored: f.Shell);
            Transform person = Person(body.Visual, look, th, size * 1.15f);
            person.localScale = new Vector3(size * 1.45f, size * 1.15f, size * 1.3f);   // Broad.
            shell = f.Shell ? body.Hurtbox : null;
            shellVisual = null;
            if (f.Shell)
            {
                var plates = Empty("Armor", body.Visual, Vector3.zero);
                Material dark = Mat(th.Prefix + "_Armor", th.Wall * 0.5f, 0.6f);
                Prim(PrimitiveType.Sphere, "Back Plate", plates.transform, new Vector3(0f, 1.05f * size, -0.3f * size), new Vector3(1.4f, 1.3f, 0.9f) * size, dark);
                for (int s = -1; s <= 1; s += 2)
                    Prim(PrimitiveType.Sphere, "Shoulder Plate", plates.transform, new Vector3(0.6f * s * size, 1.45f * size, 0f), new Vector3(0.7f, 0.45f, 0.8f) * size, dark);
                NoShadow(Prim(PrimitiveType.Sphere, "Armor Glow", plates.transform, new Vector3(0f, 1.1f * size, 0.45f * size), Vector3.one * 0.25f * size, Glow(th.Prefix + "_Glow", th.Glow)));
                shellVisual = plates;
            }
            var tell = NoShadow(Prim(PrimitiveType.Sphere, "Tell: charge (red)", body.Root.transform, new Vector3(0f, 1.1f * size, -0.9f), Vector3.one, Glow("Mudjaw_Tell", new Color(3f, 0.35f, 0.3f)))).transform;
            var brute = Add<BogBrute>(body.Root, so =>
            {
                TestRoomBuilder.SetMobParts(so, body, 0.75f * size);
                Prop(so, "unbeatable").boolValue = false;
                Prop(so, "walkSpeed").floatValue = 2.2f;
                Prop(so, "chargeSpeed").floatValue = 12f;
                Prop(so, "recoverTime").floatValue = 1.2f;
                Ref(so, "tell", tell);
                Prop(so, "knockbackTaken").floatValue = 0.3f;
                Prop(so, "wakeRange").floatValue = 20f;
            });
            ArenaKit.FinishBoss(body.Root);
            return brute;
        }
    }
}
