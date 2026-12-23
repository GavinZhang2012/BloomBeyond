using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BloomBeyond.Data;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    // All game content and balance numbers live here. Existing assets are KEPT (so your Inspector
    // tweaks survive a rebuild); use "Reset Game Data and Rebuild" to regenerate them from this file.
    public static partial class GameSceneBuilder
    {
        private static readonly Dictionary<string, PlantData> plants = new Dictionary<string, PlantData>();
        private static readonly Dictionary<string, PlanetData> planets = new Dictionary<string, PlanetData>();
        private static readonly Dictionary<string, UpgradeData> upgrades = new Dictionary<string, UpgradeData>();
        private static GameDatabase database;

        // Plant list: file id, name, element, shape, light, water, growth seconds, base value, seed price, XP, bonus chance, hybrid?
        private struct PlantSpec
        {
            public string Id, Name, Desc;
            public Element Element; public Shape Shape;
            public LightLevel Light; public WaterLevel Water;
            public float Time; public int Value, Seed, XP; public float Bonus;
            public bool Hybrid, Star;
        }

        private static readonly PlantSpec[] PlantSpecs =
        {
            // ---- Native (base) plants, one per planet ----
            P("GlowMoss", "Glow-Moss", Element.Glow, Shape.Moss, LightLevel.Dim, WaterLevel.Normal, 25, 8, 3, 4, 0.35f, false,
              "A soft, bioluminescent moss from the marshes of Glimmermarsh. Easy to grow and a reliable source of starter credits."),
            P("EmberChili", "Ember-Chili", Element.Ember, Shape.Fruit, LightLevel.Bright, WaterLevel.Dry, 60, 30, 10, 10, 0.2f, false,
              "A fiery fruit from the canyons of Cinder-4. Loves blazing light and dry soil."),
            P("DriftPetal", "Drift-Petal", Element.Mist, Shape.Flower, LightLevel.Normal, WaterLevel.Soaked, 40, 18, 6, 7, 0.25f, false,
              "A weightless bloom from Whisper-Ring that hovers above its stem. Keep it well soaked."),
            P("FrostCap", "Frost-Cap", Element.Frost, Shape.Mushroom, LightLevel.Dim, WaterLevel.Soaked, 50, 24, 8, 8, 0.25f, false,
              "A cold blue mushroom from Frostveil. It hums faintly when the lights are low."),

            // ---- Hybrids (Cross-Breeder only) ----
            P("GlowChili", "Glow-Chili", Element.Glow, Shape.Fruit, LightLevel.Dim, WaterLevel.Dry, 45, 34, 12, 10, 0.2f, true,
              "Chilies that glow like little lanterns. The Glimmer Frogs think they're adorable."),
            P("LumenLily", "Lumen-Lily", Element.Glow, Shape.Flower, LightLevel.Dim, WaterLevel.Soaked, 40, 32, 12, 9, 0.2f, true,
              "A lily whose petals store light by day and release it at night."),
            P("GlowCap", "Glow-Cap", Element.Glow, Shape.Mushroom, LightLevel.Dim, WaterLevel.Normal, 40, 30, 11, 9, 0.2f, true,
              "A cluster of shining toadstools, perfect for reading by."),
            P("EmberMoss", "Ember-Moss", Element.Ember, Shape.Moss, LightLevel.Bright, WaterLevel.Normal, 40, 30, 11, 9, 0.2f, true,
              "Warm, crackling moss that smells like a campfire."),
            P("SteamBlossom", "Steam-Blossom", Element.Ember, Shape.Flower, LightLevel.Bright, WaterLevel.Soaked, 55, 44, 15, 12, 0.2f, true,
              "Fire meets mist: a flower that puffs tiny clouds of warm steam."),
            P("CinderCap", "Cinder-Cap", Element.Ember, Shape.Mushroom, LightLevel.Normal, WaterLevel.Dry, 55, 42, 15, 12, 0.2f, true,
              "A mushroom with a glowing ember heart. The Nomads brew tea from it."),
            P("DewMoss", "Dew-Moss", Element.Mist, Shape.Moss, LightLevel.Normal, WaterLevel.Soaked, 35, 28, 10, 8, 0.2f, true,
              "Moss that's always beaded with cool morning dew."),
            P("CloudBerry", "Cloud-Berry", Element.Mist, Shape.Fruit, LightLevel.Normal, WaterLevel.Normal, 55, 46, 16, 12, 0.2f, true,
              "Juicy berries so light they almost float off the vine."),
            P("PuffSpore", "Puff-Spore", Element.Mist, Shape.Mushroom, LightLevel.Dim, WaterLevel.Normal, 45, 38, 13, 11, 0.2f, true,
              "Soft as a cloud. Poke it and it sighs out a puff of glittering spores."),
            P("RimeMoss", "Rime-Moss", Element.Frost, Shape.Moss, LightLevel.Dim, WaterLevel.Dry, 45, 36, 12, 10, 0.2f, true,
              "Frost-crusted moss that crunches pleasantly underfoot."),
            P("FrostBerry", "Frost-Berry", Element.Frost, Shape.Fruit, LightLevel.Normal, WaterLevel.Dry, 60, 50, 17, 13, 0.2f, true,
              "Icy blue berries that taste like snow and sunlight."),
            P("SnowBell", "Snow-Bell", Element.Frost, Shape.Flower, LightLevel.Bright, WaterLevel.Normal, 60, 52, 18, 13, 0.2f, true,
              "A crystal flower that rings softly in the breeze."),

            // ---- The legendary Star-Seed ----
            new PlantSpec { Id = "StarSeed", Name = "Star-Seed", Element = Element.Glow, Shape = Shape.Flower,
                Light = LightLevel.Normal, Water = WaterLevel.Normal, Time = 120, Hybrid = true, Star = true,
                Desc = "All four elements woven into one seed. It belongs at the heart of the galaxy." },
        };

        private static PlantSpec P(string id, string name, Element e, Shape s, LightLevel l, WaterLevel w,
                                   float time, int value, int seed, int xp, float bonus, bool hybrid, string desc) =>
            new PlantSpec { Id = id, Name = name, Element = e, Shape = s, Light = l, Water = w, Time = time,
                            Value = value, Seed = seed, XP = xp, Bonus = bonus, Hybrid = hybrid, Desc = desc };

        private static void BuildData(Dictionary<string, GameObject> models)
        {
            plants.Clear();
            planets.Clear();
            upgrades.Clear();

            foreach (PlantSpec spec in PlantSpecs)
                plants[spec.Id] = CreatePlant(spec, models.TryGetValue(spec.Id, out GameObject m) ? m : null);

            CreateUpgrades();
            CreatePlanets();
            CreateDatabase();
        }

        private static PlantData CreatePlant(PlantSpec s, GameObject model)
        {
            string path = $"{Root}/Data/Plants/{s.Id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<PlantData>(path);
            bool isNew = data == null;
            if (isNew)
            {
                data = ScriptableObject.CreateInstance<PlantData>();
                AssetDatabase.CreateAsset(data, path);
            }

            // PlantData's fields are private, so editor code edits them the same way the
            // Inspector does: through a SerializedObject.
            SetProps(data, so =>
            {
                if (isNew)
                {
                    so.FindProperty("plantName").stringValue = s.Name;
                    so.FindProperty("description").stringValue = s.Desc;
                    so.FindProperty("element").intValue = (int)s.Element;
                    so.FindProperty("shape").intValue = (int)s.Shape;
                    so.FindProperty("idealLight").intValue = (int)s.Light;
                    so.FindProperty("idealWater").intValue = (int)s.Water;
                    so.FindProperty("growthTime").floatValue = s.Time;
                    so.FindProperty("baseValue").intValue = s.Value;
                    so.FindProperty("seedPrice").intValue = s.Seed;
                    so.FindProperty("harvestXP").intValue = s.XP;
                    so.FindProperty("bonusSeedChance").floatValue = s.Bonus;
                }
                // Breeding flags are always enforced (older assets from the MVP didn't have them).
                so.FindProperty("isHybrid").boolValue = s.Hybrid;
                so.FindProperty("isStarSeed").boolValue = s.Star;
                SerializedProperty modelProp = so.FindProperty("plantModelPrefab");
                if (modelProp.objectReferenceValue == null || isNew) modelProp.objectReferenceValue = model;
            });
            EditorUtility.SetDirty(data);
            return data;
        }

        // ---------------------------------------------------------------------
        // Upgrades
        // ---------------------------------------------------------------------

        private static void CreateUpgrades()
        {
            U("Up_ThrustersMk1", "Thrusters Mk I", UpgradeKind.Thrusters, 80, 2, null, "", "Reach Cinder-4, the volcanic canyon world.");
            U("Up_WingI", "Biodome Wing I", UpgradeKind.BiodomeWing, 120, 2, null, "wing_1", "+3 pots along the left wall.");
            U("Up_Lanterns", "Cozy Lantern Strings", UpgradeKind.Decor, 60, 1, null, "decor_lanterns", "Warm string lights over the main pots.");
            U("Up_StarRug", "Star-Map Rug", UpgradeKind.Decor, 90, 2, null, "decor_rug", "A big soft rug woven with constellations.");
            U("Up_PaintRose", "Hull Paint: Rose Gold", UpgradeKind.HullPaint, 150, 3, null, "", "Repaint the ship's walls a warm rose gold.", new Color(0.72f, 0.45f, 0.42f));
            U("Up_PaintMint", "Hull Paint: Nebula Mint", UpgradeKind.HullPaint, 150, 3, null, "", "Repaint the ship's walls a calm nebula mint.", new Color(0.30f, 0.55f, 0.50f));
            U("Up_Pet", "Alien Pet: Glimmer-Newt", UpgradeKind.Decor, 250, 3, null, "decor_pet", "A tiny glowing newt who naps by the pots.");
            U("Up_ThrustersMk2", "Thrusters Mk II", UpgradeKind.Thrusters, 250, 4, "Up_ThrustersMk1", "", "Reach Whisper-Ring, the floating cloud islands.");
            U("Up_AutoWaterer", "Auto-Waterers", UpgradeKind.AutoWaterer, 300, 4, null, "", "Every pot keeps itself at its plant's ideal water.");
            U("Up_WingII", "Biodome Wing II", UpgradeKind.BiodomeWing, 400, 5, "Up_WingI", "wing_2", "+3 pots along the right wall.");
            U("Up_Fountain", "Mist Fountain", UpgradeKind.Decor, 200, 5, null, "decor_fountain", "A softly glowing fountain for the deck.");
            U("Up_CryoHull", "Cryo-Shielded Hull", UpgradeKind.Thrusters, 600, 6, "Up_ThrustersMk2", "", "Brave the cold of Frostveil, the ice moon.");
            U("Up_SmartLights", "Smart Lights", UpgradeKind.SmartLights, 350, 6, null, "", "Pots switch their lamps to each plant's favorite light.");
        }

        private static void U(string id, string name, UpgradeKind kind, int cost, int level, string prereq, string unlockId, string desc, Color? paint = null)
        {
            string path = $"{Root}/Data/Upgrades/{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UpgradeData>();
                AssetDatabase.CreateAsset(data, path);
                SetProps(data, so =>
                {
                    so.FindProperty("displayName").stringValue = name;
                    so.FindProperty("description").stringValue = desc;
                    so.FindProperty("kind").intValue = (int)kind;
                    so.FindProperty("cost").intValue = cost;
                    so.FindProperty("requiredLevel").intValue = level;
                    so.FindProperty("prerequisite").objectReferenceValue = prereq != null && upgrades.TryGetValue(prereq, out var pre) ? pre : null;
                    so.FindProperty("unlockId").stringValue = unlockId;
                    if (paint.HasValue) so.FindProperty("paintColor").colorValue = paint.Value;
                });
                EditorUtility.SetDirty(data);
            }
            upgrades[id] = data;
        }

        // ---------------------------------------------------------------------
        // Planets & cultures
        // ---------------------------------------------------------------------

        private class PlanetSpec
        {
            public string Id, Name, Desc, Species, SpeciesDesc, Craving, RareSeed, Required;
            public string[] Natives = new string[0];
            public bool CravesElement = true, CravesShape, CravedHybrid, HollowCore;
            public Element CravedElement; public Shape CravedShape;
            public string DecorId, DecorName, PlushId, PlushName;
            public string Festival; public int FestivalEvery = 6, FestivalOffset = 3; public Element FestivalElement;
            public string[] Greetings = new string[0], Hints = new string[0];
            public string ThankYou;
            public BarterOffer[] Barters = new BarterOffer[0];
        }

        private static void CreatePlanets()
        {
            Planet(new PlanetSpec
            {
                Id = "P_Glimmermarsh", Name = "Glimmermarsh", Species = "Glimmer Frogs",
                Desc = "A warm, glowing swamp under a green dusk. Low gravity!",
                SpeciesDesc = "Friendly amphibious merchants who love anything shiny.",
                Natives = new[] { "GlowMoss" }, CravedElement = Element.Ember, Craving = "warm, spicy Ember plants",
                RareSeed = "LumenLily",
                DecorId = "decor_frog_garland", DecorName = "Frog Lantern Garland",
                PlushId = "decor_plush_frog", PlushName = "Glimmer Frog Plushie",
                Festival = "Lantern Night", FestivalEvery = 6, FestivalOffset = 3, FestivalElement = Element.Glow,
                Greetings = new[]
                {
                    "Ribbit! A new face! Got anything shiny? ...Or spicy?",
                    "Oh, it's you again! Welcome back, friend of the marsh!",
                    "Our trusted botanist! Sit, sit, the moss is extra soft today.",
                    "An Honored Guest of Glimmermarsh! The whole pond is talking about you.",
                    "BEST FRIEND! We saved you the shiniest lily pad!",
                },
                Hints = new[]
                {
                    "Glow-Moss plus Ember-Chili? You'll get Ember-Moss or a Glow-Chili. We would LOVE the chili.",
                    "Want a Glow plant shaped like a flower? Splice Glow-Moss with a Drift-Petal.",
                    "Golden plants only come from splicing. The more experienced the gardener, the more often they shine.",
                },
                ThankYou = "We brought every lantern we own! Look how the moss glows for you!",
                Barters = new[]
                {
                    new BarterOffer { id = "gm_spicy", title = "Spicy swap!", anyElement = false, wantElement = Element.Ember, wantQty = 2,
                        rewardType = BarterRewardType.Seeds, rewardPlant = plants["GlowMoss"], rewardQty = 3, requiredLeaf = 1 },
                    new BarterOffer { id = "gm_can", title = "Shiny for shiny: our grandfather's watering can", wantMinMutation = Mutation.Golden, wantQty = 1,
                        rewardType = BarterRewardType.Tool, rewardId = ToolIds.GoldenCan, rewardName = "Golden Watering Can", requiredLeaf = 2, oneTime = true },
                    new BarterOffer { id = "gm_lantern", title = "We'll craft you a swamp lantern", anyElement = false, wantElement = Element.Glow, wantHybrid = true, wantQty = 3,
                        rewardType = BarterRewardType.Decor, rewardId = "decor_frog_lantern", rewardName = "Swamp Lantern", requiredLeaf = 3, oneTime = true },
                },
            });

            Planet(new PlanetSpec
            {
                Id = "P_Cinder4", Name = "Cinder-4", Species = "Cinder Nomads", Required = "Up_ThrustersMk1",
                Desc = "Endless red canyons, lava cracks and a blazing sun.",
                SpeciesDesc = "Rock-shelled, slow-talking wanderers of the great canyons.",
                Natives = new[] { "EmberChili" }, CravedElement = Element.Mist, Craving = "juicy, water-heavy Mist plants",
                RareSeed = "CinderCap",
                DecorId = "decor_tea_set", DecorName = "Canyon Tea Set",
                PlushId = "decor_plush_nomad", PlushName = "Cinder Nomad Plushie",
                Festival = "Ember Tea Ceremony", FestivalEvery = 7, FestivalOffset = 5, FestivalElement = Element.Ember,
                Greetings = new[]
                {
                    "...Hm. A traveler. ...Welcome... to the canyon.",
                    "...You return. ...Good. ...The wind remembers you.",
                    "...Trusted one. ...Sit. ...We will speak of seeds.",
                    "...Honored Guest. ...The tea is already warm. ...For you.",
                    "...Best friend. ...Our shells are warm when you visit.",
                },
                Hints = new[]
                {
                    "...Ember-Chili and Drift-Petal... steam rises... Steam-Blossom... or Cloud-Berry.",
                    "...Snow and fire make strange fruit... Frost-Cap and Ember-Chili... Frost-Berry... or Cinder-Cap.",
                    "...Patience. ...Ideal light AND ideal water... twice the growth.",
                },
                ThankYou = "...We walked the long canyon road to bring tea. ...Sit. ...Drink. ...The moon is warm again.",
                Barters = new[]
                {
                    new BarterOffer { id = "c4_water", title = "...Water for the desert...", anyElement = false, wantElement = Element.Mist, wantQty = 3,
                        rewardType = BarterRewardType.Seeds, rewardPlant = plants["EmberChili"], rewardQty = 2, requiredLeaf = 1 },
                    new BarterOffer { id = "c4_scanner", title = "...An old soil scanner... for a flower of steam...", wantPlant = plants["SteamBlossom"], wantQty = 1,
                        rewardType = BarterRewardType.Tool, rewardId = ToolIds.SoilScanner, rewardName = "Soil Scanner", requiredLeaf = 2, oneTime = true },
                    new BarterOffer { id = "c4_rare", title = "...Rare plants... we pay well...", wantHybrid = true, wantQty = 2,
                        rewardType = BarterRewardType.Credits, rewardQty = 130, requiredLeaf = 3 },
                },
            });

            Planet(new PlanetSpec
            {
                Id = "P_WhisperRing", Name = "Whisper-Ring", Species = "Chime Birds", Required = "Up_ThrustersMk2",
                Desc = "Islands of cloud-stone floating in a pastel sky.",
                SpeciesDesc = "Bird-like artists who speak in musical chimes.",
                Natives = new[] { "DriftPetal" }, CravesElement = false, CravesShape = true, CravedShape = Shape.Flower, CravedHybrid = true,
                Craving = "rare cross-bred flowers", RareSeed = "CloudBerry",
                DecorId = "decor_chime_mobile", DecorName = "Chime Mobile",
                PlushId = "decor_plush_bird", PlushName = "Chime Bird Plushie",
                Festival = "Wind Chime Festival", FestivalEvery = 5, FestivalOffset = 2, FestivalElement = Element.Mist,
                Greetings = new[]
                {
                    "*ting* A visitor! *ting-ting* How unexpected, how lovely!",
                    "*tingaling* The regular botanist! We wrote you a little tune.",
                    "*chime* Trusted friend! Would you like to hear a secret?",
                    "*CHIME* Honored Guest! The islands sing your name!",
                    "*a whole symphony* Best friend! Best friend! Best friend!",
                },
                Hints = new[]
                {
                    "*ting* Lumen-Lily: a Glow element with a flower's shape. Glow-Moss with a Drift-Petal!",
                    "*ting-ting* Snow-Bell rings when Frost meets Flower. Frost-Cap and Drift-Petal!",
                    "*chime* Mist and Mushroom make a Puff-Spore. Soft as a cloud!",
                },
                ThankYou = "We composed a symphony for this day. Listen... every chime is a thank-you.",
                Barters = new[]
                {
                    new BarterOffer { id = "wr_song", title = "A song for a flower", anyShape = false, wantShape = Shape.Flower, wantHybrid = true, wantQty = 1,
                        rewardType = BarterRewardType.Seeds, rewardPlant = plants["DriftPetal"], rewardQty = 3, requiredLeaf = 1 },
                    new BarterOffer { id = "wr_painting", title = "We'll paint you the sky", anyShape = false, wantShape = Shape.Flower, wantQty = 3,
                        rewardType = BarterRewardType.Decor, rewardId = "decor_painting", rewardName = "Cloud Painting", requiredLeaf = 2, oneTime = true },
                    new BarterOffer { id = "wr_brush", title = "Starlight bristles, for something truly prismatic", wantMinMutation = Mutation.Prismatic, wantQty = 1,
                        rewardType = BarterRewardType.Tool, rewardId = ToolIds.PollenBrush, rewardName = "Starlight Pollen Brush", requiredLeaf = 3, oneTime = true },
                },
            });

            Planet(new PlanetSpec
            {
                Id = "P_Frostveil", Name = "Frostveil", Species = "Snow Moths", Required = "Up_CryoHull",
                Desc = "A silent ice moon under a sky full of aurora.",
                SpeciesDesc = "Fluffy, quiet moth-folk who archive the songs of the stars.",
                Natives = new[] { "FrostCap" }, CravedElement = Element.Glow, Craving = "glowing Glow plants for the long night",
                RareSeed = "SnowBell",
                DecorId = "decor_aurora_lamp", DecorName = "Aurora Lamp",
                PlushId = "decor_plush_moth", PlushName = "Snow Moth Plushie",
                Festival = "Aurora Vigil", FestivalEvery = 8, FestivalOffset = 6, FestivalElement = Element.Frost,
                Greetings = new[]
                {
                    "(soft fluttering) ...a warm-blooded visitor. Welcome to the archive.",
                    "(happy fluttering) You came back. We have written you down.",
                    "(curious fluttering) Trusted botanist. The archive holds secrets for you.",
                    "(proud fluttering) Honored Guest. Your name glows in our records.",
                    "(delighted fluttering) Best friend. Your chapter is our favorite.",
                },
                Hints = new[]
                {
                    "Frost-Cap with Ember-Chili gives Frost-Berry, or a Cinder-Cap.",
                    "Rime-Moss forms where Frost meets Moss. Try Frost-Cap with Glow-Moss.",
                    "The archives say the Star-Seed needs every element at once. Four slots. Four elements. Only when every culture trusts you.",
                },
                ThankYou = "We have written this moment into the archive of stars. You will be remembered, gardener.",
                Barters = new[]
                {
                    new BarterOffer { id = "fv_light", title = "Light for the dark", anyElement = false, wantElement = Element.Glow, wantQty = 2,
                        rewardType = BarterRewardType.Seeds, rewardPlant = plants["FrostCap"], rewardQty = 2, requiredLeaf = 1 },
                    new BarterOffer { id = "fv_archive", title = "A golden specimen for the archive", anyElement = false, wantElement = Element.Frost, wantMinMutation = Mutation.Golden, wantQty = 1,
                        rewardType = BarterRewardType.Credits, rewardQty = 250, requiredLeaf = 2 },
                    new BarterOffer { id = "fv_quilt", title = "We'll weave you a moth-silk quilt", anyElement = false, wantElement = Element.Ember, wantHybrid = true, wantQty = 2,
                        rewardType = BarterRewardType.Decor, rewardId = "decor_quilt", rewardName = "Moth-Silk Quilt", requiredLeaf = 3, oneTime = true },
                },
            });

            Planet(new PlanetSpec
            {
                Id = "P_HollowCore", Name = "The Hollow Core", Species = "Solis-Zero", HollowCore = true,
                Desc = "Solis-Zero: a lifeless gray moon at the center of the galaxy, once a garden shared by every culture.",
                SpeciesDesc = "No one lives here... yet.", Craving = "everything (Community Hub pays 1.5x)",
                Festival = "", FestivalEvery = 0,
            });
        }

        private static void Planet(PlanetSpec s)
        {
            string path = $"{Root}/Data/Planets/{s.Id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<PlanetData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PlanetData>();
                AssetDatabase.CreateAsset(data, path);
                SetProps(data, so =>
                {
                    so.FindProperty("planetName").stringValue = s.Name;
                    so.FindProperty("description").stringValue = s.Desc;
                    so.FindProperty("speciesName").stringValue = s.Species;
                    so.FindProperty("speciesDescription").stringValue = s.SpeciesDesc;

                    var natives = new List<Object>();
                    foreach (string id in s.Natives) natives.Add(plants[id]);
                    SetRefs(so, "nativeSeeds", natives);

                    so.FindProperty("cravesElement").boolValue = s.CravesElement;
                    so.FindProperty("cravedElement").intValue = (int)s.CravedElement;
                    so.FindProperty("cravesShape").boolValue = s.CravesShape;
                    so.FindProperty("cravedShape").intValue = (int)s.CravedShape;
                    so.FindProperty("cravedMustBeHybrid").boolValue = s.CravedHybrid;
                    so.FindProperty("cravingDescription").stringValue = s.Craving ?? "";

                    so.FindProperty("rareSeed").objectReferenceValue = s.RareSeed != null ? plants[s.RareSeed] : null;
                    so.FindProperty("exclusiveDecorId").stringValue = s.DecorId ?? "";
                    so.FindProperty("exclusiveDecorName").stringValue = s.DecorName ?? "";
                    so.FindProperty("plushieDecorId").stringValue = s.PlushId ?? "";
                    so.FindProperty("plushieName").stringValue = s.PlushName ?? "";

                    so.FindProperty("festivalName").stringValue = s.Festival ?? "";
                    so.FindProperty("festivalEveryDays").intValue = s.FestivalEvery;
                    so.FindProperty("festivalDayOffset").intValue = s.FestivalOffset;
                    so.FindProperty("festivalElement").intValue = (int)s.FestivalElement;

                    SetStrings(so, "greetings", s.Greetings);
                    SetStrings(so, "breedingHints", s.Hints);
                    so.FindProperty("thankYouLine").stringValue = s.ThankYou ?? "";
                    so.FindProperty("requiredUpgrade").objectReferenceValue = s.Required != null ? upgrades[s.Required] : null;
                    so.FindProperty("isHollowCore").boolValue = s.HollowCore;

                    // boxedValue copies a whole [Serializable] C# object into the asset in one go.
                    SerializedProperty barters = so.FindProperty("barterOffers");
                    barters.arraySize = s.Barters.Length;
                    for (int i = 0; i < s.Barters.Length; i++) barters.GetArrayElementAtIndex(i).boxedValue = s.Barters[i];
                });
                EditorUtility.SetDirty(data);
            }
            planets[s.Id] = data;
        }

        // ---------------------------------------------------------------------
        // Database (always refreshed so it lists everything)
        // ---------------------------------------------------------------------

        private static void CreateDatabase()
        {
            string path = $"{Root}/Data/GameDatabase.asset";
            database = AssetDatabase.LoadAssetAtPath<GameDatabase>(path);
            if (database == null)
            {
                database = ScriptableObject.CreateInstance<GameDatabase>();
                AssetDatabase.CreateAsset(database, path);
            }

            SetProps(database, so =>
            {
                var plantList = new List<Object>();
                foreach (PlantSpec spec in PlantSpecs) plantList.Add(plants[spec.Id]);
                SetRefs(so, "plants", plantList);

                SetRefs(so, "planets", new List<Object>(planets.Values));
                SetRefs(so, "upgrades", new List<Object>(upgrades.Values));
                so.FindProperty("starterSeed").objectReferenceValue = plants["GlowMoss"];
                so.FindProperty("starSeed").objectReferenceValue = plants["StarSeed"];
            });
            EditorUtility.SetDirty(database);
        }
    }
}
