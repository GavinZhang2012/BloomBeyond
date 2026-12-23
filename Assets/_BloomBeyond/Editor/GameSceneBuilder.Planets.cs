using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Trading;
using BloomBeyond.World;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    // Each planet is an area far away from the others in the same scene (1000 m apart).
    // Standard layout around the planet's origin:
    //   landing pad + Return Beacon at z = -11 (you arrive at z = -12, facing +Z)
    //   market:  Merchant (-5, 0)   Seed Stall (-1.8, 1.8)   Request Board (1.8, 1.8)   Barter (5, 0)
    //   elder at (0, 6), festival decorations around the market, theme scenery further out.
    public static partial class GameSceneBuilder
    {
        private class Site
        {
            public Transform Root;
            public PlanetData Planet;
            public Location Location;
        }

        private struct LocationSpec
        {
            public string PlanetId, LocationId, Name, Arrival;
            public float Gravity, SunLux, RespawnDepth;
            public Color SunColor;
            public Vector3 SunEuler;
        }

        private static Site BeginPlanet(Vector3 origin, LocationSpec spec)
        {
            PlanetData planet = planets[spec.PlanetId];
            var root = new GameObject($"PLANET: {spec.Name}").transform;
            root.position = origin;

            var spawn = Empty("Spawn", root, new Vector3(0f, 0.1f, -12.5f));
            Location loc = AddComponent<Location>(root.gameObject, so =>
            {
                so.FindProperty("locationId").stringValue = spec.LocationId;
                so.FindProperty("displayName").stringValue = spec.Name;
                so.FindProperty("planet").objectReferenceValue = planet;
                so.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
                so.FindProperty("arrivalText").stringValue = spec.Arrival;
                so.FindProperty("gravityScale").floatValue = spec.Gravity;
                so.FindProperty("sunColor").colorValue = spec.SunColor;
                so.FindProperty("sunLux").floatValue = spec.SunLux;
                so.FindProperty("sunEuler").vector3Value = spec.SunEuler;
                so.FindProperty("respawnDepth").floatValue = spec.RespawnDepth;
            });

            // Landing pad + Return Beacon.
            Material metal = Mat("BrushedMetal", Color.gray);
            NoShadow(Prim(PrimitiveType.Cylinder, "Landing Pad", root, new Vector3(0f, 0.03f, -11.5f), new Vector3(4.5f, 0.03f, 4.5f), Mat("DarkMetal", Color.gray)));
            NoShadow(Prim(PrimitiveType.Cylinder, "Pad Ring", root, new Vector3(0f, 0.065f, -11.5f), new Vector3(4.2f, 0.005f, 4.2f), Glow("PadRing", new Color(0.4f, 1.4f, 1.8f))));
            var beacon = Empty("Return Beacon", root, new Vector3(2.8f, 0f, -11f));
            AddBox(beacon, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 1.6f, 0.6f));
            Prim(PrimitiveType.Cylinder, "Pillar", beacon.transform, new Vector3(0f, 0.7f, 0f), new Vector3(0.25f, 0.7f, 0.25f), metal);
            NoShadow(Prim(PrimitiveType.Sphere, "Light", beacon.transform, new Vector3(0f, 1.55f, 0f), Vector3.one * 0.3f, Glow("BeaconGlow", new Color(0.4f, 1.8f, 2.4f))));
            CreateLight("BeaconLight", beacon.transform, new Vector3(0f, 1.6f, 0f), LightType.Point, new Color(0.5f, 0.9f, 1f), 500f, 1f, 5f);
            beacon.AddComponent<ReturnBeacon>();
            AddWorldLabel(beacon.transform, new Vector3(0f, 2.1f, 0f), "RETURN BEACON (back to ship)", new Color(0.6f, 0.95f, 1f));

            return new Site { Root = root, Planet = planet, Location = loc };
        }

        // =====================================================================
        // Market (shared by every planet)
        // =====================================================================

        private static void BuildMarket(Site s, Species species, Material counter, Material awning)
        {
            Transform market = Empty("Market", s.Root, Vector3.zero).transform;
            string sp = s.Planet.SpeciesName;

            var merchant = Stall("Merchant", market, new Vector3(-5f, 0f, 0f), counter, awning, species);
            AddComponent<AlienMerchant>(merchant, so =>
            {
                so.FindProperty("planet").objectReferenceValue = s.Planet;
                so.FindProperty("merchantName").stringValue = $"{sp} merchant";
            });
            AddWorldLabel(merchant.transform, new Vector3(0f, 2.7f, 0f), "MERCHANT (sells your harvest)", new Color(1f, 0.85f, 0.4f));

            var seeds = Stall("Seed Stall", market, new Vector3(-1.8f, 0f, 1.8f), counter, awning, species);
            AddComponent<AlienSeedStall>(seeds, so => so.FindProperty("planet").objectReferenceValue = s.Planet);
            AddWorldLabel(seeds.transform, new Vector3(0f, 2.7f, 0f), "SEED STALL (scroll to browse)", new Color(0.5f, 1f, 0.8f));
            for (int i = 0; i < s.Planet.NativeSeeds.Count; i++)
                PlacePlant(s.Planet.NativeSeeds[i].Id, seeds.transform, new Vector3(-0.45f + i * 0.45f, 0.92f, -0.1f), 0.7f);

            var board = Empty("Request Board", market, new Vector3(1.8f, 0f, 1.8f));
            AddBox(board, new Vector3(0f, 1.1f, 0f), new Vector3(1.6f, 2.2f, 0.3f));
            Material wood = Mat("Wood", Color.gray);
            for (int x = -1; x <= 1; x += 2)
                Prim(PrimitiveType.Cube, "Post", board.transform, new Vector3(0.7f * x, 1f, 0f), new Vector3(0.1f, 2f, 0.1f), wood);
            Prim(PrimitiveType.Cube, "Board", board.transform, new Vector3(0f, 1.4f, 0f), new Vector3(1.5f, 1f, 0.06f), wood);
            Material paper = Mat("RequestPaper", new Color(0.95f, 0.92f, 0.8f), 0f, 0.1f, new Color(0.25f, 0.24f, 0.18f));
            Prim(PrimitiveType.Cube, "Note", board.transform, new Vector3(-0.3f, 1.5f, -0.04f), new Vector3(0.4f, 0.5f, 0.01f), paper);
            Prim(PrimitiveType.Cube, "Note", board.transform, new Vector3(0.3f, 1.3f, -0.04f), new Vector3(0.35f, 0.4f, 0.01f), paper);
            AddComponent<RequestBoard>(board, so => so.FindProperty("planet").objectReferenceValue = s.Planet);
            AddWorldLabel(board.transform, new Vector3(0f, 2.4f, 0f), "REQUEST BOARD (pays 3x)", new Color(1f, 0.9f, 0.6f));

            var barter = Stall("Barter Basket", market, new Vector3(5f, 0f, 0f), counter, awning, species);
            Prim(PrimitiveType.Cylinder, "Basket", barter.transform, new Vector3(0.4f, 1.05f, -0.05f), new Vector3(0.45f, 0.14f, 0.45f), Mat("Wicker", new Color(0.7f, 0.55f, 0.32f), 0f, 0.2f));
            AddComponent<BarterStall>(barter, so => so.FindProperty("planet").objectReferenceValue = s.Planet);
            AddWorldLabel(barter.transform, new Vector3(0f, 2.7f, 0f), "BARTER BASKET (scroll for deals)", new Color(1f, 0.7f, 0.9f));

            // The elder stands on a little platform behind the market.
            Prim(PrimitiveType.Cylinder, "Elder Platform", market, new Vector3(0f, 0.1f, 6.5f), new Vector3(2.2f, 0.1f, 2.2f), Mat("Stone", new Color(0.55f, 0.55f, 0.6f), 0f, 0.3f));
            GameObject elder = BuildAlien(species, market, new Vector3(0f, 0.2f, 6.5f), 180f, 1.4f, "Elder");
            AddBox(elder, new Vector3(0f, 0.65f, 0f), new Vector3(1f, 1.4f, 1f));
            AddComponent<AlienElder>(elder, so => so.FindProperty("planet").objectReferenceValue = s.Planet);
            AddWorldLabel(elder.transform, new Vector3(0f, 1.9f, 0f), $"{sp.ToUpperInvariant()} ELDER (talk)", new Color(0.85f, 0.78f, 1f));

            // A few locals milling about.
            BuildAlien(species, market, new Vector3(-8f, 0f, 4f), 140f, 0.9f, "Local");
            BuildAlien(species, market, new Vector3(7.5f, 0f, 5f), 220f, 1.05f, "Local");
            BuildAlien(species, market, new Vector3(-3.5f, 0f, -6f), 30f, 0.8f, "Local (kid)");
        }

        /// <summary>A market stall facing -Z (towards the landing pad) with an alien behind the counter.</summary>
        private static GameObject Stall(string name, Transform parent, Vector3 pos, Material counter, Material awning, Species species)
        {
            var root = Empty(name, parent, pos);
            AddBox(root, new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 1.05f, 0.75f));
            Prim(PrimitiveType.Cube, "Counter", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.6f), counter);
            Material post = Mat("Wood", Color.gray);
            for (int x = -1; x <= 1; x += 2)
                Prim(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0.85f * x, 1.15f, 0.65f), new Vector3(0.06f, 1.15f, 0.06f), post);
            Rot(Prim(PrimitiveType.Cube, "Awning", root.transform, new Vector3(0f, 2.3f, 0.35f), new Vector3(2f, 0.06f, 1.5f), awning), -10f, 0f, 0f);
            BuildAlien(species, root.transform, new Vector3(0f, 0f, 0.9f), 180f, 1f, "Shopkeeper");
            return root;
        }

        private static void FestivalRoot(Site s, Action<Transform> build)
        {
            var holder = Empty("Festival", s.Root, Vector3.zero);
            var decorations = Empty($"Decorations ({s.Planet.FestivalName})", holder.transform, Vector3.zero);
            build(decorations.transform);
            decorations.SetActive(false);
            AddComponent<FestivalDecor>(holder, so =>
            {
                so.FindProperty("planet").objectReferenceValue = s.Planet;
                so.FindProperty("decorations").objectReferenceValue = decorations;
            });
            AddWorldLabel(decorations.transform, new Vector3(0f, 3.5f, -3f), $"{s.Planet.FestivalName.ToUpperInvariant()} TODAY!", new Color(1f, 0.85f, 0.4f), 20f);
        }

        /// <summary>Keep scenery out of the market and landing area.</summary>
        private static bool InMarket(Vector3 p) => Mathf.Abs(p.x) < 11f && p.z > -16f && p.z < 10f;

        private static Vector3 SceneryPoint(System.Random rng, float min, float max)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = RingPoint(rng, min, max);
                if (!InMarket(p)) return p;
            }
            return RingPoint(rng, Mathf.Max(min, 18f), max);
        }

        /// <summary>A cylinder you can stand on. (Unity gives primitive cylinders a capsule collider, which is wrong for floors.)</summary>
        private static GameObject SolidCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = Prim(PrimitiveType.Cylinder, name, parent, pos, scale, mat);
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go;
        }

        // =====================================================================
        // Glimmermarsh: glowing swamp, low gravity, Glimmer Frogs
        // =====================================================================

        private static Location BuildGlimmermarsh(Vector3 origin)
        {
            Site s = BeginPlanet(origin, new LocationSpec
            {
                PlanetId = "P_Glimmermarsh", LocationId = "glimmermarsh", Name = "Glimmermarsh",
                Arrival = "Warm, damp air and everything glows softly. Gravity is low here: try jumping!",
                Gravity = 0.55f, SunLux = 600f, SunColor = new Color(0.75f, 1f, 0.85f), SunEuler = new Vector3(25f, 40f, 0f), RespawnDepth = 30f,
            });
            var rng = new System.Random(101);
            Transform scenery = Empty("Scenery", s.Root, Vector3.zero).transform;

            Prim(PrimitiveType.Cube, "Ground", scenery, new Vector3(0f, -0.5f, 0f), new Vector3(150f, 1f, 150f), Mat("SwampGround", new Color(0.10f, 0.17f, 0.10f), 0f, 0.35f), true);
            Material water = Mat("GlowWater", new Color(0.05f, 0.25f, 0.22f), 0f, 0.95f, new Color(0.05f, 0.6f, 0.45f));
            Material lily = Mat("LilyPad", new Color(0.2f, 0.5f, 0.2f), 0f, 0.4f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = SceneryPoint(rng, 15f, 55f);
                float r = Rand(rng, 3f, 8f);
                NoShadow(Prim(PrimitiveType.Cylinder, "Glow Pool", scenery, p + Vector3.up * 0.01f, new Vector3(r, 0.01f, r * Rand(rng, 0.6f, 1f)), water));
                for (int l = 0; l < 4; l++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "Lily Pad", scenery, p + new Vector3(Rand(rng, -r, r) * 0.35f, 0.03f, Rand(rng, -r, r) * 0.35f), new Vector3(0.7f, 0.01f, 0.7f), lily));
            }

            Material stalk = Mat("Plant_MushroomStalk", Color.white);
            Material cap = Mat("GiantCapTeal", new Color(0.2f, 0.7f, 0.6f), 0f, 0.4f, new Color(0.1f, 0.9f, 0.7f));
            Material capPink = Mat("GiantCapPink", new Color(0.7f, 0.3f, 0.6f), 0f, 0.4f, new Color(0.7f, 0.2f, 0.6f));
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = SceneryPoint(rng, 13f, 50f);
                float hgt = Rand(rng, 2f, 6f), r = Rand(rng, 0.3f, 0.7f);
                Prim(PrimitiveType.Cylinder, "Giant Mushroom", scenery, p + Vector3.up * hgt / 2f, new Vector3(r, hgt / 2f, r), stalk, true);
                Prim(PrimitiveType.Sphere, "Cap", scenery, p + Vector3.up * hgt, new Vector3(r * 6f, r * 2f, r * 6f), i % 3 == 0 ? capPink : cap);
                if (i % 4 == 0) CreateLight("Mushroom Glow", scenery, p + Vector3.up * (hgt - 0.5f), LightType.Point, new Color(0.4f, 1f, 0.8f), 900f, 1f, 10f);
            }

            Material reed = Mat("Reed", new Color(0.15f, 0.3f, 0.12f), 0f, 0.3f);
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = SceneryPoint(rng, 11f, 60f);
                for (int k = 0; k < 3; k++)
                    NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Reed", scenery, p + new Vector3(k * 0.15f, 0.6f, k * 0.1f), new Vector3(0.04f, 0.6f + k * 0.15f, 0.04f), reed), Rand(rng, -8f, 8f), 0f, Rand(rng, -8f, 8f)));
            }
            for (int i = 0; i < 24; i++) PlacePlant(i % 3 == 0 ? "GlowCap" : "GlowMoss", scenery, SceneryPoint(rng, 11f, 45f), Rand(rng, 2f, 4.5f));
            for (int i = 0; i < 4; i++) BuildSparkles(scenery, SceneryPoint(rng, 12f, 30f) + Vector3.up * 1.2f, 3f, 12f, true).gameObject.name = "Fireflies";

            BuildMarket(s, Species.Frog, Mat("Wood", Color.gray), Mat("AwningMoss", new Color(0.3f, 0.6f, 0.35f), 0f, 0.3f));

            FestivalRoot(s, t =>
            {
                Material lantern = Mat("WarmLanternGlow", Color.white);
                Material post = Mat("Wood", Color.gray);
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 20f * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 10f, 0f, Mathf.Sin(a) * 10f + 1f);
                    Prim(PrimitiveType.Cylinder, "Lantern Post", t, p + Vector3.up * 0.9f, new Vector3(0.06f, 0.9f, 0.06f), post);
                    var bob = NoShadow(Prim(PrimitiveType.Sphere, "Paper Lantern", t, p + Vector3.up * 2f, new Vector3(0.35f, 0.45f, 0.35f), lantern));
                    bob.AddComponent<FloatBob>();
                }
                CreateLight("Festival Light", t, new Vector3(-5f, 3f, 3f), LightType.Point, new Color(1f, 0.75f, 0.45f), 2500f, 1f, 16f);
                CreateLight("Festival Light", t, new Vector3(5f, 3f, 3f), LightType.Point, new Color(1f, 0.75f, 0.45f), 2500f, 1f, 16f);
            });

            VolumeFor(s.Root, "Glimmermarsh", new SkySettings
            {
                Top = new Color(0.10f, 0.25f, 0.22f), Middle = new Color(0.20f, 0.38f, 0.30f), Bottom = new Color(0.04f, 0.09f, 0.07f),
                SkyExposure = 6.3f, ExposureMin = 3f, ExposureMax = 11f, Compensation = 0.3f, Bloom = 0.45f, Saturation = 15f, FogDistance = 70f,
            }, new Vector3(0f, 20f, 0f), new Vector3(200f, 120f, 200f));
            return s.Location;
        }

        // =====================================================================
        // Cinder-4: red canyons, lava cracks, Cinder Nomads
        // =====================================================================

        private static Location BuildCinder(Vector3 origin)
        {
            Site s = BeginPlanet(origin, new LocationSpec
            {
                PlanetId = "P_Cinder4", LocationId = "cinder4", Name = "Cinder-4",
                Arrival = "Heat shimmers over endless red canyons. The Nomads are in no hurry, and neither should you be.",
                Gravity = 1f, SunLux = 8000f, SunColor = new Color(1f, 0.8f, 0.6f), SunEuler = new Vector3(35f, -60f, 0f), RespawnDepth = 30f,
            });
            var rng = new System.Random(202);
            Transform scenery = Empty("Scenery", s.Root, Vector3.zero).transform;

            Prim(PrimitiveType.Cube, "Ground", scenery, new Vector3(0f, -0.5f, 0f), new Vector3(150f, 1f, 150f), Mat("CanyonGround", new Color(0.48f, 0.22f, 0.12f), 0f, 0.2f), true);
            Material rock = Mat("CanyonRock", new Color(0.40f, 0.18f, 0.10f), 0f, 0.15f);
            Material rockDark = Mat("CanyonRockDark", new Color(0.28f, 0.13f, 0.08f), 0f, 0.15f);
            for (int i = 0; i < 28; i++)
            {
                float a = i * (360f / 28f) * Mathf.Deg2Rad;
                float r = Rand(rng, 48f, 62f), hgt = Rand(rng, 12f, 30f);
                Rot(Prim(PrimitiveType.Cube, "Canyon Wall", scenery, new Vector3(Mathf.Cos(a) * r, hgt / 2f - 1f, Mathf.Sin(a) * r),
                    new Vector3(Rand(rng, 9f, 16f), hgt, Rand(rng, 6f, 10f)), i % 2 == 0 ? rock : rockDark, true), 0f, Rand(rng, 0f, 360f), 0f);
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 p = SceneryPoint(rng, 14f, 40f);
                float hgt = Rand(rng, 3f, 10f);
                Prim(i % 2 == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube, "Rock Pillar", scenery, p + Vector3.up * hgt / 2f,
                     new Vector3(Rand(rng, 1.2f, 3f), i % 2 == 0 ? hgt / 2f : hgt, Rand(rng, 1.2f, 3f)), rockDark, true);
            }
            Material lava = Glow("LavaCrack", new Color(3f, 0.8f, 0.1f));
            for (int i = 0; i < 20; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Lava Crack", scenery, SceneryPoint(rng, 12f, 42f) + Vector3.up * 0.01f,
                    new Vector3(Rand(rng, 0.2f, 0.45f), 0.02f, Rand(rng, 4f, 12f)), lava), 0f, Rand(rng, 0f, 180f), 0f));
            for (int i = 0; i < 16; i++) PlacePlant(i % 3 == 0 ? "CinderCap" : "EmberChili", scenery, SceneryPoint(rng, 11f, 40f), Rand(rng, 2.5f, 4.5f));

            Material tent = Mat("NomadTent", new Color(0.8f, 0.55f, 0.35f), 0f, 0.2f);
            Vector3[] tents = { new Vector3(-13f, 0f, 8f), new Vector3(13f, 0f, 9f), new Vector3(-15f, 0f, -4f), new Vector3(15f, 0f, -3f) };
            foreach (Vector3 p in tents)
            {
                Prim(PrimitiveType.Cylinder, "Tent", scenery, p + Vector3.up * 0.8f, new Vector3(3f, 0.8f, 3f), tent, true);
                Prim(PrimitiveType.Sphere, "Tent Roof", scenery, p + Vector3.up * 1.6f, new Vector3(3.2f, 1.6f, 3.2f), Mat("AwningRust", new Color(0.75f, 0.32f, 0.18f), 0f, 0.3f));
            }

            BuildMarket(s, Species.Nomad, Mat("Stone", Color.gray), Mat("AwningRust", Color.gray));

            FestivalRoot(s, t =>
            {
                Material brazier = Mat("DarkMetal", Color.gray);
                Material ember = Glow("BrazierFire", new Color(3.5f, 1.2f, 0.2f));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 9f, 0f, Mathf.Sin(a) * 9f + 1f);
                    Prim(PrimitiveType.Cylinder, "Brazier", t, p + Vector3.up * 0.5f, new Vector3(0.6f, 0.5f, 0.6f), brazier);
                    NoShadow(Prim(PrimitiveType.Sphere, "Embers", t, p + Vector3.up * 1.05f, new Vector3(0.55f, 0.25f, 0.55f), ember));
                    if (i % 2 == 0) CreateLight("Brazier Light", t, p + Vector3.up * 1.4f, LightType.Point, new Color(1f, 0.55f, 0.2f), 1500f, 1f, 8f);
                }
                Material clay = Mat("CanyonClay", new Color(0.75f, 0.42f, 0.25f), 0f, 0.5f);
                Prim(PrimitiveType.Sphere, "Giant Kettle", t, new Vector3(0f, 1.2f, 11f), new Vector3(2.4f, 2f, 2.4f), clay);
                Rot(Prim(PrimitiveType.Capsule, "Spout", t, new Vector3(1.5f, 1.5f, 11f), new Vector3(0.4f, 0.8f, 0.4f), clay), 0f, 0f, -55f);
            });

            VolumeFor(s.Root, "Cinder4", new SkySettings
            {
                Top = new Color(0.40f, 0.28f, 0.42f), Middle = new Color(0.95f, 0.58f, 0.34f), Bottom = new Color(0.55f, 0.30f, 0.18f),
                SkyExposure = 10f, ExposureMin = 7f, ExposureMax = 15f, Compensation = 0f, Bloom = 0.3f, Saturation = 10f,
            }, new Vector3(0f, 20f, 0f), new Vector3(200f, 120f, 200f));
            return s.Location;
        }

        // =====================================================================
        // Whisper-Ring: floating cloud islands, Chime Birds
        // =====================================================================

        private static Location BuildWhisperRing(Vector3 origin)
        {
            Site s = BeginPlanet(origin, new LocationSpec
            {
                PlanetId = "P_WhisperRing", LocationId = "whisperring", Name = "Whisper-Ring",
                Arrival = "Islands of soft cloud-stone drift in an endless sky. Careful near the edges (the wind always brings you back).",
                Gravity = 0.75f, SunLux = 6000f, SunColor = new Color(1f, 0.96f, 0.92f), SunEuler = new Vector3(55f, 20f, 0f), RespawnDepth = 15f,
            });
            var rng = new System.Random(303);
            Transform scenery = Empty("Scenery", s.Root, Vector3.zero).transform;

            Material cloudStone = Mat("CloudStone", new Color(0.95f, 0.9f, 0.95f), 0f, 0.2f);
            Material cloud = Mat("Cloud", Color.white, 0f, 0.05f, new Color(0.25f, 0.25f, 0.3f));
            SolidCylinder("Main Island", scenery, new Vector3(0f, -1.5f, -1f), new Vector3(32f, 1.5f, 32f), cloudStone);
            NoShadow(Prim(PrimitiveType.Sphere, "Island Underside", scenery, new Vector3(0f, -4.5f, -1f), new Vector3(30f, 8f, 30f), cloudStone));

            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f * Mathf.Deg2Rad;
                float r = Rand(rng, 26f, 48f), size = Rand(rng, 5f, 12f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Rand(rng, -8f, 9f), Mathf.Sin(a) * r);
                SolidCylinder("Small Island", scenery, p, new Vector3(size, 0.8f, size), cloudStone);
                NoShadow(Prim(PrimitiveType.Sphere, "Underside", scenery, p + Vector3.down * 1.8f, new Vector3(size * 0.9f, 4f, size * 0.9f), cloudStone));
                PlacePlant(i % 2 == 0 ? "DriftPetal" : "DewMoss", scenery, p + Vector3.up * 0.8f, Rand(rng, 3f, 5f));
            }
            for (int i = 0; i < 45; i++)
            {
                Vector3 p = RingPoint(rng, 8f, 80f) + Vector3.up * Rand(rng, -25f, -6f);
                if (i % 3 == 0) p.y = Rand(rng, 15f, 35f);
                for (int k = 0; k < 4; k++)
                    NoShadow(Prim(PrimitiveType.Sphere, "Cloud Puff", scenery, p + new Vector3(k * 2.2f, Rand(rng, -0.5f, 0.8f), Rand(rng, -1f, 1f)), Vector3.one * Rand(rng, 3f, 6f), cloud));
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = SceneryPoint(rng, 9f, 13.5f);
                PlacePlant(i % 3 == 0 ? "CloudBerry" : "DriftPetal", scenery, p, Rand(rng, 2.5f, 4f));
            }

            // Wind-chime arches around the island edge.
            Material gold = Mat("Alien_Gold", Color.yellow);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                var arch = Empty("Chime Arch", scenery, new Vector3(Mathf.Cos(a) * 12f, 0f, Mathf.Sin(a) * 12f - 1f), -i * 90f - 45f);
                for (int x = -1; x <= 1; x += 2)
                    Prim(PrimitiveType.Cylinder, "Post", arch.transform, new Vector3(1.2f * x, 1.4f, 0f), new Vector3(0.1f, 1.4f, 0.1f), cloudStone, true);
                Prim(PrimitiveType.Cube, "Beam", arch.transform, new Vector3(0f, 2.85f, 0f), new Vector3(2.7f, 0.15f, 0.15f), cloudStone);
                for (int c = 0; c < 5; c++)
                    Prim(PrimitiveType.Cylinder, "Chime", arch.transform, new Vector3(-0.8f + c * 0.4f, 2.4f - c % 2 * 0.15f, 0f), new Vector3(0.04f, 0.3f + c % 3 * 0.08f, 0.04f), gold);
            }
            Material petal = Mat("SkyPetal", new Color(1f, 0.75f, 0.85f), 0f, 0.4f, new Color(0.4f, 0.2f, 0.3f));
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = RingPoint(rng, 18f, 50f) + Vector3.up * Rand(rng, 4f, 18f);
                var giant = NoShadow(Rot(Prim(PrimitiveType.Sphere, "Drifting Petal", scenery, p, new Vector3(Rand(rng, 3f, 6f), 0.2f, Rand(rng, 1.5f, 3f)), petal), Rand(rng, -20f, 20f), Rand(rng, 0f, 360f), Rand(rng, -20f, 20f)));
                AddComponent<FloatBob>(giant, so => { so.FindProperty("height").floatValue = 0.8f; so.FindProperty("speed").floatValue = 0.4f; so.FindProperty("spinDegreesPerSecond").floatValue = 4f; });
            }

            BuildMarket(s, Species.Bird, cloudStone, Mat("AwningSky", new Color(0.6f, 0.78f, 1f), 0f, 0.3f));

            FestivalRoot(s, t =>
            {
                Material[] ribbons = { Glow("RibbonPink", new Color(2.4f, 1f, 1.6f)), Glow("RibbonBlue", new Color(0.8f, 1.4f, 2.6f)), Glow("RibbonGold", new Color(2.6f, 2f, 0.6f)) };
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 36f * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 9f, 0f, Mathf.Sin(a) * 9f + 1f);
                    Prim(PrimitiveType.Cylinder, "Ribbon Pole", t, p + Vector3.up * 1.5f, new Vector3(0.06f, 1.5f, 0.06f), cloudStone);
                    for (int r = 0; r < 3; r++)
                        NoShadow(Rot(Prim(PrimitiveType.Cube, "Ribbon", t, p + new Vector3(0.3f, 2.7f - r * 0.3f, 0f), new Vector3(0.6f, 0.05f, 0.02f), ribbons[(i + r) % 3]), 0f, 0f, -20f - r * 10f));
                    var orb = NoShadow(Prim(PrimitiveType.Sphere, "Light Orb", t, p + Vector3.up * 3.3f, Vector3.one * 0.25f, ribbons[i % 3]));
                    orb.AddComponent<FloatBob>();
                }
            });

            VolumeFor(s.Root, "WhisperRing", new SkySettings
            {
                Top = new Color(0.35f, 0.55f, 0.95f), Middle = new Color(0.88f, 0.78f, 0.96f), Bottom = new Color(1f, 0.88f, 0.92f),
                SkyExposure = 9.6f, ExposureMin = 7f, ExposureMax = 15f, Compensation = 0f, Bloom = 0.4f, Saturation = 5f, FogDistance = 300f,
            }, new Vector3(0f, 0f, 0f), new Vector3(220f, 160f, 220f));
            return s.Location;
        }

        // =====================================================================
        // Frostveil: ice moon, aurora sky, Snow Moths
        // =====================================================================

        private static Location BuildFrostveil(Vector3 origin)
        {
            Site s = BeginPlanet(origin, new LocationSpec
            {
                PlanetId = "P_Frostveil", LocationId = "frostveil", Name = "Frostveil",
                Arrival = "Silent snow, a sky full of aurora, and the soft hum of the Snow Moths' archive.",
                Gravity = 0.85f, SunLux = 300f, SunColor = new Color(0.6f, 0.75f, 1f), SunEuler = new Vector3(20f, 120f, 0f), RespawnDepth = 30f,
            });
            var rng = new System.Random(404);
            Transform scenery = Empty("Scenery", s.Root, Vector3.zero).transform;

            Prim(PrimitiveType.Cube, "Ground", scenery, new Vector3(0f, -0.5f, 0f), new Vector3(150f, 1f, 150f), Mat("SnowGround", new Color(0.78f, 0.86f, 0.95f), 0f, 0.6f), true);
            NoShadow(Prim(PrimitiveType.Cylinder, "Frozen Lake", scenery, new Vector3(24f, 0.015f, 20f), new Vector3(24f, 0.01f, 18f), Mat("FrozenLake", new Color(0.15f, 0.25f, 0.4f), 0f, 0.98f)));

            Material ice = Clear("Ice", new Color(0.6f, 0.85f, 1f, 0.55f), 0.95f, new Color(0.05f, 0.18f, 0.35f));
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = SceneryPoint(rng, 13f, 50f);
                int count = rng.Next(2, 5);
                for (int k = 0; k < count; k++)
                {
                    float hgt = Rand(rng, 1.5f, 7f);
                    var crystal = Rot(Prim(PrimitiveType.Cube, "Ice Crystal", scenery, p + new Vector3(k * 0.7f, hgt / 2f - 0.3f, k * 0.4f),
                        new Vector3(Rand(rng, 0.5f, 1.2f), hgt, Rand(rng, 0.5f, 1.2f)), ice, hgt > 4f), Rand(rng, -15f, 15f), Rand(rng, 0f, 90f), Rand(rng, -15f, 15f));
                    if (hgt <= 4f) NoShadow(crystal);
                }
            }
            Material snow = Mat("Snow", new Color(0.92f, 0.95f, 1f), 0f, 0.3f);
            for (int i = 0; i < 26; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Snow Mound", scenery, SceneryPoint(rng, 11f, 55f), new Vector3(Rand(rng, 2f, 6f), Rand(rng, 0.6f, 1.6f), Rand(rng, 2f, 6f)), snow));
            Material frostLamp = Glow("FrostLantern", new Color(0.6f, 1.6f, 3f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 14f, 0f, Mathf.Sin(a) * 14f);
                Prim(PrimitiveType.Cylinder, "Lantern Post", scenery, p + Vector3.up * 1f, new Vector3(0.07f, 1f, 0.07f), Mat("BrushedMetal", Color.gray));
                NoShadow(Prim(PrimitiveType.Sphere, "Frost Lantern", scenery, p + Vector3.up * 2.1f, Vector3.one * 0.35f, frostLamp));
                if (i % 2 == 0) CreateLight("Frost Light", scenery, p + Vector3.up * 2.1f, LightType.Point, new Color(0.6f, 0.8f, 1f), 600f, 1f, 9f);
            }
            for (int i = 0; i < 6; i++)
            {
                Material aurora = Glow($"Aurora{i % 3}", i % 3 == 0 ? new Color(0.3f, 2.2f, 1.2f) : i % 3 == 1 ? new Color(1.2f, 0.6f, 2.4f) : new Color(0.4f, 1.6f, 2.2f));
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Aurora Ribbon", scenery, new Vector3(Rand(rng, -60f, 60f), Rand(rng, 55f, 80f), Rand(rng, 50f, 90f)),
                    new Vector3(Rand(rng, 40f, 70f), Rand(rng, 6f, 12f), 0.3f), aurora), Rand(rng, -10f, 10f), Rand(rng, -30f, 30f), Rand(rng, -8f, 8f)));
            }
            // The moths' archive tower.
            var tower = Empty("Archive Tower", scenery, new Vector3(-22f, 0f, 16f));
            Prim(PrimitiveType.Cylinder, "Tower", tower.transform, new Vector3(0f, 6f, 0f), new Vector3(6f, 6f, 6f), Mat("ArchiveStone", new Color(0.7f, 0.72f, 0.82f), 0f, 0.3f), true);
            Prim(PrimitiveType.Sphere, "Dome", tower.transform, new Vector3(0f, 12f, 0f), new Vector3(6.4f, 4f, 6.4f), snow);
            Material window = Glow("ArchiveWindow", new Color(2.6f, 2f, 1f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                NoShadow(Prim(PrimitiveType.Cube, "Window", tower.transform, new Vector3(Mathf.Cos(a) * 3.02f, 4f + (i % 2) * 4f, Mathf.Sin(a) * 3.02f), new Vector3(0.6f, 1.2f, 0.6f), window));
            }
            for (int i = 0; i < 16; i++) PlacePlant(i % 3 == 0 ? "RimeMoss" : "FrostCap", scenery, SceneryPoint(rng, 11f, 45f), Rand(rng, 2.5f, 4.5f));

            BuildMarket(s, Species.Moth, Mat("PaleWood", new Color(0.75f, 0.72f, 0.7f), 0f, 0.3f), Mat("AwningLavender", new Color(0.65f, 0.6f, 0.9f), 0f, 0.3f));

            FestivalRoot(s, t =>
            {
                Material wax = Mat("CandleWax", new Color(0.95f, 0.92f, 0.85f), 0f, 0.3f);
                Material flame = Glow("CandleFlame", new Color(3f, 2f, 0.6f));
                for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 16; i++)
                {
                    float a = (i * 22.5f + ring * 11f) * Mathf.Deg2Rad;
                    float r = 8f + ring * 1.5f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r + 1f);
                    Prim(PrimitiveType.Cylinder, "Candle", t, p + Vector3.up * 0.25f, new Vector3(0.12f, 0.25f, 0.12f), wax);
                    NoShadow(Prim(PrimitiveType.Sphere, "Flame", t, p + Vector3.up * 0.58f, new Vector3(0.08f, 0.14f, 0.08f), flame));
                }
                CreateLight("Vigil Light", t, new Vector3(0f, 2f, 1f), LightType.Point, new Color(1f, 0.8f, 0.5f), 2500f, 1f, 16f);
            });

            VolumeFor(s.Root, "Frostveil", new SkySettings
            {
                Top = new Color(0.02f, 0.04f, 0.14f), Middle = new Color(0.06f, 0.12f, 0.26f), Bottom = new Color(0.12f, 0.2f, 0.3f),
                SkyExposure = 5.3f, ExposureMin = 2f, ExposureMax = 10f, Compensation = 0.5f, Bloom = 0.5f, Saturation = 10f,
            }, new Vector3(0f, 30f, 0f), new Vector3(200f, 140f, 220f));
            return s.Location;
        }

        // =====================================================================
        // The Hollow Core (Solis-Zero): gray moon -> the Great Galactic Bloom
        // =====================================================================

        private static Location BuildHollowCore(Vector3 origin)
        {
            Site s = BeginPlanet(origin, new LocationSpec
            {
                PlanetId = "P_HollowCore", LocationId = "hollowcore", Name = "The Hollow Core",
                Arrival = "A silent gray moon at the heart of the galaxy. Long ago, every culture shared a garden here...",
                Gravity = 0.9f, SunLux = 2000f, SunColor = new Color(0.85f, 0.85f, 0.9f), SunEuler = new Vector3(40f, 10f, 0f), RespawnDepth = 30f,
            });
            var rng = new System.Random(505);
            Transform scenery = Empty("Scenery", s.Root, Vector3.zero).transform;
            Vector3 center = new Vector3(0f, 0f, 6f);

            Prim(PrimitiveType.Cube, "Ground", scenery, new Vector3(0f, -0.5f, 0f), new Vector3(150f, 1f, 150f), Mat("MoonDust", new Color(0.33f, 0.33f, 0.35f), 0f, 0.1f), true);
            Material crater = Mat("CraterRim", new Color(0.24f, 0.24f, 0.26f), 0f, 0.1f);
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = SceneryPoint(rng, 14f, 55f);
                float r = Rand(rng, 3f, 9f);
                NoShadow(Prim(PrimitiveType.Cylinder, "Crater", scenery, p + Vector3.up * 0.02f, new Vector3(r, 0.02f, r), crater));
            }
            Material ruin = Mat("RuinStone", new Color(0.42f, 0.42f, 0.44f), 0f, 0.2f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = SceneryPoint(rng, 12f, 30f);
                float hgt = Rand(rng, 1.5f, 5f);
                Rot(Prim(PrimitiveType.Cube, "Broken Pillar", scenery, p + Vector3.up * hgt / 2f, new Vector3(1f, hgt, 1f), ruin, true), Rand(rng, -8f, 8f), Rand(rng, 0f, 90f), Rand(rng, -8f, 8f));
            }

            // ---- The pedestal ----
            var pedestal = Empty("Star-Seed Pedestal", s.Root, center);
            AddBox(pedestal, new Vector3(0f, 0.7f, 0f), new Vector3(2.2f, 1.4f, 2.2f));
            Material stone = Mat("PedestalStone", new Color(0.5f, 0.5f, 0.52f), 0f, 0.3f);
            Prim(PrimitiveType.Cylinder, "Step 1", pedestal.transform, new Vector3(0f, 0.15f, 0f), new Vector3(3.2f, 0.15f, 3.2f), stone);
            Prim(PrimitiveType.Cylinder, "Step 2", pedestal.transform, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.15f, 2.4f), stone);
            Prim(PrimitiveType.Cylinder, "Column", pedestal.transform, new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 0.3f, 1.2f), stone);
            Prim(PrimitiveType.Cylinder, "Bowl", pedestal.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.6f, 0.06f, 1.6f), stone);
            var seedPoint = Empty("Seed Point", pedestal.transform, new Vector3(0f, 1.3f, 0f));
            AddWorldLabel(pedestal.transform, new Vector3(0f, 2.4f, 0f), "STONE PEDESTAL", new Color(0.9f, 0.9f, 0.95f));

            // ---- Bloom stages (hidden until the ending) ----
            Transform garden = Empty("Bloom Garden", s.Root, Vector3.zero).transform;
            var stages = new List<Object>();
            var captions = new List<string>();

            GameObject roots = Empty("Stage 1: Roots", garden, center);
            Material rootGlow = Glow("RootGlow", new Color(2.6f, 1.9f, 0.5f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                float len = Rand(rng, 8f, 26f);
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Root", roots.transform, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.03f, len / 2f + 1f),
                    new Vector3(0.18f, 0.04f, len), rootGlow), 0f, a, 0f));
            }
            stages.Add(roots); captions.Add("Roots of light spread through the stone...");

            GameObject rivers = Empty("Stage 2: Mist Rivers", garden, center);
            Material mist = Clear("MistRiver", new Color(0.7f, 0.95f, 1f, 0.5f), 0.9f, new Color(0.3f, 1.2f, 1.4f));
            for (int r = 0; r < 4; r++)
            {
                float baseAngle = r * 90f + 45f;
                for (int seg = 0; seg < 6; seg++)
                {
                    float a = baseAngle + Mathf.Sin(seg * 0.9f) * 18f;
                    Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.05f, 4f + seg * 4f);
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Mist River", rivers.transform, p, new Vector3(1.6f, 0.06f, 4.4f), mist), 0f, a, 0f));
                }
            }
            stages.Add(rivers); captions.Add("Mist rivers begin to flow...");

            GameObject moss = Empty("Stage 3: Glowing Moss", garden, center);
            for (int i = 0; i < 30; i++) PlacePlant(i % 4 == 0 ? "GlowCap" : "GlowMoss", moss.transform, RingPoint(rng, 2.5f, 22f), Rand(rng, 2.5f, 5f));
            stages.Add(moss); captions.Add("Glow-Moss carpets the craters...");

            GameObject petals = Empty("Stage 4: Floating Petals", garden, center);
            Material petal = Mat("SkyPetal", Color.white);
            for (int i = 0; i < 14; i++) PlacePlant(i % 2 == 0 ? "DriftPetal" : "LumenLily", petals.transform, RingPoint(rng, 3f, 20f), Rand(rng, 2.5f, 4f));
            for (int i = 0; i < 18; i++)
            {
                var p = NoShadow(Prim(PrimitiveType.Sphere, "Floating Petal", petals.transform, RingPoint(rng, 3f, 18f) + Vector3.up * Rand(rng, 1.5f, 6f), new Vector3(0.6f, 0.05f, 0.3f), petal));
                AddComponent<FloatBob>(p, so => { so.FindProperty("height").floatValue = 0.4f; so.FindProperty("speed").floatValue = 0.7f; so.FindProperty("spinDegreesPerSecond").floatValue = 20f; });
            }
            stages.Add(petals); captions.Add("Petals rise and float on the air...");

            GameObject trees = Empty("Stage 5: Ember-Trees", garden, center);
            Material bark = Mat("EmberBark", new Color(0.3f, 0.16f, 0.1f), 0f, 0.2f);
            Material canopy = Mat("EmberCanopy", new Color(0.9f, 0.35f, 0.1f), 0f, 0.4f, new Color(1.8f, 0.6f, 0.1f));
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 13f, 0f, Mathf.Sin(a) * 13f);
                float hgt = Rand(rng, 4f, 7f);
                Prim(PrimitiveType.Cylinder, "Trunk", trees.transform, p + Vector3.up * hgt / 2f, new Vector3(0.45f, hgt / 2f, 0.45f), bark, true);
                for (int k = 0; k < 3; k++)
                    Prim(PrimitiveType.Sphere, "Canopy", trees.transform, p + new Vector3(Rand(rng, -1f, 1f), hgt + k * 0.6f, Rand(rng, -1f, 1f)), Vector3.one * Rand(rng, 2f, 3.2f), canopy);
                if (i % 2 == 0) CreateLight("Ember Glow", trees.transform, p + Vector3.up * hgt, LightType.Point, new Color(1f, 0.55f, 0.2f), 1500f, 1f, 10f);
            }
            stages.Add(trees); captions.Add("Ember-trees blaze up toward the sky...");

            GameObject crystals = Empty("Stage 6: Frost Crystals", garden, center);
            Material ice = Clear("Ice", Color.white);
            for (int i = 0; i < 14; i++)
            {
                float a = i * (360f / 14f) * Mathf.Deg2Rad;
                float hgt = Rand(rng, 2f, 5f);
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Frost Crystal", crystals.transform, new Vector3(Mathf.Cos(a) * 18f, hgt / 2f, Mathf.Sin(a) * 18f),
                    new Vector3(0.8f, hgt, 0.8f), ice), Rand(rng, -12f, 12f), Rand(rng, 0f, 90f), Rand(rng, -12f, 12f)));
            }
            BuildSparkles(crystals.transform, Vector3.up * 3f, 15f, 30f, true);
            stages.Add(crystals); captions.Add("Frost crystals chime as the moon wakes up...");

            // ---- Guests: one group per culture ----
            Transform guestsRoot = Empty("Guests", s.Root, Vector3.zero).transform;
            string[] planetIds = { "P_Glimmermarsh", "P_Cinder4", "P_WhisperRing", "P_Frostveil" };
            Species[] species = { Species.Frog, Species.Nomad, Species.Bird, Species.Moth };
            var groups = new List<Object>();
            var guestPlanets = new List<Object>();
            for (int g = 0; g < 4; g++)
            {
                float baseAngle = -60f + g * 40f;   // An arc in front of the pedestal, facing it.
                var group = Empty($"Guests: {planets[planetIds[g]].SpeciesName}", guestsRoot, center);
                for (int k = 0; k < 3; k++)
                {
                    float a = (baseAngle + k * 11f) * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(Mathf.Sin(a) * (5.5f + k % 2), 0f, -Mathf.Cos(a) * (5.5f + k % 2));
                    float face = Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg;
                    BuildAlien(species[g], group.transform, p, face, k == 1 ? 1.15f : 0.95f);
                }
                // A gift from each culture: lanterns, tea, chimes, glowing books.
                Vector3 giftPos = Quaternion.Euler(0f, baseAngle + 11f, 0f) * new Vector3(0f, 0f, -4.2f);
                Material giftMat = g == 0 ? Mat("WarmLanternGlow", Color.white) : g == 1 ? Mat("CanyonClay", Color.white) : g == 2 ? Mat("Alien_Gold", Color.white) : Glow("ArchiveWindow", Color.white);
                NoShadow(Prim(g == 1 ? PrimitiveType.Sphere : PrimitiveType.Cube, "Gift", group.transform, giftPos + Vector3.up * 0.3f, Vector3.one * 0.45f, giftMat));
                groups.Add(group);
                guestPlanets.Add(planets[planetIds[g]]);
            }

            // ---- Community Hub (after the ending) ----
            var hub = Empty("Community Hub", s.Root, Vector3.zero);
            var hubStall = Stall("Hub Market", hub.transform, new Vector3(-5f, 0f, -2f), Mat("Wood", Color.gray), Mat("AwningSky", Color.gray), Species.Frog);
            AddComponent<AlienMerchant>(hubStall, so =>
            {
                so.FindProperty("planet").objectReferenceValue = s.Planet;
                so.FindProperty("merchantName").stringValue = "Community Hub";
                so.FindProperty("communityHub").boolValue = true;
            });
            AddWorldLabel(hubStall.transform, new Vector3(0f, 2.7f, 0f), "COMMUNITY HUB (pays x1.5 for everything)", new Color(1f, 0.85f, 0.4f));
            BuildAlien(Species.Bird, hub.transform, new Vector3(-7f, 0f, -0.5f), 160f);
            BuildAlien(Species.Moth, hub.transform, new Vector3(7f, 0f, -1f), 200f);
            BuildAlien(Species.Nomad, hub.transform, new Vector3(6f, 0f, 2f), 230f);
            CreateLight("Hub Light", hub.transform, new Vector3(-5f, 3f, -3f), LightType.Point, new Color(1f, 0.8f, 0.6f), 1500f, 1f, 10f);

            // ---- Two volumes: gray now, blooming later (the pedestal blends their weights) ----
            Volume gray = null, bloom = null;
            if (IsHdrp)
            {
                gray = CreateLocalVolume("Volume (Hollow Core: gray)", s.Root, new Vector3(0f, 20f, 0f), new Vector3(200f, 120f, 200f), BuildProfile("Volume_HollowCore_Gray", new SkySettings
                {
                    Top = new Color(0.25f, 0.25f, 0.28f), Middle = new Color(0.18f, 0.18f, 0.2f), Bottom = new Color(0.1f, 0.1f, 0.11f),
                    SkyExposure = 8f, ExposureMin = 5f, ExposureMax = 13f, Compensation = 0f, Bloom = 0.2f, Saturation = -40f,
                }), 20f);
                bloom = CreateLocalVolume("Volume (Hollow Core: bloom)", s.Root, new Vector3(0f, 20f, 0f), new Vector3(200f, 120f, 200f), BuildProfile("Volume_HollowCore_Bloom", new SkySettings
                {
                    Top = new Color(0.25f, 0.12f, 0.45f), Middle = new Color(0.95f, 0.6f, 0.45f), Bottom = new Color(0.3f, 0.5f, 0.4f),
                    SkyExposure = 8.5f, ExposureMin = 5f, ExposureMax = 13f, Compensation = 0.3f, Bloom = 0.6f, Saturation = 20f,
                }), 21f);
                bloom.weight = 0f;
            }

            AddComponent<HollowCorePedestal>(pedestal, so =>
            {
                so.FindProperty("seedPoint").objectReferenceValue = seedPoint.transform;
                SetRefs(so, "bloomStages", stages);
                SetStrings(so, "stageCaptions", captions);
                SetRefs(so, "guestGroups", groups);
                SetRefs(so, "guestPlanets", guestPlanets);
                so.FindProperty("grayVolume").objectReferenceValue = gray;
                so.FindProperty("bloomVolume").objectReferenceValue = bloom;
                so.FindProperty("communityHub").objectReferenceValue = hub;
            });

            // Hide ending content in the editor too (the pedestal also does this at runtime).
            foreach (Object o in stages) ((GameObject)o).SetActive(false);
            foreach (Object o in groups) ((GameObject)o).SetActive(false);
            hub.SetActive(false);
            return s.Location;
        }
    }
}
