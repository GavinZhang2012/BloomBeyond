using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BloomBeyond.Breeding;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Interaction;
using BloomBeyond.Ship;
using BloomBeyond.Trading;
using BloomBeyond.World;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    // The greenhouse ship (20 x 16 m). Layout, looking from the entrance (front, -Z) to the window (back, +Z):
    //   back:   3 main pots under the big window
    //   left:   Biodome Wing I (3 pots, bought)       right: Biodome Wing II (3 pots, bought)
    //   middle: Cross-Breeder Table
    //   front:  Upgrade Terminal, Ship Exchange, trophy, Star Map (+ plushie shelf), Mailbox
    //   left wall near the front: Seed Dispenser
    public static partial class GameSceneBuilder
    {
        private struct ShipResult
        {
            public Location location;
            public Mailbox mailbox;
        }

        private static ShipResult BuildShip()
        {
            Transform ship = new GameObject("SHIP (Greenhouse)").transform;
            const float w = 20f, d = 16f, h = 4.5f;

            Material floor = Mat("FloorPanel", new Color(0.26f, 0.25f, 0.29f), 0.6f, 0.42f);
            Material hull = Mat("DarkMetal", new Color(0.17f, 0.18f, 0.21f), 0.85f, 0.5f);
            Material metal = Mat("BrushedMetal", new Color(0.62f, 0.64f, 0.68f), 0.9f, 0.6f);
            Material glass = Clear("Glass", new Color(0.65f, 0.78f, 1f, 0.1f));

            // ---- Room ----
            Transform room = Empty("Room", ship, Vector3.zero).transform;
            Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(w, 0.2f, d), floor, true);
            var walls = new List<Renderer>
            {
                Prim(PrimitiveType.Cube, "Wall_Left", room, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), hull, true).GetComponent<Renderer>(),
                Prim(PrimitiveType.Cube, "Wall_Right", room, new Vector3(w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), hull, true).GetComponent<Renderer>(),
                Prim(PrimitiveType.Cube, "Wall_Front", room, new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, 0.3f), hull, true).GetComponent<Renderer>(),
                Prim(PrimitiveType.Cube, "Wall_Back_Base", room, new Vector3(0f, 0.6f, d / 2f), new Vector3(w, 1.2f, 0.3f), hull, true).GetComponent<Renderer>(),
            };
            NoShadow(Prim(PrimitiveType.Cube, "Window_Back", room, new Vector3(0f, 2.85f, d / 2f), new Vector3(w, 3.3f, 0.06f), glass, true));
            for (int i = -4; i <= 4; i++)
                Prim(PrimitiveType.Cube, "Window_Frame", room, new Vector3(i * 2.2f, 2.85f, d / 2f - 0.05f), new Vector3(0.1f, 3.3f, 0.12f), metal);
            NoShadow(Prim(PrimitiveType.Cube, "Roof_Glass", room, new Vector3(0f, h + 0.05f, 0f), new Vector3(w, 0.06f, d), glass, true));
            for (int i = -4; i <= 4; i++)
                Prim(PrimitiveType.Cube, "Roof_Rib", room, new Vector3(i * 2.2f, h - 0.05f, 0f), new Vector3(0.12f, 0.12f, d), metal);
            Prim(PrimitiveType.Cube, "Trim_Left", room, new Vector3(-w / 2f + 0.2f, 0.06f, 0f), new Vector3(0.12f, 0.12f, d), metal);
            Prim(PrimitiveType.Cube, "Trim_Right", room, new Vector3(w / 2f - 0.2f, 0.06f, 0f), new Vector3(0.12f, 0.12f, d), metal);
            Prim(PrimitiveType.Cube, "Doormat", room, new Vector3(0f, 0.005f, -6.2f), new Vector3(2.2f, 0.01f, 1.2f), Mat("Rug", new Color(0.33f, 0.20f, 0.45f), 0f, 0.05f));

            AddComponent<HullPaint>(room.gameObject, so => SetRefs(so, "targets", walls.ConvertAll(r => (Object)r)));

            // ---- Lights: warm lanterns (the cozy interior contrast) ----
            BuildLantern(ship, new Vector3(-5f, 3.8f, 0.5f), true);
            BuildLantern(ship, new Vector3(5f, 3.8f, 0.5f), true);
            BuildLantern(ship, new Vector3(0f, 3.8f, -4.5f), false);
            BuildLantern(ship, new Vector3(0f, 3.8f, 4.5f), false);

            // ---- Pots ----
            Transform mainPots = Empty("Pots (Main)", ship, Vector3.zero).transform;
            BuildPot("ship_main_0", mainPots, new Vector3(-3f, 0f, 5.6f), 0f, LightLevel.Dim);
            BuildPot("ship_main_1", mainPots, new Vector3(0f, 0f, 5.6f), 0f, LightLevel.Normal);
            BuildPot("ship_main_2", mainPots, new Vector3(3f, 0f, 5.6f), 0f, LightLevel.Bright);

            BuildWing("wing_1", "BIODOME WING I", ship, -8.2f, -90f);
            BuildWing("wing_2", "BIODOME WING II", ship, 8.2f, 90f);

            // ---- Stations ----
            BuildCrossBreeder(ship, new Vector3(0f, 0f, 1.2f));

            var upgrade = BuildTerminal("Upgrade Terminal", ship, new Vector3(-6f, 0f, -7.35f), 180f,
                Glow("ScreenLavender", new Color(1.2f, 0.9f, 2.2f)), "UPGRADE TERMINAL", new Color(0.8f, 0.7f, 1f));
            upgrade.AddComponent<UpgradeTerminal>();

            var exchange = BuildTerminal("Ship Exchange", ship, new Vector3(-2.6f, 0f, -7.35f), 180f,
                Glow("ScreenAmber", new Color(2.2f, 1.3f, 0.35f)), "SHIP EXCHANGE (quick-sell)", new Color(1f, 0.75f, 0.35f));
            exchange.AddComponent<TradeTerminal>();

            var dispenser = BuildTerminal("Seed Dispenser", ship, new Vector3(-9.4f, 0f, -5.5f), -90f,
                Glow("ScreenTeal", new Color(0.25f, 1.8f, 1.6f)), "SEED DISPENSER", new Color(0.4f, 1f, 0.9f));
            AddComponent<SeedShop>(dispenser, so => so.FindProperty("seed").objectReferenceValue = plants["GlowMoss"]);

            BuildStarMap(ship, new Vector3(2.8f, 0f, -6f));
            Mailbox mailbox = BuildMailbox(ship, new Vector3(6.6f, 0f, -7.3f));

            var welcome = Empty("Welcome Sign", ship, new Vector3(0f, 0f, -2.6f));
            AddBox(welcome, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.1f));
            Prim(PrimitiveType.Cube, "Post", welcome.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.06f, 1f, 0.06f), metal);
            Prim(PrimitiveType.Cube, "Board", welcome.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 0.35f, 0.04f), Glow("ScreenLavender", Color.white));
            AddComponent<InfoSign>(welcome, so =>
            {
                so.FindProperty("prompt").stringValue = "[E] Read the botanist's notes";
                so.FindProperty("message").stringValue = "Grow plants (match light + water), sell to aliens, breed hybrids, make friends. Tab opens your journal.";
            });

            BuildShipDecor(ship);

            // ---- Location, sky and the view outside ----
            var spawn = Empty("Spawn", ship, new Vector3(0f, 0.05f, -4.5f));
            Location loc = AddComponent<Location>(ship.gameObject, so =>
            {
                so.FindProperty("locationId").stringValue = "ship";
                so.FindProperty("displayName").stringValue = "Your Ship";
                so.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
                so.FindProperty("arrivalText").stringValue = "Home sweet greenhouse.";
                so.FindProperty("gravityScale").floatValue = 1f;
                so.FindProperty("sunColor").colorValue = new Color(0.62f, 0.55f, 1f);
                so.FindProperty("sunLux").floatValue = 4f;
                so.FindProperty("sunEuler").vector3Value = new Vector3(62f, -35f, 0f);
                so.FindProperty("respawnDepth").floatValue = 20f;
            });

            VolumeFor(ship, "Ship", new SkySettings
            {
                Top = new Color(0.20f, 0.09f, 0.42f), Middle = new Color(0.10f, 0.05f, 0.24f), Bottom = new Color(0.02f, 0.01f, 0.06f),
                SkyExposure = 3f, ExposureMin = 1f, ExposureMax = 9f, Compensation = 0.3f, Bloom = 0.35f, Saturation = 10f,
            }, new Vector3(0f, 5f, 0f), new Vector3(60f, 30f, 60f), alsoGlobal: true);

            BuildStarfield(ship);
            return new ShipResult { location = loc, mailbox = mailbox };
        }

        private static void VolumeFor(Transform parent, string name, SkySettings sky, Vector3 center, Vector3 size, bool alsoGlobal = false)
        {
            if (!IsHdrp) return;
            UnityEngine.Rendering.VolumeProfile profile =BuildProfile($"Volume_{name}", sky);
            CreateLocalVolume($"Volume ({name}: sky, exposure, post FX)", parent, center, size, profile, 10f);
            if (alsoGlobal)
            {
                // Fallback for anywhere outside every box (beats HDRP's default volume).
                var global = new GameObject("Global Volume (fallback)").AddComponent<UnityEngine.Rendering.Volume>();
                global.isGlobal = true;
                global.priority = 1f;
                global.sharedProfile = profile;
            }
        }

        private static void BuildLantern(Transform parent, Vector3 pos, bool shadows)
        {
            var lantern = Empty("Lantern", parent, pos);
            Prim(PrimitiveType.Cylinder, "Cord", lantern.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.01f, 0.35f, 0.01f), Mat("DarkMetal", Color.gray));
            NoShadow(Prim(PrimitiveType.Sphere, "Glow", lantern.transform, Vector3.zero, Vector3.one * 0.22f, Mat("WarmLanternGlow", new Color(1f, 0.85f, 0.6f), 0f, 0.5f, new Color(5f, 3.2f, 1.6f))));
            // ~2500 lumens: a warm, bright household lamp.
            CreateLight("Light", lantern.transform, Vector3.down * 0.2f, LightType.Point, new Color(1f, 0.78f, 0.52f), 2500f, 2.2f, 11f, shadows);
        }

        private static void BuildStarfield(Transform ship)
        {
            Transform stars = Empty("Starfield", ship, Vector3.zero).transform;
            var rng = new System.Random(42);
            Material star = Glow("Star", new Color(4f, 4f, 4.8f));
            for (int i = 0; i < 220; i++)
            {
                // Random direction, biased upward so most stars show through the roof and window.
                Vector3 dir = new Vector3(Rand(rng, -1f, 1f), Rand(rng, -0.15f, 1.05f), Rand(rng, -1f, 1f)).normalized;
                NoShadow(Prim(PrimitiveType.Sphere, "Star", stars, dir * Rand(rng, 70f, 110f), Vector3.one * Rand(rng, 0.15f, 0.55f), star));
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Planet_Glimmermarsh", stars, new Vector3(38f, 14f, 70f), Vector3.one * 26f,
                Mat("PlanetGlimmermarsh", new Color(0.16f, 0.38f, 0.30f), 0f, 0.3f, new Color(0.05f, 0.3f, 0.2f))));
            NoShadow(Prim(PrimitiveType.Sphere, "Planet_Cinder4", stars, new Vector3(-55f, 30f, 85f), Vector3.one * 12f,
                Mat("PlanetCinder", new Color(0.6f, 0.25f, 0.1f), 0f, 0.3f, new Color(0.35f, 0.1f, 0.02f))));
        }

        // =====================================================================
        // Pots & wings
        // =====================================================================

        private static PlanterPot BuildPot(string id, Transform parent, Vector3 position, float yRotation, LightLevel light)
        {
            var root = Empty("PlanterPot " + id, parent, position, yRotation);
            AddBox(root, new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1f));

            Material dark = Mat("DarkMetal", Color.gray);
            Material metal = Mat("BrushedMetal", Color.gray);
            Material terracotta = Mat("Terracotta", new Color(0.70f, 0.36f, 0.22f), 0f, 0.22f);
            Prim(PrimitiveType.Cube, "Platform", root.transform, new Vector3(0f, 0.075f, 0f), new Vector3(1.2f, 0.15f, 1.2f), dark);
            Prim(PrimitiveType.Cylinder, "Pot", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.3f, 0.75f), terracotta);
            Prim(PrimitiveType.Cylinder, "Rim", root.transform, new Vector3(0f, 0.76f, 0f), new Vector3(0.82f, 0.035f, 0.82f), terracotta);
            Prim(PrimitiveType.Cylinder, "Soil", root.transform, new Vector3(0f, 0.765f, 0f), new Vector3(0.68f, 0.02f, 0.68f), Mat("Soil", new Color(0.16f, 0.10f, 0.07f), 0f, 0.08f));

            var anchor = Empty("PlantAnchor", root.transform, new Vector3(0f, 0.78f, 0f));

            // Grow lamp on a pole behind the pot.
            Prim(PrimitiveType.Cylinder, "LampPole", root.transform, new Vector3(0f, 1.15f, 0.62f), new Vector3(0.04f, 1.15f, 0.04f), metal);
            Prim(PrimitiveType.Cube, "LampArm", root.transform, new Vector3(0f, 2.28f, 0.33f), new Vector3(0.06f, 0.06f, 0.6f), metal);
            Prim(PrimitiveType.Cube, "LampHood", root.transform, new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.08f, 0.55f), dark);
            var panel = NoShadow(Prim(PrimitiveType.Cube, "LampPanel", root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.45f, 0.02f, 0.45f), Mat("LampPanel", Color.white, 0f, 0.5f, Color.white)));

            Light lamp = CreateLight("GrowLight", root.transform, new Vector3(0f, 2.15f, 0f), LightType.Spot, Color.white, 1800f, 3.5f, 4f, true);
            lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lamp.spotAngle = 75f;

            // Lamp switch on the pole: E cycles Dim / Normal / Bright.
            var sw = Empty("LampSwitch", root.transform, new Vector3(0f, 1.4f, 0.56f));
            AddBox(sw, Vector3.zero, new Vector3(0.3f, 0.3f, 0.2f));
            Prim(PrimitiveType.Cube, "SwitchBox", sw.transform, Vector3.zero, new Vector3(0.16f, 0.2f, 0.06f), dark);
            NoShadow(Prim(PrimitiveType.Cube, "SwitchLight", sw.transform, new Vector3(0f, 0f, -0.035f), new Vector3(0.08f, 0.08f, 0.01f), Glow("SwitchGlow", new Color(1.5f, 1.3f, 0.6f))));
            var lampSwitch = sw.AddComponent<LampSwitch>();

            var sparkles = BuildSparkles(root.transform, anchor.transform.localPosition + Vector3.up * 0.25f);

            var pot = root.AddComponent<PlanterPot>();
            SetProps(pot, so =>
            {
                so.FindProperty("potId").stringValue = id;
                so.FindProperty("lightLevel").intValue = (int)light;
                so.FindProperty("plantAnchor").objectReferenceValue = anchor.transform;
                so.FindProperty("sparkleEffect").objectReferenceValue = sparkles;
                so.FindProperty("growLight").objectReferenceValue = lamp;
                so.FindProperty("lampPanel").objectReferenceValue = panel.GetComponent<Renderer>();
                so.FindProperty("debugSeed").objectReferenceValue = plants["GlowMoss"];
                so.FindProperty("dimLampIntensity").floatValue = IsHdrp ? 400f : 1.2f;
                so.FindProperty("normalLampIntensity").floatValue = IsHdrp ? 1800f : 3.5f;
                so.FindProperty("brightLampIntensity").floatValue = IsHdrp ? 6000f : 8f;
            });
            SetProps(lampSwitch, so => so.FindProperty("pot").objectReferenceValue = pot);
            return pot;
        }

        private static void BuildWing(string id, string title, Transform ship, float x, float yRotation)
        {
            var spot = Empty(title, ship, Vector3.zero);
            var content = Empty("Content (pots)", spot.transform, Vector3.zero);
            for (int i = 0; i < 3; i++)
                BuildPot($"{id}_{i}", content.transform, new Vector3(x, 0f, 3f - i * 3f), yRotation, (LightLevel)i);

            var placeholder = Empty("Placeholder (sealed)", spot.transform, new Vector3(x, 0f, 0f));
            Prim(PrimitiveType.Cube, "Sealed Hatch", placeholder.transform, new Vector3(0f, 0.01f, 0f), new Vector3(1.4f, 0.02f, 8f), Mat("HatchStripes", new Color(0.45f, 0.38f, 0.12f), 0.5f, 0.4f));
            AddWorldLabel(placeholder.transform, new Vector3(0f, 1.2f, 0f), $"{title}: buy it at the Upgrade Terminal", new Color(0.85f, 0.8f, 0.6f), 8f);

            content.SetActive(false);
            AddComponent<DecorSpot>(spot, so =>
            {
                so.FindProperty("decorId").stringValue = id;
                so.FindProperty("content").objectReferenceValue = content;
                so.FindProperty("placeholder").objectReferenceValue = placeholder;
            });
        }

        // =====================================================================
        // Cross-Breeder
        // =====================================================================

        private static void BuildCrossBreeder(Transform ship, Vector3 pos)
        {
            var root = Empty("Cross-Breeder Table", ship, pos);
            AddBox(root, new Vector3(0f, 0.45f, 0f), new Vector3(2.6f, 0.9f, 1.1f));
            Material wood = Mat("Wood", new Color(0.42f, 0.27f, 0.16f), 0f, 0.35f);
            Material dark = Mat("DarkMetal", Color.gray);
            Material metal = Mat("BrushedMetal", Color.gray);
            Material glass = Clear("Glass", Color.white);
            Material screen = Glow("ScreenLavender", new Color(1.2f, 0.9f, 2.2f));

            Prim(PrimitiveType.Cube, "Tabletop", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.6f, 0.08f, 1.1f), wood);
            Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.43f, 0f), new Vector3(2.4f, 0.86f, 1f), dark);
            Prim(PrimitiveType.Cube, "Screen", root.transform, new Vector3(0f, 1.5f, 0.5f), new Vector3(1.4f, 0.55f, 0.04f), screen);
            Prim(PrimitiveType.Cube, "ScreenFrame", root.transform, new Vector3(0f, 1.5f, 0.53f), new Vector3(1.5f, 0.65f, 0.04f), dark);
            Prim(PrimitiveType.Cube, "ScreenPost", root.transform, new Vector3(0f, 1.1f, 0.53f), new Vector3(0.08f, 0.4f, 0.06f), metal);

            var cr = root.AddComponent<CrossBreeder>();
            BreederSlot a = BuildSlot("A", root.transform, new Vector3(-0.7f, 0.94f, 0.05f), cr, metal, glass);
            BreederSlot b = BuildSlot("B", root.transform, new Vector3(0.7f, 0.94f, 0.05f), cr, metal, glass);

            // Celestial wings: extra table + slots C & D, shown once every culture trusts you.
            var celestial = Empty("Celestial Slots (Star-Seed)", root.transform, Vector3.zero);
            Material starGlow = Glow("CelestialGlow", new Color(2.2f, 1.8f, 0.6f));
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Extension", celestial.transform, new Vector3(1.75f * s, 0.9f, 0f), new Vector3(0.9f, 0.08f, 0.9f), wood);
                Prim(PrimitiveType.Cube, "Leg", celestial.transform, new Vector3(1.75f * s, 0.43f, 0f), new Vector3(0.12f, 0.86f, 0.12f), metal);
                NoShadow(Prim(PrimitiveType.Cylinder, "GlowRing", celestial.transform, new Vector3(1.75f * s, 0.945f, 0.05f), new Vector3(0.55f, 0.005f, 0.55f), starGlow));
            }
            BreederSlot c = BuildSlot("C", celestial.transform, new Vector3(-1.75f, 0.95f, 0.05f), cr, metal, glass);
            BreederSlot dSlot = BuildSlot("D", celestial.transform, new Vector3(1.75f, 0.95f, 0.05f), cr, metal, glass);
            AddWorldLabel(celestial.transform, new Vector3(0f, 2.35f, 0f), "CELESTIAL SLOTS: one plant of each element = STAR-SEED", new Color(1f, 0.9f, 0.5f), 9f);
            celestial.SetActive(false);

            // The splice button at the front edge.
            var button = Empty("Splice Button", root.transform, new Vector3(0f, 0.97f, -0.42f));
            AddBox(button, new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.16f, 0.3f));
            Prim(PrimitiveType.Cylinder, "Base", button.transform, Vector3.zero, new Vector3(0.24f, 0.02f, 0.24f), dark);
            NoShadow(Prim(PrimitiveType.Cylinder, "Button", button.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.16f, 0.025f, 0.16f), Glow("SpliceButtonGlow", new Color(2.2f, 1.2f, 2.6f))));
            AddComponent<SpliceButton>(button, so => so.FindProperty("owner").objectReferenceValue = cr);

            ParticleSystem burst = BuildBurst(root.transform, new Vector3(0f, 1.2f, 0f));
            AddWorldLabel(root.transform, new Vector3(0f, 2.05f, 0.4f), "CROSS-BREEDER", new Color(0.85f, 0.78f, 1f));
            var locked = Empty("Locked Sign", root.transform, new Vector3(0f, 1.8f, 0.4f));
            AddWorldLabel(locked.transform, Vector3.zero, $"(unlocks at Gardener Lv {database.CrossBreederLevel})", new Color(1f, 0.7f, 0.6f));
            CreateLight("ScreenLight", root.transform, new Vector3(0f, 1.6f, -0.3f), LightType.Point, new Color(0.8f, 0.7f, 1f), 300f, 1f, 3f);

            SetProps(cr, so =>
            {
                SetRefs(so, "slots", new Object[] { a, b, c, dSlot });
                so.FindProperty("celestialSlotsRoot").objectReferenceValue = celestial;
                so.FindProperty("spliceBurst").objectReferenceValue = burst;
                so.FindProperty("lockedSign").objectReferenceValue = locked;
            });
        }

        private static BreederSlot BuildSlot(string name, Transform parent, Vector3 pos, CrossBreeder owner, Material metal, Material glass)
        {
            var slot = Empty("Slot " + name, parent, pos);
            AddBox(slot, new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.45f, 0.55f));
            Prim(PrimitiveType.Cylinder, "Plate", slot.transform, Vector3.zero, new Vector3(0.42f, 0.02f, 0.42f), metal);
            NoShadow(Prim(PrimitiveType.Sphere, "Dome", slot.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.4f, 0.36f, 0.4f), glass));
            var display = Empty("DisplayPoint", slot.transform, new Vector3(0f, 0.02f, 0f));
            AddWorldLabel(slot.transform, new Vector3(0f, 0.5f, 0f), name, Color.white, 5f);
            return AddComponent<BreederSlot>(slot, so =>
            {
                so.FindProperty("owner").objectReferenceValue = owner;
                so.FindProperty("slotName").stringValue = name;
                so.FindProperty("displayPoint").objectReferenceValue = display.transform;
            });
        }

        // =====================================================================
        // Terminals, star map, mailbox
        // =====================================================================

        private static GameObject BuildTerminal(string name, Transform parent, Vector3 pos, float yRotation, Material screen, string label, Color lightColor)
        {
            var root = Empty(name, parent, pos, yRotation);   // Its front (local -Z) faces the room.
            AddBox(root, new Vector3(0f, 0.9f, 0f), new Vector3(1.1f, 1.8f, 0.7f));
            Material dark = Mat("DarkMetal", Color.gray);
            Prim(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1f, 1.1f, 0.55f), dark);
            Prim(PrimitiveType.Cube, "Desk", root.transform, new Vector3(0f, 1.12f, -0.12f), new Vector3(1.1f, 0.06f, 0.75f), Mat("BrushedMetal", Color.gray));
            Prim(PrimitiveType.Cube, "Monitor", root.transform, new Vector3(0f, 1.55f, 0.1f), new Vector3(0.95f, 0.65f, 0.08f), dark);
            NoShadow(Prim(PrimitiveType.Cube, "Screen", root.transform, new Vector3(0f, 1.55f, 0.055f), new Vector3(0.85f, 0.55f, 0.02f), screen));
            AddWorldLabel(root.transform, new Vector3(0f, 2.1f, 0f), label, lightColor);
            CreateLight("ScreenLight", root.transform, new Vector3(0f, 1.5f, -0.6f), LightType.Point, lightColor, 350f, 1.2f, 3f);
            return root;
        }

        private static void BuildStarMap(Transform ship, Vector3 pos)
        {
            var root = Empty("Star Map", ship, pos);
            AddBox(root, new Vector3(0f, 0.7f, 0f), new Vector3(1.4f, 1.4f, 1.4f));
            Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.45f, 1f), Mat("DarkMetal", Color.gray));
            NoShadow(Prim(PrimitiveType.Cylinder, "HoloDisc", root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.1f, 0.01f, 1.1f), Glow("HoloTeal", new Color(0.15f, 0.9f, 0.9f))));

            var orbit = Empty("Holograms", root.transform, new Vector3(0f, 1.25f, 0f));
            AddComponent<FloatBob>(orbit, so => { so.FindProperty("spinDegreesPerSecond").floatValue = 10f; so.FindProperty("height").floatValue = 0.02f; });
            NoShadow(Prim(PrimitiveType.Sphere, "Core Star", orbit.transform, Vector3.zero, Vector3.one * 0.12f, Glow("HoloStar", new Color(3f, 2.6f, 1.6f))));
            Color[] colors = { new Color(0.3f, 2f, 1.3f), new Color(2.2f, 0.7f, 0.2f), new Color(1.8f, 1.4f, 2.2f), new Color(0.8f, 1.6f, 2.6f), new Color(0.9f, 0.9f, 0.9f) };
            for (int i = 0; i < colors.Length; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                NoShadow(Prim(PrimitiveType.Sphere, "Holo Planet", orbit.transform, new Vector3(Mathf.Cos(a) * 0.42f, (i % 2) * 0.08f, Mathf.Sin(a) * 0.42f),
                    Vector3.one * 0.08f, Glow($"HoloPlanet{i}", colors[i])));
            }
            AddWorldLabel(root.transform, new Vector3(0f, 1.9f, 0f), "STAR MAP (scroll to choose)", new Color(0.5f, 1f, 1f));
            CreateLight("HoloLight", root.transform, new Vector3(0f, 1.3f, 0f), LightType.Point, new Color(0.4f, 1f, 1f), 300f, 1f, 3f);
            root.AddComponent<StarMapConsole>();

            // Dashboard shelf behind it for alien plushies (Best Friend gifts).
            var shelf = Empty("Plushie Shelf", ship, new Vector3(pos.x, 0f, -7.72f));
            Prim(PrimitiveType.Cube, "Shelf", shelf.transform, new Vector3(0f, 1.55f, 0f), new Vector3(3.8f, 0.06f, 0.4f), Mat("Wood", Color.gray));
            string[] ids = { "decor_plush_frog", "decor_plush_nomad", "decor_plush_bird", "decor_plush_moth" };
            Species[] species = { Species.Frog, Species.Nomad, Species.Bird, Species.Moth };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                DecorSpotWith(ids[i], shelf.transform, new Vector3(-1.35f + i * 0.9f, 1.58f, 0f), 0f, t =>
                {
                    GameObject plush = BuildAlien(species[index], t, Vector3.zero, 0f, 0.28f, "Plushie");
                    foreach (AlienIdle idle in plush.GetComponentsInChildren<AlienIdle>()) Object.DestroyImmediate(idle);   // Plushies sit still.
                });
            }
        }

        private static Mailbox BuildMailbox(Transform ship, Vector3 pos)
        {
            var root = Empty("Mailbox", ship, pos);
            AddBox(root, new Vector3(0f, 0.7f, 0f), new Vector3(0.7f, 1.4f, 0.6f));
            Prim(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.1f, 0.45f, 0.1f), Mat("BrushedMetal", Color.gray));
            Prim(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.4f, 0.4f), Mat("MailboxBlue", new Color(0.25f, 0.35f, 0.7f), 0.6f, 0.5f));
            Prim(PrimitiveType.Cube, "Slot", root.transform, new Vector3(0f, 1.1f, 0.201f), new Vector3(0.3f, 0.04f, 0.01f), Mat("DarkMetal", Color.gray));
            var flag = Empty("Mail Flag", root.transform, new Vector3(0.3f, 1.25f, 0f));
            NoShadow(Prim(PrimitiveType.Cube, "Flag", flag.transform, Vector3.zero, new Vector3(0.03f, 0.22f, 0.12f), Glow("MailFlag", new Color(3f, 0.6f, 0.4f))));
            CreateLight("FlagLight", flag.transform, Vector3.zero, LightType.Point, new Color(1f, 0.5f, 0.4f), 120f, 0.5f, 2f);
            AddWorldLabel(root.transform, new Vector3(0f, 1.7f, 0f), "MAILBOX", new Color(0.7f, 0.8f, 1f));
            return AddComponent<Mailbox>(root, so => so.FindProperty("mailIndicator").objectReferenceValue = flag);
        }

        // =====================================================================
        // Decorations (each one appears when you own its id)
        // =====================================================================

        private static void DecorSpotWith(string id, Transform parent, Vector3 pos, float yRotation, Action<Transform> buildContent)
        {
            var spot = Empty("Decor: " + id, parent, pos, yRotation);
            var content = Empty("Content", spot.transform, Vector3.zero);
            buildContent(content.transform);
            content.SetActive(false);
            AddComponent<DecorSpot>(spot, so =>
            {
                so.FindProperty("decorId").stringValue = id;
                so.FindProperty("content").objectReferenceValue = content;
            });
        }

        private static void BuildShipDecor(Transform ship)
        {
            Transform decor = Empty("Decor", ship, Vector3.zero).transform;
            Material wood = Mat("Wood", Color.gray);
            Material metal = Mat("BrushedMetal", Color.gray);
            Material warm = Mat("WarmLanternGlow", Color.white);

            DecorSpotWith("decor_lanterns", decor, new Vector3(0f, 3.5f, 4.6f), 0f, t =>
            {
                for (int i = 0; i < 13; i++)
                {
                    float x = -6f + i;
                    float sag = -0.25f * (1f - Mathf.Pow((x / 6f), 2f));
                    NoShadow(Prim(PrimitiveType.Sphere, "Bulb", t, new Vector3(x, sag, 0f), Vector3.one * 0.1f,
                        i % 2 == 0 ? warm : Glow("FairyPink", new Color(2.6f, 1.2f, 1.8f))));
                }
                CreateLight("StringLight", t, new Vector3(-3f, -0.3f, 0f), LightType.Point, new Color(1f, 0.8f, 0.6f), 500f, 0.8f, 5f);
                CreateLight("StringLight", t, new Vector3(3f, -0.3f, 0f), LightType.Point, new Color(1f, 0.8f, 0.6f), 500f, 0.8f, 5f);
            });

            DecorSpotWith("decor_rug", decor, new Vector3(0f, 0.008f, -3.4f), 0f, t =>
            {
                Prim(PrimitiveType.Cube, "Rug", t, Vector3.zero, new Vector3(5f, 0.012f, 3.4f), Mat("StarRug", new Color(0.1f, 0.1f, 0.3f), 0f, 0.05f));
                var rng = new System.Random(5);
                for (int i = 0; i < 24; i++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "RugStar", t, new Vector3(Rand(rng, -2.3f, 2.3f), 0.008f, Rand(rng, -1.5f, 1.5f)), new Vector3(0.06f, 0.002f, 0.06f), Glow("RugStarGlow", new Color(1.6f, 1.5f, 1f))));
            });

            DecorSpotWith("decor_pet", decor, new Vector3(-1.5f, 0f, 4.4f), 30f, t =>
            {
                Material newt = Mat("NewtSkin", new Color(0.3f, 0.9f, 0.7f), 0f, 0.7f, new Color(0.15f, 0.9f, 0.6f));
                var body = Empty("Body", t, Vector3.zero);
                Rot(Prim(PrimitiveType.Capsule, "Torso", body.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.12f, 0.16f, 0.12f), newt), 90f, 0f, 0f);
                Prim(PrimitiveType.Sphere, "Head", body.transform, new Vector3(0f, 0.1f, 0.2f), new Vector3(0.14f, 0.11f, 0.14f), newt);
                Rot(Prim(PrimitiveType.Capsule, "Tail", body.transform, new Vector3(0f, 0.05f, -0.24f), new Vector3(0.05f, 0.12f, 0.05f), newt), 100f, 0f, 0f);
                for (int s = -1; s <= 1; s += 2)
                    Prim(PrimitiveType.Sphere, "Eye", body.transform, new Vector3(0.05f * s, 0.14f, 0.26f), Vector3.one * 0.03f, Mat("Alien_Eye", Color.black));
                body.AddComponent<AlienIdle>();
                AddWorldLabel(t, new Vector3(0f, 0.45f, 0f), "Glimmer-Newt (napping)", new Color(0.6f, 1f, 0.8f), 5f);
            });

            DecorSpotWith("decor_fountain", decor, new Vector3(-5f, 0f, -2f), 0f, t =>
            {
                Material stone = Mat("Stone", new Color(0.55f, 0.55f, 0.6f), 0f, 0.3f);
                Prim(PrimitiveType.Cylinder, "Basin", t, new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 0.2f, 1.5f), stone, true);
                NoShadow(Prim(PrimitiveType.Cylinder, "Water", t, new Vector3(0f, 0.36f, 0f), new Vector3(1.3f, 0.01f, 1.3f), Glow("FountainWater", new Color(0.3f, 1.4f, 1.6f))));
                Prim(PrimitiveType.Cylinder, "Column", t, new Vector3(0f, 0.7f, 0f), new Vector3(0.15f, 0.4f, 0.15f), stone);
                Prim(PrimitiveType.Sphere, "Bowl", t, new Vector3(0f, 1.1f, 0f), new Vector3(0.5f, 0.15f, 0.5f), stone);
                BuildSparkles(t, new Vector3(0f, 1.3f, 0f), 0.3f, 10f, true);
                CreateLight("FountainLight", t, new Vector3(0f, 0.8f, 0f), LightType.Point, new Color(0.4f, 1f, 1f), 400f, 1f, 4f);
            });

            DecorSpotWith("decor_frog_garland", decor, new Vector3(0f, 4.05f, 7.7f), 0f, t =>
            {
                Material[] colors = { Glow("GarlandGreen", new Color(0.4f, 2.4f, 0.8f)), Glow("GarlandGold", new Color(2.6f, 1.9f, 0.5f)), Glow("GarlandTeal", new Color(0.3f, 1.8f, 2f)) };
                for (int i = 0; i < 17; i++)
                {
                    float x = -8f + i;
                    NoShadow(Prim(PrimitiveType.Sphere, "Lantern", t, new Vector3(x, -0.3f * (1f - Mathf.Pow(x / 8f, 2f)), 0f), new Vector3(0.14f, 0.18f, 0.14f), colors[i % 3]));
                }
            });

            DecorSpotWith("decor_tea_set", decor, new Vector3(5.2f, 0f, -2.6f), 0f, t =>
            {
                Material clay = Mat("CanyonClay", new Color(0.75f, 0.42f, 0.25f), 0f, 0.5f);
                Prim(PrimitiveType.Cylinder, "TableTop", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.03f, 0.9f), wood, true);
                Prim(PrimitiveType.Cylinder, "TableLeg", t, new Vector3(0f, 0.27f, 0f), new Vector3(0.1f, 0.27f, 0.1f), wood);
                Prim(PrimitiveType.Sphere, "Teapot", t, new Vector3(0f, 0.67f, 0f), new Vector3(0.22f, 0.18f, 0.22f), clay);
                Rot(Prim(PrimitiveType.Capsule, "Spout", t, new Vector3(0.14f, 0.7f, 0f), new Vector3(0.04f, 0.08f, 0.04f), clay), 0f, 0f, -50f);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                    Prim(PrimitiveType.Cylinder, "Cup", t, new Vector3(Mathf.Cos(a) * 0.3f, 0.6f, Mathf.Sin(a) * 0.3f), new Vector3(0.07f, 0.035f, 0.07f), clay);
                }
                AddWorldLabel(t, new Vector3(0f, 1.1f, 0f), "Canyon Tea Set", new Color(1f, 0.75f, 0.5f), 5f);
            });

            DecorSpotWith("decor_chime_mobile", decor, new Vector3(0f, 3.7f, 1.2f), 0f, t =>
            {
                var spin = Empty("Mobile", t, Vector3.zero);
                AddComponent<FloatBob>(spin, so => so.FindProperty("spinDegreesPerSecond").floatValue = 8f);
                Material gold = Mat("Alien_Gold", Color.yellow);
                Prim(PrimitiveType.Cylinder, "Ring", spin.transform, Vector3.zero, new Vector3(0.8f, 0.01f, 0.8f), gold);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    float len = 0.25f + (i % 3) * 0.1f;
                    Prim(PrimitiveType.Cylinder, "Chime", spin.transform, new Vector3(Mathf.Cos(a) * 0.36f, -len, Mathf.Sin(a) * 0.36f), new Vector3(0.025f, len, 0.025f), gold);
                }
            });

            DecorSpotWith("decor_aurora_lamp", decor, new Vector3(-9f, 0f, 7f), 0f, t =>
            {
                Prim(PrimitiveType.Cylinder, "Pole", t, new Vector3(0f, 0.9f, 0f), new Vector3(0.05f, 0.9f, 0.05f), metal);
                NoShadow(Prim(PrimitiveType.Sphere, "Shade", t, new Vector3(0f, 1.9f, 0f), new Vector3(0.45f, 0.55f, 0.45f), Glow("AuroraGlow", new Color(0.6f, 2.2f, 2f))));
                CreateLight("AuroraLight", t, new Vector3(0f, 1.9f, 0f), LightType.Point, new Color(0.5f, 1f, 0.9f), 600f, 1.5f, 6f);
            });

            DecorSpotWith("decor_frog_lantern", decor, new Vector3(9f, 0f, 7f), 0f, t =>
            {
                Prim(PrimitiveType.Cylinder, "Post", t, new Vector3(0f, 0.7f, 0f), new Vector3(0.06f, 0.7f, 0.06f), wood);
                NoShadow(Prim(PrimitiveType.Cube, "Lantern", t, new Vector3(0f, 1.55f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Glow("SwampLanternGlow", new Color(0.6f, 2.6f, 0.9f))));
                CreateLight("SwampLight", t, new Vector3(0f, 1.55f, 0f), LightType.Point, new Color(0.5f, 1f, 0.6f), 500f, 1.2f, 5f);
            });

            DecorSpotWith("decor_painting", decor, new Vector3(-9.8f, 2.9f, 0f), 0f, t =>
            {
                Prim(PrimitiveType.Cube, "Frame", t, Vector3.zero, new Vector3(0.05f, 1.3f, 2.1f), Mat("Alien_Gold", Color.yellow));
                Prim(PrimitiveType.Cube, "Canvas", t, new Vector3(0.03f, 0f, 0f), new Vector3(0.02f, 1.15f, 1.95f), Mat("CloudPainting", new Color(0.95f, 0.8f, 0.95f), 0f, 0.1f, new Color(0.6f, 0.5f, 0.8f)));
            });

            DecorSpotWith("decor_quilt", decor, new Vector3(-4.6f, 0f, -5.4f), 0f, t =>
            {
                Prim(PrimitiveType.Cube, "Bench", t, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 0.55f), wood, true);
                Prim(PrimitiveType.Cube, "Quilt", t, new Vector3(0f, 0.53f, 0f), new Vector3(1.5f, 0.06f, 0.6f), Mat("MothSilk", new Color(0.85f, 0.85f, 1f), 0f, 0.6f, new Color(0.1f, 0.12f, 0.25f)));
                Prim(PrimitiveType.Sphere, "Pillow", t, new Vector3(0.55f, 0.62f, 0f), new Vector3(0.35f, 0.15f, 0.3f), Mat("Rug", Color.gray));
            });

            DecorSpotWith("decor_trophy_pot", decor, new Vector3(-0.2f, 0f, -7.3f), 180f, t =>
            {
                Material gold = Mat("Alien_Gold", Color.yellow);
                Prim(PrimitiveType.Cylinder, "Pedestal", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.6f, 0.4f, 0.6f), Mat("Stone", Color.gray), true);
                Prim(PrimitiveType.Cylinder, "GoldenPot", t, new Vector3(0f, 0.98f, 0f), new Vector3(0.5f, 0.18f, 0.5f), gold);
                PlacePlant("StarSeed", t, new Vector3(0f, 1.15f, 0f), 0.9f);
                CreateLight("TrophyLight", t, new Vector3(0f, 1.8f, 0f), LightType.Point, new Color(1f, 0.85f, 0.5f), 300f, 1f, 3f);
                AddWorldLabel(t, new Vector3(0f, 2.2f, 0f), "GOLDEN TROPHY POT: The Great Galactic Bloom", new Color(1f, 0.85f, 0.4f), 8f);
            });
        }
    }
}
