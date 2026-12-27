using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BloomBeyond.Explore;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;
using P = BloomBeyond.EditorTools.PlanetKit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds Chapter 2's four third-person planet stages (the Verdant Reach). Same rules as chapter 1
    /// (PlanetBuilders): land, talk to the locals, do the planet's objective (3 of something), which opens the
    /// boss gate. One story fight per planet behind a fight door unlocks the last objective. 25 coins per planet
    /// (10 in the finale) and 3 hidden star-shards each. Gaps stay under 2 m (jump: ~2.3 m up, 4.5 m across)
    /// unless they hide a shard.
    ///
    ///   2-1 Coralume        glowing reef atoll at night      find 3 Moon Pearls          Captain Clawdette
    ///   2-2 Frostveil       floating snow islands, aurora    smash 3 ice prisons         Rimefang
    ///   2-3 Clockwood       a clockwork forest glade         ring 3 clock bells          Tick-Tock Mantis
    ///   2F  Withered Crown  inside the dying world-tree      plant 3 Verdant Seeds       the Wilt King
    /// </summary>
    internal static class Chapter2Planets
    {
        public const string Path21 = Root + "/Scenes/Planets/Planet_2-1_Coralume.unity";
        public const string Path22 = Root + "/Scenes/Planets/Planet_2-2_Frostveil.unity";
        public const string Path23 = Root + "/Scenes/Planets/Planet_2-3_Clockwood.unity";
        public const string Path2F = Root + "/Scenes/Planets/Planet_2F_WitheredCrown.unity";

        private static readonly Color ReefBlue = new Color(0.45f, 0.9f, 1f);
        private static readonly Color MothLilac = new Color(0.82f, 0.75f, 1f);
        private static readonly Color BrassGold = new Color(1f, 0.78f, 0.4f);
        private static readonly Color CrowGold = new Color(1f, 0.85f, 0.4f);

        private static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>Re-colours every villager under 'root' whose body has a part called 'marker' (Beak = bird, Belly = frog).</summary>
        private static void TintVillagers(Transform root, string marker, string look, Color skin, Color cloth, Color trim, params string[] skip)
        {
            foreach (TalkNpc npc in root.GetComponentsInChildren<TalkNpc>(true))
            {
                if (System.Array.IndexOf(skip, npc.name) >= 0) continue;
                bool match = false;
                foreach (Transform t in npc.GetComponentsInChildren<Transform>(true)) if (t.name == marker) { match = true; break; }
                if (match) P.Tint(npc, look, skin, cloth, trim);
            }
        }

        // =====================================================================
        // Objective props (chapter 1's props with a new look and new words)
        // =====================================================================

        /// <summary>
        /// 2-1 and 2-2 share 1-1's island plan (landing, village, grove, far isle, west reef, east expansion isle), which
        /// used to overlap into one lumpy blob. Spread them out like 1-1 and join them with plank-and-rope bridges.
        /// </summary>
        private static void SpreadStandardIsles(Transform w, Material plank, Material rope, string[] oldBridges, params string[] skip)
        {
            Vector3 landing = Vector3.zero, village = new Vector3(0f, 0f, 27f), grove = new Vector3(22f, 0f, 32f);
            Vector3 farIsle = new Vector3(0f, 0f, 50f), east = new Vector3(24f, 0f, -7f);
            var all = new List<string>(skip); all.AddRange(oldBridges);
            IslandLayout.Spread(w, new[]
            {
                new IslandLayout.Region(landing, 9f, landing),
                new IslandLayout.Region(new Vector3(0f, 0f, 20f), 10f, village),
                new IslandLayout.Region(new Vector3(15f, 0f, 20f), 6f, grove),
                new IslandLayout.Region(new Vector3(0f, 0f, 37f), 6.5f, farIsle),
                new IslandLayout.Region(new Vector3(-27f, 0f, -2f), 4f, new Vector3(-27f, 0f, -2f)),
                new IslandLayout.Region(new Vector3(21f, 0f, -5f), 6.5f, east),
            }, all.ToArray());
            foreach (string b in oldBridges)
                foreach (Transform t in w.GetComponentsInChildren<Transform>(true))
                    if (t != null && t.name == b) Object.DestroyImmediate(t.gameObject);
            P.BridgeBetween("Bridge", w, landing, 9f, village, 10f, 2.4f, plank, rope);
            P.BridgeBetween("Bridge 2", w, village, 10f, farIsle, 6.5f, 2.4f, plank, rope);
            P.BridgeBetween("Grove Bridge", w, village, 10f, grove, 6f, 2.2f, plank, rope);
            P.BridgeBetween("East Bridge", w, landing, 9f, east, 6.5f, 2.2f, plank, rope);
            P.CoinLine(w, IslandLayout.RimToward(village, 10f, grove, -1.5f) + Vector3.up * 0.9f, IslandLayout.RimToward(grove, 6f, village, -1.5f) + Vector3.up * 0.9f, 3);
            P.CoinLine(w, IslandLayout.RimToward(landing, 9f, east, -1.5f) + Vector3.up * 0.9f, IslandLayout.RimToward(east, 6.5f, landing, -1.5f) + Vector3.up * 0.9f, 3);
        }

        private static void Edit(Component c, System.Action<SerializedObject> edit)
        {
            var so = new SerializedObject(c);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Relabel(GameObject root, string text, Color color)
        {
            WorldLabel l = root.GetComponentInChildren<WorldLabel>();
            if (l == null) return;
            l.Text = text;
            l.Color = color;
            EditorUtility.SetDirty(l);
        }

        /// <summary>A Moon Pearl in an open clam (Coralume). Touch it to pick it up.</summary>
        private static GameObject MoonPearl(Transform parent, Vector3 pos)
        {
            var root = Empty("Moon Pearl", parent, pos);
            Add<QuestPickup>(root, so => { Prop(so, "message").stringValue = "Moon Pearl found!"; Prop(so, "trellisKey").stringValue = ""; });
            var spin = Empty("Spin", root.transform, Vector3.zero);
            Add<FloatBob>(spin, so => { Prop(so, "spinDegreesPerSecond").floatValue = 35f; Prop(so, "height").floatValue = 0.15f; });
            Material shell = Mat("Reef_Clam", new Color(0.95f, 0.75f, 0.8f), 0.5f);
            Material pearl = Glow("Reef_MoonPearl", new Color(2.2f, 2.3f, 2.8f));
            Rot(Prim(PrimitiveType.Sphere, "Clam Bottom", spin.transform, new Vector3(0f, -0.25f, 0f), new Vector3(0.9f, 0.22f, 0.8f), shell), 0f, 0f, 0f);
            Rot(Prim(PrimitiveType.Sphere, "Clam Top", spin.transform, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.9f, 0.2f, 0.8f), shell), -55f, 0f, 0f);
            NoShadow(Prim(PrimitiveType.Sphere, "Pearl", spin.transform, new Vector3(0f, -0.05f, -0.05f), Vector3.one * 0.42f, pearl));
            CreateLight("Pearl Light", root.transform, Vector3.zero, LightType.Point, new Color(0.7f, 0.85f, 1f), 3f, 6f);
            P.Label(root.transform, new Vector3(0f, 1f, 0f), "Moon pearl", ReefBlue, 14f);
            return root;
        }

        /// <summary>A Snow Moth frozen in black ice (Frostveil). Press E a few times to smash it free.</summary>
        private static GameObject IcePrison(Transform parent, Vector3 pos, string saveId)
        {
            GameObject root = P.Boulder(parent, pos, 1.8f, "Ice prison", saveId);
            root.name = "Ice Prison";
            Edit(root.GetComponent<Breakable>(), so =>
            {
                Prop(so, "prompt").stringValue = "[E] Smash the ice prison";
                Prop(so, "message").stringValue = "Snow Moth freed!";
            });
            Transform visual = root.transform.Find("Visual");
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            Material ice = Mat("Frost_PrisonIce", new Color(0.25f, 0.35f, 0.5f), 0.95f, new Color(0.05f, 0.12f, 0.25f));
            Material crack = Glow("Frost_PrisonCrack", new Color(0.9f, 1.8f, 3f));
            Rot(Prim(PrimitiveType.Cube, "Ice Block", visual, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 1.7f, 1.5f), ice), 0f, 20f, 0f);
            Rot(Prim(PrimitiveType.Cube, "Ice Shard", visual, new Vector3(0.6f, 1.5f, 0.2f), new Vector3(0.5f, 1.1f, 0.5f), ice), 10f, 45f, -20f);
            Rot(Prim(PrimitiveType.Cube, "Ice Shard", visual, new Vector3(-0.55f, 1.3f, -0.3f), new Vector3(0.4f, 0.9f, 0.4f), ice), -10f, 30f, 25f);
            for (int i = 0; i < 4; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Crack", visual, Quaternion.Euler(0f, 20f + i * 90f, 0f) * new Vector3(0f, 0.9f, -0.77f), new Vector3(0.06f, 1.1f, 0.04f), crack), 0f, 20f + i * 90f, 20f - i * 12f));
            // The moth inside, wings folded.
            NoShadow(Prim(PrimitiveType.Sphere, "Frozen Moth", visual, new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 0.7f, 0.4f), Mat("Frost_FrozenMoth", new Color(0.7f, 0.62f, 0.9f), 0.3f)));
            Relabel(root, "Ice prison  (E to smash)", new Color(0.75f, 0.9f, 1f));
            return root;
        }

        /// <summary>A great clock bell on a brass frame (Clockwood). Ring it with E.</summary>
        private static GameObject ClockBell(Transform parent, Vector3 pos, float yaw, float[] melody)
        {
            GameObject root = P.WindChime(parent, pos, yaw, melody);
            root.name = "Clock Bell";
            Edit(root.GetComponent<Chime>(), so =>
            {
                Prop(so, "prompt").stringValue = "[E] Ring the clock bell";
                Prop(so, "message").stringValue = "Clock bell rung! Tick... tock...";
            });
            Material brass = Mat("Mantis_Brass", new Color(0.85f, 0.62f, 0.25f), 0.85f, null, 0.9f);
            Material face = Mat("Mantis_ClockFace", new Color(0.96f, 0.93f, 0.82f), 0.4f);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                if (r.name == "Post" || r.name == "Beam") r.sharedMaterial = brass;
            // A little clock face on top of the frame.
            Rot(Prim(PrimitiveType.Cylinder, "Bell Clock", root.transform, new Vector3(0f, 3.55f, 0f), new Vector3(0.8f, 0.05f, 0.8f), face), 90f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Bell Clock Rim", root.transform, new Vector3(0f, 3.55f, 0.03f), new Vector3(0.9f, 0.04f, 0.9f), brass), 90f, 0f, 0f);
            Relabel(root, "Clock bell  (E to ring)", BrassGold);
            return root;
        }

        /// <summary>A root-bed for a Verdant Seed (the Withered Crown). Plant a seed with E.</summary>
        private static GameObject SeedBed(Transform parent, Vector3 pos)
        {
            GameObject root = P.Pedestal(parent, pos);
            root.name = "Seed Root-Bed";
            var ped = root.GetComponent<CorePedestal>();
            var so = new SerializedObject(ped);
            Object oldCore = Prop(so, "coreVisual").objectReferenceValue;
            if (oldCore is GameObject g) Object.DestroyImmediate(g);
            GameObject seed = Chapter2Models.BuildVerdantSeed(root.transform, new Vector3(0f, 2.4f, 0f), 1.1f);
            Prop(so, "coreVisual").objectReferenceValue = seed;
            Prop(so, "prompt").stringValue = "[E] Plant a Verdant Seed";
            Prop(so, "message").stringValue = "Verdant Seed planted!";
            Prop(so, "powerCoreArt").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            Material bark = Mat("Crown_Heartwood", new Color(0.5f, 0.36f, 0.24f), 0.35f);
            Material moss = Mat("Crown_Moss", new Color(0.3f, 0.5f, 0.25f), 0.2f);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                if (r.name == "Base" || r.name == "Column") r.sharedMaterial = bark;
                else if (r.name == "Top") r.sharedMaterial = moss;
            Light glow = root.GetComponentInChildren<Light>();
            if (glow != null) glow.color = new Color(0.6f, 1f, 0.5f);
            Relabel(root, "Root-bed", new Color(0.6f, 1f, 0.5f));
            return root;
        }

        // =====================================================================
        // 2-1  CORALUME: a glowing reef atoll at night. Objective: find the 3 Moon Pearls.
        //
        //   (west reef C) ~clam pads~ (landing atoll A) = bridge = (shell village B) = bridge = (wreck isle E)
        //                                                           (coral grove D to the east)
        // =====================================================================

        public static void BuildCoralume()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("2-1");
            Color sky = new Color(0.03f, 0.09f, 0.18f);
            ArenaKit.Lighting(sky, new Color(0.4f, 0.6f, 0.8f), new Color(0.22f, 0.36f, 0.48f), new Color(0.1f, 0.14f, 0.16f),
                              new Color(0.75f, 0.88f, 1f), 1.1f, new Vector3(45f, -30f, 0f), 30f, 120f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material sand = Mat("Reef_Sand", new Color(0.9f, 0.82f, 0.65f), 0.15f);
            Material reefRock = Mat("Reef_Rock", new Color(0.35f, 0.3f, 0.38f), 0.25f);
            Material water = Water("Reef_DeepWater", new Color(0.02f, 0.1f, 0.16f), new Color(0.12f, 0.38f, 0.5f), new Color(0.5f, 1.3f, 1.6f), 0.6f, 2.8f, 0.3f);
            Material plank = Mat("Reef_DeckPlank", new Color(0.45f, 0.3f, 0.2f), 0.2f);
            Material plankTop = Mat("Reef_DeckTop", new Color(0.62f, 0.45f, 0.3f), 0.3f);
            Material coral = Mat("Reef_CoralPink", new Color(1f, 0.45f, 0.55f), 0.4f, new Color(0.35f, 0.08f, 0.12f));
            Material coralBlue = Mat("Reef_CoralBlue", new Color(0.3f, 0.75f, 0.95f), 0.4f, new Color(0.05f, 0.25f, 0.4f));
            Material coralTopPink = Glow("Reef_CoralTopPink", new Color(1.8f, 0.6f, 1.0f));
            Material coralTopBlue = Glow("Reef_CoralTopBlue", new Color(0.5f, 1.6f, 2.2f));
            Material clam = Mat("Reef_Clam", new Color(0.95f, 0.75f, 0.8f), 0.5f);
            Material shellHouse = Mat("Reef_ShellHouse", new Color(0.98f, 0.85f, 0.75f), 0.45f);
            Material shellStripe = Mat("Reef_ShellStripe", new Color(0.9f, 0.5f, 0.45f), 0.45f);
            Material window = Glow("Reef_Window", new Color(0.8f, 1.6f, 2.2f));
            Material kelp = Mat("Reef_Kelp", new Color(0.25f, 0.55f, 0.35f), 0.3f);
            Material anemone = Glow("Reef_Anemone", new Color(2.2f, 0.9f, 1.6f));
            Material jelly = Glow("Reef_Jelly", new Color(1.2f, 0.8f, 2.4f));
            var rng = new System.Random(201);

            NoShadow(Prim(PrimitiveType.Cube, "Lagoon Water", w, new Vector3(0f, -0.55f, 15f), new Vector3(300f, 0.1f, 300f), water));
            P.Hazard(w, new Vector3(0f, -1.1f, 15f), new Vector3(300f, 0.8f, 300f), "Splash! The eels say hi. Back to the checkpoint!");

            P.Island("Landing Atoll Isle", w, Vector3.zero, 9f, sand, reefRock);
            P.Island("Shell Village Isle", w, new Vector3(0f, 0f, 20f), 10f, sand, reefRock);
            P.Island("Coral Grove Isle", w, new Vector3(15f, 0f, 20f), 6f, sand, reefRock);
            P.Island("West Reef Isle", w, new Vector3(-27f, 0f, -2f), 4f, sand, reefRock);
            P.Island("Wreck Isle", w, new Vector3(0f, 0f, 37f), 6.5f, sand, reefRock);
            P.Block("Plank Bridge", w, new Vector3(0f, 0.02f, 9.5f), new Vector3(2.2f, 0.3f, 4f), plankTop);
            P.Block("Plank Bridge 2", w, new Vector3(0f, 0.02f, 30.3f), new Vector3(2.2f, 0.3f, 3.6f), plankTop);

            // Giant clam shells west to the West Reef (pearl 1), plus a far clam with a star-shard.
            Vector3[] pads = { new Vector3(-12.4f, 0.05f, 0.5f), new Vector3(-16.4f, 0.05f, 2.2f), new Vector3(-20.4f, 0.05f, 1.5f) };
            foreach (Vector3 p in pads)
            {
                P.Disc("Clam Pad", w, p, 1.4f, 0.2f, clam);
                NoShadow(Prim(PrimitiveType.Sphere, "Clam Pearl", w, p + new Vector3(0.8f, 0.12f, 0.5f), Vector3.one * 0.25f, window));
                P.Coin(w, p + Vector3.up * 1.2f);
            }
            Vector3 farPad = new Vector3(-22.8f, 0.05f, 5.6f);
            P.Disc("Far Clam Pad", w, farPad, 1.1f, 0.2f, clam);
            P.Shard(w, farPad + Vector3.up * 1.1f);
            P.Solid(PrimitiveType.Cylinder, "Coral Stump", w, new Vector3(-27f, 0.4f, -3f), new Vector3(1.4f, 0.4f, 1.4f), coral);
            MoonPearl(w, new Vector3(-27f, 1.6f, -3f));

            // The great coral climb in the grove (pearl 2 on top, a shard above that).
            (Vector3 top, float r, bool pink)[] spires =
            {
                (new Vector3(12.5f, 1.4f, 22f), 2.0f, false), (new Vector3(15.5f, 2.8f, 25.5f), 1.8f, true),
                (new Vector3(19f, 4.2f, 23f), 1.8f, false), (new Vector3(18f, 5.6f, 18.8f), 1.8f, true),
                (new Vector3(14.5f, 7.0f, 16.5f), 2.2f, false), (new Vector3(11f, 8.2f, 14f), 1.2f, true),
            };
            for (int i = 0; i < spires.Length; i++)
            {
                var (top, r, pink) = spires[i];
                P.Solid(PrimitiveType.Cylinder, "Coral Trunk", w, new Vector3(top.x, top.y / 2f - 0.2f, top.z), new Vector3(0.6f, top.y / 2f, 0.6f), pink ? coral : coralBlue);
                P.Disc("Coral Shelf", w, top, r, 0.3f, pink ? coralTopPink : coralTopBlue);
                for (int k = 0; k < 3; k++)
                    NoShadow(Rot(Prim(PrimitiveType.Capsule, "Coral Finger", w, top + new Vector3(Mathf.Cos(k * 2.1f + i) * r * 0.7f, -0.6f, Mathf.Sin(k * 2.1f + i) * r * 0.7f),
                        new Vector3(0.25f, 0.6f, 0.25f), pink ? coral : coralBlue), Mathf.Sin(k + i) * 25f, 0f, Mathf.Cos(k + i) * 25f));
                if (i < 4) P.Coin(w, top + Vector3.up * 1.0f);
            }
            MoonPearl(w, spires[4].top + Vector3.up * 0.9f);
            P.Shard(w, spires[5].top + Vector3.up * 1.0f);

            // The shell village: spiral shell houses round a pearl fountain (it lights up once the pearls are home).
            Vector3[] huts = { new Vector3(-5f, 0f, 22f), new Vector3(6.5f, 0f, 25f), new Vector3(-6.5f, 0f, 14.5f), new Vector3(6f, 0f, 14f) };
            foreach (Vector3 h in huts)
            {
                // The modeled conch cottage (Kit_Reef House), door turned to the fountain; primitives only as a fallback.
                Vector3 face = (new Vector3(0f, 0f, 20f) - h).normalized;
                GameObject conch = EnvironmentDresser.PlaceKitPiece("Reef", "House", 0, w, h, Mathf.Atan2(-face.x, -face.z) * Mathf.Rad2Deg, 0.9f);
                if (conch != null)
                {
                    conch.name = "Shell House";
                    var hc = conch.AddComponent<CapsuleCollider>();
                    hc.center = new Vector3(0f, 1.6f, 0f); hc.radius = 1.45f; hc.height = 3.6f;
                    continue;
                }
                P.Solid(PrimitiveType.Sphere, "Shell House", w, h + Vector3.up * 1.1f, new Vector3(3f, 2.6f, 3f), shellHouse);
                for (int k = 0; k < 3; k++)
                    Prim(PrimitiveType.Sphere, "Shell Spiral", w, h + new Vector3(0f, 2.3f + k * 0.5f, 0f), Vector3.one * (1.8f - k * 0.5f), k % 2 == 0 ? shellStripe : shellHouse);
                Vector3 toCenter = (new Vector3(0f, 0f, 20f) - h).normalized;
                NoShadow(Prim(PrimitiveType.Sphere, "Window", w, h + Vector3.up * 1.2f + toCenter * 1.42f, new Vector3(0.5f, 0.6f, 0.5f), window));
            }
            P.Solid(PrimitiveType.Cylinder, "Pearl Fountain", w, new Vector3(0f, 0.4f, 20f), new Vector3(2.4f, 0.4f, 2.4f), reefRock);
            var lit = Empty("Glowing Reef (after the objective)", w, Vector3.zero);
            NoShadow(Prim(PrimitiveType.Sphere, "Fountain Pearl", lit.transform, new Vector3(0f, 1.6f, 20f), Vector3.one * 0.9f, Glow("Reef_MoonPearl", new Color(2.2f, 2.3f, 2.8f))));
            CreateLight("Fountain Light", lit.transform, new Vector3(0f, 1.8f, 20f), LightType.Point, new Color(0.6f, 0.85f, 1f), 5f, 16f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 4.5f, 0f, 20f + Mathf.Sin(a) * 4.5f);
                NoShadow(Prim(PrimitiveType.Sphere, "Lit Anemone", lit.transform, p + Vector3.up * 0.3f, new Vector3(0.6f, 0.4f, 0.6f), anemone));
            }
            P.Shard(w, new Vector3(-6.5f, 0.9f, 26.5f));   // Hidden behind a shell house.

            // Wreck Isle: rock steps up to pearl 3 (in the pirates' cage), the Bilge Grotto door, and Clawdette's wreck.
            P.Block("Reef Step", w, new Vector3(4.5f, 0.9f, 35f), new Vector3(1.6f, 0.9f, 1.6f), reefRock);
            P.Block("Reef Step", w, new Vector3(5.5f, 1.8f, 37.5f), new Vector3(1.6f, 1.8f, 1.6f), reefRock);
            P.Block("Reef Step", w, new Vector3(4.3f, 2.7f, 40f), new Vector3(1.6f, 2.7f, 1.6f), reefRock);
            MoonPearl(w, new Vector3(4.3f, 3.6f, 40f));
            GameObject pirateCage = P.Cage(w, "Pirate Cage (until the grotto is won)", new Vector3(4.3f, 2.7f, 40f), 0.95f, 1.9f, Glow("Reef_CageBars", new Color(0.6f, 1.6f, 2.4f)), "Locked by the pirates");
            P.FightDoor(w, new Vector3(-3.6f, 0f, 35.5f), 0f, Chapter2Fights.Grotto.Scene, "Dive into the Bilge Grotto", Chapter2Fights.GrottoFlag,
                        "THE BILGE GROTTO", plank, Glow("Reef_GrottoGlow", new Color(0.6f, 1.8f, 2.6f)), pirateCage);
            P.ReturnSpawn(w, Chapter2Fights.Grotto.ReturnSpawn, new Vector3(0f, 0.1f, 33.6f), 180f);
            // The wreck: a tilted hull with a mast; the gangplank is pulled up until the pearls are found.
            var hull = P.Solid(PrimitiveType.Capsule, "Wreck Hull", w, new Vector3(0f, 2f, 43.5f), new Vector3(5f, 4f, 3.5f), plank, new Vector3(0f, 0f, 90f));
            Object.DestroyImmediate(hull.GetComponent<MeshCollider>());
            P.Block("Wreck Back", w, new Vector3(0f, 4.5f, 44f), new Vector3(6f, 4.5f, 3f), plank);
            Prim(PrimitiveType.Cylinder, "Wreck Mast", w, new Vector3(-1f, 7f, 44f), new Vector3(0.4f, 5f, 0.4f), plank);
            Rot(Prim(PrimitiveType.Cube, "Pirate Flag", w, new Vector3(0.2f, 10.5f, 44f), new Vector3(2.2f, 1.4f, 0.05f), Mat("Reef_PirateFlag", new Color(0.1f, 0.1f, 0.14f), 0.2f)), 0f, 0f, -5f);
            NoShadow(Prim(PrimitiveType.Sphere, "Hull Breach", w, new Vector3(0f, 1.9f, 41.5f), new Vector3(3.4f, 3.4f, 0.4f), Mat("Reef_HullDark", new Color(0.02f, 0.03f, 0.05f), 0f)));
            var gangplank = Empty("Raised Gangplank (sealed)", w, new Vector3(0f, 0f, 39.8f));
            var gc = gangplank.AddComponent<BoxCollider>();
            gc.center = new Vector3(0f, 1.6f, 0f);
            gc.size = new Vector3(4.6f, 3.2f, 0.8f);
            for (int i = 0; i < 5; i++)
                Rot(Prim(PrimitiveType.Cube, "Barricade Plank", gangplank.transform, new Vector3(0f, 0.4f + i * 0.65f, 0f), new Vector3(4.4f, 0.4f, 0.2f), plankTop), 0f, 0f, (i % 2 == 0 ? 6f : -6f));
            P.Gate(w, new Vector3(0f, 0f, 39.2f), 0f, "Arena_2-1_Clawdette", "Board Clawdette's flagship", "The gangplank is up... Find the 3 Moon Pearls first.",
                   "CLAWDETTE'S FLAGSHIP", Hud.Coral);

            // Decor: kelp, anemones, floating jellyfish, far coral towers, the moon.
            for (int i = 0; i < 24; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 c = i % 3 == 0 ? Vector3.zero : i % 3 == 1 ? new Vector3(0f, 0f, 20f) : new Vector3(0f, 0f, 37f);
                float r = i % 3 == 1 ? 9.6f : i % 3 == 0 ? 8.6f : 6.1f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (i % 2 == 0) Prim(PrimitiveType.Capsule, "Kelp", w, p + Vector3.up * 0.6f, new Vector3(0.12f, 0.6f + (float)rng.NextDouble() * 0.4f, 0.12f), kelp);
                else NoShadow(Prim(PrimitiveType.Sphere, "Tiny Anemone", w, p + Vector3.up * 0.15f, new Vector3(0.35f, 0.2f, 0.35f), anemone));
            }
            // A few big jellyfish drifting high and well out past the islands (not a cloud of them over everyone's head).
            for (int i = 0; i < 6; i++)
            {
                float ja = i / 6f * Mathf.PI * 2f + 0.4f;
                var j = Empty("Sky Jellyfish", w, new Vector3(Mathf.Cos(ja) * 46f, Rnd(rng, 16f, 24f), 22f + Mathf.Sin(ja) * 46f));
                j.transform.localScale = Vector3.one * 2.2f;
                NoShadow(Prim(PrimitiveType.Sphere, "Bell", j.transform, Vector3.zero, new Vector3(1f, 0.6f, 1f) * Rnd(rng, 0.6f, 1.6f), jelly));
                for (int k = 0; k < 3; k++)
                    NoShadow(Prim(PrimitiveType.Cylinder, "Tendril", j.transform, new Vector3((k - 1) * 0.25f, -0.7f, 0f), new Vector3(0.05f, 0.6f, 0.05f), jelly));
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 60f, 0f, 20f + Mathf.Sin(a) * 60f);
                float h = 9f + (float)rng.NextDouble() * 9f;
                NoShadow(Prim(PrimitiveType.Capsule, "Far Coral Tower", w, p + Vector3.up * (h / 2f), new Vector3(3f, h / 2f, 3f), i % 2 == 0 ? coral : coralBlue));
                NoShadow(Prim(PrimitiveType.Sphere, "Far Coral Glow", w, p + Vector3.up * h, new Vector3(6f, 2.5f, 6f), i % 2 == 0 ? coralTopPink : coralTopBlue));
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Moon", w, new Vector3(-40f, 45f, 110f), Vector3.one * 16f, Glow("Reef_Moon", new Color(1.6f, 1.8f, 2.2f))));
            Particles("Glow Plankton", w, new Vector3(0f, 2.5f, 18f), ParticleGlow("FX_ReefBubble", new Color(0.8f, 1.6f, 2.4f)), new Vector3(50f, 5f, 50f), 14f, 6f, 0.15f, 0.25f, true);

            P.Checkpoint(w, new Vector3(1.5f, 0f, 13f), 0f);
            P.Checkpoint(w, new Vector3(10.5f, 0f, 18f), 60f);
            P.Checkpoint(w, new Vector3(-25.5f, 0f, -0.5f), 90f);
            P.Checkpoint(w, new Vector3(-1.8f, 0f, 33f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 0f), 5f, 8);
            P.CoinLine(w, new Vector3(0f, 0.9f, 8f), new Vector3(0f, 0.9f, 11f), 2);
            P.CoinLine(w, new Vector3(-1.5f, 0.8f, 16f), new Vector3(1.5f, 0.8f, 24f), 4);
            P.CoinLine(w, new Vector3(0f, 0.9f, 29.5f), new Vector3(0f, 0.9f, 31.5f), 2);
            P.CoinLine(w, new Vector3(-2f, 0.8f, 35f), new Vector3(2f, 0.8f, 35f), 2);

            // ---- Grogg's toll gate (pearl 2 is caged up on the coral until the Collector's Toll is won) ----
            Material tollGlow = Glow("Reef_TollGlow", new Color(1.4f, 2.4f, 1.0f));
            GameObject tollCage = P.Cage(w, "Toll Cage (until the Collector's Toll is won)", spires[4].top, 1.0f, 1.9f, tollGlow, "Grogg's toll cage");
            P.FightDoor(w, new Vector3(13.5f, 0f, 19.5f), 0f, Chapter2Fights.Toll.Scene, "Storm Grogg's toll gate", Chapter2Fights.TollFlag,
                        "THE COLLECTOR'S TOLL", plank, tollGlow, tollCage);
            P.ReturnSpawn(w, Chapter2Fights.Toll.ReturnSpawn, new Vector3(13.5f, 0.1f, 17.6f), 180f);
            P.Npc(Models.Species.Frog, w, new Vector3(10.6f, 0f, 20.6f), 120f, "Toll-Taker Wart", new Color(0.65f, 0.95f, 0.45f), new[]
            {
                "HALT! Toll gate of King Grogg, Royal Collector to the Wilt King! One pearl per person!",
                "The boss caged that pearl up on the big coral. Only way to open it is through the gate. Through US.",
                "...Psst. Between you and me, the boss hasn't slept in a week. Keeps muttering about 'what the King's really doing'.",
            }, null, new[] { "You flattened Snagtooth?! I'm, uh, on my lunch break. Forever." }, false, 0.75f);
            // ---- Side quest: the Tide Trial (Old Shellback on the landing atoll) ----
            Transform sq = Empty("Side Quest: The Tide Trial", w, Vector3.zero).transform;
            // (Turned to face the landing spot, so you see the arch face-on instead of a dark slab edge-on.)
            P.SideQuestDoor(sq, new Vector3(5.2f, 0f, -3.2f), 62f, Chapter2Fights.TideTrial.Scene, "Dive into the Tide Trial", "THE TIDE TRIAL  (side quest)", reefRock, coralTopBlue);
            P.ReturnSpawn(sq, Chapter2Fights.TideTrial.ReturnSpawn, new Vector3(3.6f, 0.1f, -4.05f), -118f);
            P.Npc(Models.Species.Frog, sq, new Vector3(7.4f, 0f, -0.8f), 230f, "Old Shellback", new Color(0.9f, 0.85f, 0.6f), new[]
            {
                "Eh? A sprout? Back in my day, every reef-guard had to win the Tide Trial before they wore the pearl.",
                "That pool down there. Three tides, and then the Tidemother herself. Big as a house. Twice as grumpy.",
                "Win it, and I'll give you my HEARTWOOD BARK. Tougher than any shell: one more heart for you.",
            }, null, new[] { "You beat the Tidemother! Wear that bark proudly, sprout. You can go back for a rematch any time." }, false, 0.9f);

            P.Ship(w, new Vector3(-5f, 0f, -5f), 30f);
            P.Npc(Models.Species.Frog, w, new Vector3(-3f, 0f, 4f), 160f, "Pip-Shell", ReefBlue, new[]
            {
                "Blub! A surface-walker! Welcome to Coralume. Normally the whole reef glows like a party.",
                "Captain Clawdette's pirates stole Queen Nacre's three Moon Pearls. Without them, the coral goes dark.",
                "They dropped them all over the atoll running back to their wreck. Find them, and the Queen will lower the gangplank!",
            }, new[] { "All three pearls! Go give that crab a pinch of her own medicine!" },
               new[] { "The reef is glowing again! I can see my own fins. Thank you!" });
            P.Npc(Models.Species.Frog, w, new Vector3(-8f, 0f, 1.8f), 270f, "Tidewhistle", ReefBlue, new[]
            {
                "The giant clams west of here lead to a little reef. I saw a pearl glinting on the coral stump!",
                "Hop clam to clam. Hold Space for a bigger jump. The lagoon is full of grumpy eels, so don't fall in.",
            }, null, new[] { "I taught the clams a song. They clap along. Sort of." }, false, 0.8f);
            P.Npc(Models.Species.Frog, w, new Vector3(0f, 0f, 22.5f), 180f, "Queen Nacre", Hud.Gold, new[]
            {
                "Welcome, Botanist. I am Nacre, queen of the reef. My Moon Pearls are its light, and Clawdette took them all.",
                "One fell on the western reef, one atop the great coral in the grove, one on the rocks by her wreck.",
                "That last one her crew have caged. The key is down in their Bilge Grotto, beneath the wreck isle.",
                "And beware: Clawdette did not do this alone. A king in a crown of dead branches paid her to darken us.",
            }, new[]
            {
                "The pearls are home, and so is the light. The gangplank is down: her flagship lies north.",
                "In battle, punch her bubbles back. Jump her shell spin. And when the tide rises, jump the waves!",
            }, new[] { "The reef glows again. Carry that Verdant Seed well. It's warmer than any pearl." }, false, 1.25f);
            P.Npc(Models.Species.Frog, w, new Vector3(-5.6f, 0f, 33.2f), 40f, "Lookout Kelpie", ReefBlue, new[]
            {
                "Shh! See the hatch by the wreck? That's the pirates' Bilge Grotto.",
                "They caged the last pearl up on those rocks. First Mate Barnacle has the key, and he does NOT share.",
            }, null, new[] { "You cleared the whole grotto?! Barnacle's going to be scrubbing decks for a year." }, false, 0.8f);
            P.Npc(Models.Species.Frog, w, new Vector3(11f, 0f, 23.5f), 220f, "Coralie", ReefBlue, new[]
            {
                "I climbed the big coral all the way to the top once! There's a pearl up there.",
                "...And a sparkly star-shard even higher. I'm saving it for you. Mostly because I can't reach it.",
            }, null, null, false, 0.65f);
            // Coralume's frogs are reef frogs: sea-blue skin, coral sashes, pearl trim (the toad collectors keep their green).
            TintVillagers(w, "Belly", "ReefFrog", new Color(0.32f, 0.62f, 0.78f), new Color(1f, 0.48f, 0.5f), new Color(0.92f, 0.9f, 0.86f), "Toll-Taker Wart");

            Chapter2Extras.Coralume(w, sand, reefRock, plankTop);
            SpreadStandardIsles(w, plankTop, Mat("Reef_Rope", new Color(0.6f, 0.52f, 0.38f), 0.1f),
                                new[] { "Plank Bridge", "Plank Bridge 2", "Tidepool Bridge" }, "Clam Pad", "Far Clam Pad", "Sky Jellyfish");

            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -3f), 0f, -6f, sky);
            P.Stage("2-1", "Find the Moon Pearls", 3, "Queen Nacre lowers the gangplank. Clawdette's flagship is open, north over the bridges!",
                    player, new[] { gangplank }, new[] { lit }, new[]
                    {
                        "Coralume! A reef world... but the coral's barely glowing. Something's wrong here too.",
                        "Let's find the locals. Talk with E, bop critters by jumping on them.",
                    });
            P.Volume("Volume_Planet_2-1", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 14f, Contrast = 8f, PostExposure = 0.3f, Vignette = 0.25f });
            ArenaKit.Save(scene, Path21);
            Debug.Log($"[Bloom Beyond] 2-1: {P.Coins} coins, {P.Shards} shards");
        }

        // =====================================================================
        // 2-2  FROSTVEIL: snowy pine islands floating under the aurora. Objective: smash 3 ice prisons.
        //
        //   (west floe C) ~ice floes~ (landing snowfield A) = ice bridge = (moth village B) = ice bridge = (den isle E)
        //                                                                  (pine grove D to the east, ice pillars)
        // Falling off the islands = back to the last checkpoint.
        // =====================================================================

        public static void BuildFrostveil()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("2-2");
            Color sky = new Color(0.07f, 0.09f, 0.2f);
            ArenaKit.Lighting(sky, new Color(0.62f, 0.7f, 0.9f), new Color(0.45f, 0.5f, 0.65f), new Color(0.3f, 0.32f, 0.4f),
                              new Color(0.85f, 0.9f, 1f), 1.15f, new Vector3(40f, 25f, 0f), 30f, 130f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material snow = Mat("Frost_Snow", new Color(0.92f, 0.94f, 0.98f), 0.15f);
            Material rock = Mat("Frost_Rock", new Color(0.4f, 0.45f, 0.55f), 0.2f);
            Material ice = Mat("Frost_LakeIceTop", new Color(0.75f, 0.88f, 0.96f), 0.95f);
            Material iceDeep = Mat("Frost_LakeIce", new Color(0.55f, 0.72f, 0.85f), 0.95f, new Color(0.04f, 0.08f, 0.14f));
            Material pine = Mat("Frost_Pine", new Color(0.12f, 0.3f, 0.28f), 0.2f);
            Material bark = Mat("Frost_Bark", new Color(0.3f, 0.22f, 0.18f), 0.15f);
            Material lampGlow = Glow("Frost_MothLamp", new Color(2.6f, 2.0f, 1.0f));
            Material dimLamp = Mat("Frost_DimLamp", new Color(0.3f, 0.3f, 0.35f), 0.6f);
            Material tent = Mat("Frost_MothTent", new Color(0.72f, 0.65f, 0.9f), 0.2f);
            Material tentTrim = Mat("Frost_MothTentTrim", new Color(0.95f, 0.9f, 1f), 0.2f);
            var rng = new System.Random(202);

            P.Island("Landing Snowfield Isle", w, Vector3.zero, 9f, snow, rock, 1.2f);
            P.Island("Moth Village Isle", w, new Vector3(0f, 0f, 20f), 10f, snow, rock, 1.2f);
            P.Island("Pine Grove Isle", w, new Vector3(15f, 0f, 20f), 6f, snow, rock, 1.2f);
            P.Island("West Floe Isle", w, new Vector3(-27f, 0f, -2f), 4f, snow, rock, 1.2f);
            P.Island("Den Isle", w, new Vector3(0f, 0f, 37f), 6.5f, snow, rock, 1.2f);
            P.Block("Ice Bridge", w, new Vector3(0f, 0.02f, 9.5f), new Vector3(2.2f, 0.3f, 4f), ice);
            P.Block("Ice Bridge 2", w, new Vector3(0f, 0.02f, 30.3f), new Vector3(2.2f, 0.3f, 3.6f), ice);

            // Drifting ice floes west to the West Floe (prison 1), and a far floe with a star-shard.
            Vector3[] floes = { new Vector3(-12.4f, 0.05f, 0.5f), new Vector3(-16.4f, 0.05f, 2.2f), new Vector3(-20.4f, 0.05f, 1.5f) };
            foreach (Vector3 p in floes)
            {
                P.Disc("Ice Stepping Stone", w, p, 1.4f, 0.3f, ice);
                NoShadow(Prim(PrimitiveType.Sphere, "Floe Underside", w, p + Vector3.down * 0.5f, new Vector3(2.4f, 1f, 2.4f), iceDeep));
                P.Coin(w, p + Vector3.up * 1.2f);
            }
            Vector3 farFloe = new Vector3(-22.8f, 0.05f, 5.6f);
            P.Disc("Far Ice Stepping Stone", w, farFloe, 1.1f, 0.3f, ice);
            P.Shard(w, farFloe + Vector3.up * 1.1f);
            IcePrison(w, new Vector3(-27f, 0f, -3f), "2-2:prison1");

            // The ice pillar climb in the pine grove (prison 2 on top, a shard above that).
            (Vector3 top, float r)[] pillars =
            {
                (new Vector3(12.5f, 1.4f, 22f), 2.0f), (new Vector3(15.5f, 2.8f, 25.5f), 1.8f),
                (new Vector3(19f, 4.2f, 23f), 1.8f), (new Vector3(18f, 5.6f, 18.8f), 1.8f),
                (new Vector3(14.5f, 7.0f, 16.5f), 2.2f), (new Vector3(11f, 8.2f, 14f), 1.2f),
            };
            for (int i = 0; i < pillars.Length; i++)
            {
                var (top, r) = pillars[i];
                P.Solid(PrimitiveType.Cylinder, "Ice Pillar", w, new Vector3(top.x, top.y / 2f - 0.2f, top.z), new Vector3(r * 0.8f, top.y / 2f, r * 0.8f), iceDeep);
                P.Disc("Ice Pillar Top", w, top, r, 0.3f, snow);
                if (i < 4) P.Coin(w, top + Vector3.up * 1.0f);
            }
            IcePrison(w, pillars[4].top + Vector3.down * 0.02f, "2-2:prison2");
            P.Shard(w, pillars[5].top + Vector3.up * 1.0f);

            // The moth village: lantern tents, and moth lamps (dark until the moths are free).
            Vector3[] tents = { new Vector3(-5f, 0f, 22f), new Vector3(6.5f, 0f, 25f), new Vector3(-6.5f, 0f, 14.5f), new Vector3(6f, 0f, 14f) };
            foreach (Vector3 h in tents)
            {
                // The modeled silk cocoon hut (Kit_Frost House), door turned to the square; primitives only as a fallback.
                Vector3 face = (new Vector3(0f, 0f, 20f) - h).normalized;
                GameObject cocoon = EnvironmentDresser.PlaceKitPiece("Frost", "House", 0, w, h, Mathf.Atan2(-face.x, -face.z) * Mathf.Rad2Deg, 0.85f);
                if (cocoon != null)
                {
                    cocoon.name = "Moth Tent";
                    var tc = cocoon.AddComponent<CapsuleCollider>();
                    tc.center = new Vector3(0f, 1.5f, 0f); tc.radius = 1.3f; tc.height = 3.2f;
                    continue;
                }
                P.Solid(PrimitiveType.Capsule, "Moth Tent", w, h + Vector3.up * 1.3f, new Vector3(2.6f, 1.4f, 2.6f), tent);
                Prim(PrimitiveType.Cylinder, "Tent Trim", w, h + Vector3.up * 0.5f, new Vector3(2.7f, 0.1f, 2.7f), tentTrim);
                Prim(PrimitiveType.Cylinder, "Tent Pole", w, h + Vector3.up * 3f, new Vector3(0.08f, 0.6f, 0.08f), bark);
            }
            var litLamps = Empty("Moth Lamps (after the objective)", w, Vector3.zero);
            Vector3[] posts = { new Vector3(-2.2f, 0f, 12f), new Vector3(2.2f, 0f, 12f), new Vector3(-2.2f, 0f, 28f), new Vector3(2.2f, 0f, 28f), new Vector3(-3f, 0f, 20f), new Vector3(3f, 0f, 18f) };
            foreach (Vector3 p in posts)
            {
                P.Solid(PrimitiveType.Cylinder, "Lamp Post", w, p + Vector3.up * 1.2f, new Vector3(0.14f, 1.2f, 0.14f), bark);
                NoShadow(Prim(PrimitiveType.Sphere, "Dark Lamp", w, p + Vector3.up * 2.55f, new Vector3(0.38f, 0.45f, 0.38f), dimLamp));
                NoShadow(Prim(PrimitiveType.Sphere, "Moth Lamp", litLamps.transform, p + Vector3.up * 2.55f, new Vector3(0.42f, 0.5f, 0.42f), lampGlow));
                CreateLight("Lamp Light", litLamps.transform, p + Vector3.up * 2.55f, LightType.Point, new Color(1f, 0.85f, 0.55f), 3f, 8f);
            }
            P.Shard(w, new Vector3(-6.5f, 0.9f, 26.5f));   // Behind a tent.

            // Den Isle: rock steps up to prison 3 (in a frost cage), the Howling Den door, and Rimefang's cave.
            P.Block("Rock Step", w, new Vector3(4.5f, 0.9f, 35f), new Vector3(1.6f, 0.9f, 1.6f), rock);
            P.Block("Rock Step", w, new Vector3(5.5f, 1.8f, 37.5f), new Vector3(1.6f, 1.8f, 1.6f), rock);
            P.Block("Rock Step", w, new Vector3(4.3f, 2.7f, 40f), new Vector3(1.6f, 2.7f, 1.6f), rock);
            IcePrison(w, new Vector3(4.3f, 2.7f, 40f), "2-2:prison3");
            GameObject frostCage = P.Cage(w, "Frost Cage (until the den is won)", new Vector3(4.3f, 2.7f, 40f), 1.1f, 2.3f, Glow("Frost_CageBars", new Color(1f, 1.8f, 3f)), "Frost cage");
            P.FightDoor(w, new Vector3(-3.6f, 0f, 35.5f), 0f, Chapter2Fights.Den.Scene, "Enter the Howling Den", Chapter2Fights.DenFlag,
                        "THE HOWLING DEN", rock, Glow("Frost_DenGlow", new Color(1f, 1.8f, 3f)), frostCage);
            P.ReturnSpawn(w, Chapter2Fights.Den.ReturnSpawn, new Vector3(0f, 0.1f, 33.6f), 180f);
            P.Block("Cave Mound", w, new Vector3(0f, 5f, 43f), new Vector3(7f, 5f, 4f), rock);
            NoShadow(Prim(PrimitiveType.Sphere, "Cave Mouth", w, new Vector3(0f, 1.9f, 40.9f), new Vector3(3.6f, 3.6f, 0.4f), Mat("Frost_CaveDark", new Color(0.02f, 0.03f, 0.06f), 0f)));
            for (int i = 0; i < 5; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Cave Icicle", w, new Vector3(-1.6f + i * 0.8f, 3.6f, 40.7f), new Vector3(0.25f, 0.8f + (i % 2) * 0.4f, 0.25f), ice), 0f, 45f, 0f));
            var iceWall = Empty("Ice Wall (sealed)", w, new Vector3(0f, 0f, 40.2f));
            var ic = iceWall.AddComponent<BoxCollider>();
            ic.center = new Vector3(0f, 1.6f, 0f);
            ic.size = new Vector3(4.6f, 3.2f, 0.8f);
            Prim(PrimitiveType.Cube, "Ice Slab", iceWall.transform, new Vector3(0f, 1.6f, 0f), new Vector3(4.4f, 3.2f, 0.6f), iceDeep);
            NoShadow(Prim(PrimitiveType.Sphere, "Wolf Sigil", iceWall.transform, new Vector3(0f, 1.8f, -0.35f), new Vector3(1.2f, 1.2f, 0.1f), Glow("Frost_Crack", new Color(0.8f, 1.6f, 2.6f))));
            P.Gate(w, new Vector3(0f, 0f, 39.6f), 0f, "Arena_2-2_Rimefang", "Enter Rimefang's lair", "A wall of black ice... Free the 3 Snow Moths first.",
                   "RIMEFANG'S LAIR", Hud.Coral);

            // Decor: pines with snowcaps around the islands, snowmen, the aurora, far floating islands.
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 c = i % 3 == 0 ? Vector3.zero : i % 3 == 1 ? new Vector3(0f, 0f, 20f) : new Vector3(0f, 0f, 37f);
                float r = (i % 3 == 1 ? 9.3f : i % 3 == 0 ? 8.3f : 5.8f) - (float)rng.NextDouble() * 0.6f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Mathf.Abs(p.x) < 2.5f && Mathf.Abs(Mathf.Sin(a)) > 0.9f) continue;   // Keep the bridge ends clear.
                if (i % 4 == 3) { Prim(PrimitiveType.Sphere, "Snow Lump", w, p + Vector3.up * 0.15f, new Vector3(0.9f, 0.4f, 0.9f), snow); continue; }
                float h = 1.6f + (float)rng.NextDouble() * 1.6f;
                // A frosted Blender pine (Kit_Frost Prop); the old stacked-cube boughs only if the kit isn't exported.
                var tree = EnvironmentDresser.PlaceKitPiece("Frost", "Prop", i, w, p, i * 47f, h / 2.4f);
                if (tree != null)
                {
                    var trunk = tree.AddComponent<CapsuleCollider>();
                    trunk.center = new Vector3(0f, 0.8f, 0f); trunk.radius = 0.2f; trunk.height = 1.6f;
                    continue;
                }
                Prim(PrimitiveType.Cylinder, "Pine Trunk", w, p + Vector3.up * 0.3f, new Vector3(0.18f, 0.3f, 0.18f), bark);
                for (int k = 0; k < 2; k++)
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Pine Boughs", w, p + Vector3.up * (0.7f + k * h * 0.35f), new Vector3(h * (0.6f - k * 0.2f), h * 0.35f, h * (0.6f - k * 0.2f)), pine), 0f, 45f + k * 25f + i * 7f, 0f));
            }
            for (int i = 0; i < 5; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Aurora", w, new Vector3(-50f + i * 25f, 32f + (i % 2) * 5f, 90f), new Vector3(34f, 7f, 0.1f),
                    Glow("Frost_Aurora" + (i % 2), i % 2 == 0 ? new Color(0.4f, 2.2f, 1.2f) : new Color(1.2f, 0.6f, 2.2f))), 0f, 0f, (i - 2f) * 7f));
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 65f, Rnd(rng, -14f, 4f), 20f + Mathf.Sin(a) * 65f);
                NoShadow(Prim(PrimitiveType.Cylinder, "Far Snow Isle", w, p, new Vector3(14f, 1.2f, 14f), snow));
                NoShadow(Prim(PrimitiveType.Sphere, "Far Isle Rock", w, p + Vector3.down * 3f, new Vector3(13f, 7f, 13f), rock));
                for (int k = 0; k < 3; k++)
                    if (EnvironmentDresser.PlaceKitPiece("Frost", "Prop", i + k, w, p + new Vector3(-4f + k * 4f, 0.6f, (k - 1) * 2f), k * 70f, 2.2f, false) == null)
                        NoShadow(Rot(Prim(PrimitiveType.Cube, "Far Pine", w, p + new Vector3(-4f + k * 4f, 3f, (k - 1) * 2f), new Vector3(2.5f, 5f, 2.5f), pine), 0f, 45f, 0f));
            }
            Particles("Snowfall", w, new Vector3(0f, 12f, 18f), ParticleGlow("FX_Snowflake", new Color(1.4f, 1.5f, 1.7f)), new Vector3(60f, 2f, 60f), 30f, 8f, 0.08f, 0.16f, false);

            P.Checkpoint(w, new Vector3(1.5f, 0f, 13f), 0f);
            P.Checkpoint(w, new Vector3(10.5f, 0f, 18f), 60f);
            P.Checkpoint(w, new Vector3(-25.5f, 0f, -0.5f), 90f);
            P.Checkpoint(w, new Vector3(-1.8f, 0f, 33f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 0f), 5f, 8);
            P.CoinLine(w, new Vector3(0f, 0.9f, 8f), new Vector3(0f, 0.9f, 11f), 2);
            P.CoinLine(w, new Vector3(-1.5f, 0.8f, 16f), new Vector3(1.5f, 0.8f, 24f), 4);
            P.CoinLine(w, new Vector3(0f, 0.9f, 29.5f), new Vector3(0f, 0.9f, 31.5f), 2);
            P.CoinLine(w, new Vector3(-2f, 0.8f, 35f), new Vector3(2f, 0.8f, 35f), 2);

            // ---- The Black Ice Mine (prison 2 is locked in black ice up on the pillars until the mine is won) ----
            Material mineGlow = Glow("Frost_MineGlow", new Color(0.9f, 1.4f, 3.2f));
            GameObject mineCage = P.Cage(w, "Black-Ice Cage (until the Black Ice Mine is won)", pillars[4].top, 1.1f, 2.3f, mineGlow, "Black-ice cage");
            P.FightDoor(w, new Vector3(13.5f, 0f, 19.5f), 0f, Chapter2Fights.IceMine.Scene, "Climb down into the Black Ice Mine", Chapter2Fights.MineFlag,
                        "THE BLACK ICE MINE", rock, mineGlow, mineCage);
            P.ReturnSpawn(w, Chapter2Fights.IceMine.ReturnSpawn, new Vector3(12.4f, 0.1f, 17.8f), 180f);
            // ---- King Grogg's toll booth on the west floe (prison 1, until the Royal Collector is beaten) ----
            Material tollGlow = Glow("Frost_TollGlow", new Color(2.6f, 1.6f, 0.4f));
            GameObject tollCage = P.Cage(w, "Toll Cage (until the Royal Collector is beaten)", new Vector3(-27f, 0f, -3f), 1.1f, 2.3f, tollGlow, "The Royal Collector's toll");
            P.FightDoor(w, new Vector3(-28.6f, 0f, 0.2f), 0f, Chapter2Duels.CollectorScene, "Challenge King Grogg", Chapter2Fights.CollectorFlag,
                        "KING GROGG, THE ROYAL COLLECTOR", bark, tollGlow, tollCage);
            P.ReturnSpawn(w, Chapter2Duels.CollectorSpawn, new Vector3(-28.6f, 0.1f, -1.7f), 180f);
            P.Npc(Models.Species.Frog, w, new Vector3(-24.6f, 0f, 1.6f), 250f, "Toad Toll-Clerk", new Color(0.65f, 0.95f, 0.45f), new[]
            {
                "Name? Business? Lights to declare? Everything that glows on the floe pays the Royal Collector.",
                "That moth? Frozen in the ice. Taxed. Wisp, I think. Very glowy. Very taxable.",
                "The boss is in the booth. He says he's been waiting for you since the swamp. He's been practising his big entrance.",
            }, null, new[] { "The boss... LET you smash the ice? He's never let anything go. Ever." }, false, 0.75f);
            // ---- Side quest: the Aurora Trial (Skater Sleet on the landing snowfield) ----
            Transform sq = Empty("Side Quest: The Aurora Trial", w, Vector3.zero).transform;
            P.SideQuestDoor(sq, new Vector3(5.2f, 0f, -3.2f), 62f, Chapter2Fights.AuroraTrial.Scene, "Skate into the Aurora Trial", "THE AURORA TRIAL  (side quest)", rock,
                            Glow("Frost_Aurora0", new Color(0.4f, 2.2f, 1.2f)));
            P.ReturnSpawn(sq, Chapter2Fights.AuroraTrial.ReturnSpawn, new Vector3(3.6f, 0.1f, -4.05f), -118f);
            P.Npc(Models.Species.Moth, sq, new Vector3(7.4f, 0f, -0.8f), 230f, "Skater Sleet", MothLilac, new[]
            {
                "Wheee! Oh! Hi! I'm Sleet. I skate the Aurora Trial every winter. It's the HARDEST thing on Frostveil.",
                "Knights in ice plate, healers, lancers, and the Aurora Champion at the end. A hundred winters undefeated!",
                "Beat it and you get my pouch of FROSTBITE SEEDS. Your K shots will bite harder. Deal?",
            }, null, new[] { "New champion! The Frostbite Seeds are yours. Come skate the trial again whenever you like!" }, false, 0.8f);

            P.Ship(w, new Vector3(-5f, 0f, -5f), 30f);
            P.Npc(Models.Species.Moth, w, new Vector3(-3f, 0f, 4f), 160f, "Lumen", Hud.Lavender, new[]
            {
                "Botanist! You came! This is Frostveil, my home. It's... it was beautiful.",
                "Rimefang, the Wilt King's wolf, froze my people in black ice. Their lamps went dark, and the forest went silent.",
                "Three of my family are sealed in ice prisons. Smash the ice with E, a few good hits each.",
                "Once they're free, our lamps can melt the ice wall at Rimefang's cave. Please.",
            }, new[] { "They're free! All of them! Now go: the ice wall at the cave is melting!" },
               new[] { "Listen... the forest is singing again. That's my people. Thank you, Botanist." });
            P.Npc(Models.Species.Moth, w, new Vector3(-8f, 0f, 1.8f), 270f, "Flurry", MothLilac, new[]
            {
                "The ice floes drift west to a little island. My cousin Wisp is frozen over there!",
                "Hop floe to floe. If you fall... well. The sky's a long way down. Don't fall.",
            }, null, new[] { "Wisp hasn't stopped hugging people. It's very fluffy. And cold." }, false, 0.8f);
            P.Npc(Models.Species.Moth, w, new Vector3(0f, 0f, 22.5f), 180f, "Elder Frostwing", Hud.Gold, new[]
            {
                "Lumen brought a hero. Good. I am Frostwing, eldest of the Snow Moths.",
                "One prison is on the western floe. One is atop the ice pillars in the pine grove. One sits on the rocks by the cave.",
                "That last one is locked in a frost cage. Rimefang's pack keeps it frozen from their den, beneath the cave isle.",
                "Free all three, and our lamps will burn bright enough to melt his wall.",
            }, new[]
            {
                "The lamps burn and the wall is melting. The wolf waits inside.",
                "He pounces where you stand: keep moving. Stand in the gaps when icicles fall. Jump low breath, duck high.",
            }, new[] { "Frostveil sings again. Carry our light with you, Botanist." }, false, 1.25f);
            P.Npc(Models.Species.Moth, w, new Vector3(-5.6f, 0f, 33.2f), 40f, "Scout Rime", MothLilac, new[]
            {
                "Quiet! Hear the howling? That hole leads to the Howling Den: Rimefang's pack.",
                "Their frost cage holds my brother up on those rocks. Beat their Alpha and the cage melts.",
            }, null, new[] { "The pack is gone! You're braver than ten moths. Maybe eleven." }, false, 0.8f);
            P.Npc(Models.Species.Moth, w, new Vector3(11f, 0f, 23.5f), 220f, "Glimmer", MothLilac, new[]
            {
                "I flew up the ice pillars once! Someone's frozen at the top.",
                "...And there's a star-shard even higher. It's prettier than snow. Don't tell the snow I said that.",
            }, null, null, false, 0.65f);

            Chapter2Extras.Frostveil(w, snow, rock, ice);
            SpreadStandardIsles(w, Mat("Frost_BridgeWood", new Color(0.46f, 0.36f, 0.3f), 0.15f), Mat("Frost_Rope", new Color(0.7f, 0.68f, 0.72f), 0.1f),
                                new[] { "Ice Bridge", "Ice Bridge 2", "Pond Ice Bridge" }, "Ice Stepping Stone", "Far Ice Stepping Stone");

            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -3f), 0f, -8f, sky);
            P.Stage("2-2", "Free the Snow Moths", 3, "The moth lamps blaze! The black ice wall melts. Rimefang's lair is open, north!",
                    player, new[] { iceWall }, new[] { litLamps }, new[]
                    {
                        "Frostveil... Lumen's home. It's so quiet. Moths are usually SO chatty.",
                        "There's Lumen! Let's go say hi. Careful: these islands are floating. Don't fall off!",
                    });
            P.Volume("Volume_Planet_2-2", new Look { Bloom = 0.9f, BloomThreshold = 0.95f, Saturation = 6f, Contrast = 10f, PostExposure = 0.2f, Vignette = 0.25f });
            ArenaKit.Save(scene, Path22);
            Debug.Log($"[Bloom Beyond] 2-2: {P.Coins} coins, {P.Shards} shards");
        }

        // =====================================================================
        // 2-3  CLOCKWOOD: a forest of gear-trees around Cogsworth's great clock tower. Objective: ring 3 clock bells.
        //
        //   (landing glade A) -> path -> (clock square B) -> tower (north)
        //   bell 1: on the west plateau (climb steps)     bell 2: up the gear staircase (east)
        //   bell 3: in the square, boxed in until the Gearworks is won
        // =====================================================================

        public static void BuildClockwood()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("2-3");
            Color sky = new Color(0.55f, 0.42f, 0.3f);
            ArenaKit.Lighting(sky, new Color(0.85f, 0.72f, 0.55f), new Color(0.55f, 0.45f, 0.32f), new Color(0.22f, 0.17f, 0.12f),
                              new Color(1f, 0.85f, 0.62f), 1.25f, new Vector3(38f, -35f, 0f), 30f, 120f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material grass = Mat("Clock_Grass", new Color(0.42f, 0.55f, 0.28f), 0.15f);
            Material dirt = Mat("Clock_Dirt", new Color(0.35f, 0.25f, 0.17f), 0.15f);
            Material path = Mat("Clock_Path", new Color(0.6f, 0.52f, 0.4f), 0.2f);
            Material wood = Mat("Clock_Wood", new Color(0.4f, 0.25f, 0.15f), 0.35f);
            Material brass = Mat("Mantis_Brass", new Color(0.85f, 0.62f, 0.25f), 0.85f, null, 0.9f);
            Material copper = Mat("Mantis_Copper", new Color(0.62f, 0.32f, 0.2f), 0.75f, null, 0.8f);
            Material face = Mat("Mantis_ClockFace", new Color(0.96f, 0.93f, 0.82f), 0.4f);
            Material leaf = Mat("Clock_Leaf", new Color(0.4f, 0.6f, 0.25f), 0.2f);
            Material leafAutumn = Mat("Clock_LeafAutumn", new Color(0.85f, 0.5f, 0.2f), 0.2f);
            Material stone = Mat("Clock_Stone", new Color(0.55f, 0.5f, 0.45f), 0.25f);
            Material tick = Glow("Clock_TickGlow", new Color(2.6f, 1.9f, 0.6f));
            var rng = new System.Random(203);

            // The forest floor (one big ground with walls of gear-trees all round), and the two glades on it.
            P.Block("Forest Floor", w, new Vector3(0f, 0f, 16f), new Vector3(46f, 1f, 64f), dirt);
            P.Disc("Landing Glade", w, new Vector3(0f, 0.02f, 0f), 10f, 0.1f, grass);
            P.Disc("Clock Square Glade", w, new Vector3(0f, 0.02f, 26f), 11f, 0.1f, stone);
            P.Block("Cobble Path", w, new Vector3(0f, 0.03f, 13f), new Vector3(3f, 0.1f, 8f), path);
            P.Block("Forest Wall West", w, new Vector3(-24f, 6f, 16f), new Vector3(2f, 7f, 64f), wood);
            P.Block("Forest Wall East", w, new Vector3(24f, 6f, 16f), new Vector3(2f, 7f, 64f), wood);
            P.Block("Forest Wall South", w, new Vector3(0f, 6f, -16f), new Vector3(50f, 7f, 2f), wood);

            // Bell 1: the west plateau, up three stone steps.
            P.Block("Stone Step", w, new Vector3(-9f, 0.9f, 6f), new Vector3(2f, 0.9f, 2f), stone);
            P.Block("Stone Step", w, new Vector3(-11.5f, 1.8f, 7.5f), new Vector3(2f, 1.8f, 2f), stone);
            P.Block("West Plateau", w, new Vector3(-15f, 2.7f, 8f), new Vector3(6f, 2.7f, 6f), stone);
            ClockBell(w, new Vector3(-15f, 2.7f, 8.5f), 90f, new[] { 1f, 1.19f, 1.5f });
            P.CoinLine(w, new Vector3(-9f, 2.6f, 6f), new Vector3(-11.5f, 3.4f, 7.5f), 2);

            // Bell 2: the gear staircase on the east side, giant brass gears as platforms.
            (Vector3 top, float r)[] gears =
            {
                (new Vector3(9f, 1.2f, 5f), 1.8f), (new Vector3(12f, 2.4f, 7.5f), 1.6f), (new Vector3(15.5f, 3.6f, 6.5f), 1.6f),
                (new Vector3(17.5f, 4.8f, 9.5f), 1.6f), (new Vector3(15f, 6f, 12.5f), 2.4f), (new Vector3(19f, 7.4f, 15f), 1.1f),
            };
            for (int i = 0; i < gears.Length; i++)
            {
                var (top, r) = gears[i];
                P.Solid(PrimitiveType.Cylinder, "Gear Axle", w, new Vector3(top.x, top.y / 2f - 0.2f, top.z), new Vector3(0.4f, top.y / 2f, 0.4f), copper);
                P.Disc("Gear Platform", w, top, r, 0.3f, i % 2 == 0 ? brass : copper);
                for (int k = 0; k < 10; k++)
                {
                    float a = k / 10f * Mathf.PI * 2f + i;
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Gear Tooth", w, top + new Vector3(Mathf.Cos(a) * (r + 0.1f), -0.15f, Mathf.Sin(a) * (r + 0.1f)), new Vector3(0.35f, 0.25f, 0.3f), i % 2 == 0 ? brass : copper), 0f, -a * Mathf.Rad2Deg, 0f));
                }
                if (i < 4) P.Coin(w, top + Vector3.up * 1f);
            }
            ClockBell(w, gears[4].top, 200f, new[] { 1.5f, 1.26f, 1f });
            P.Shard(w, gears[5].top + Vector3.up * 1f);

            // The clock square: Cogsworth's workshop, the tower, and bell 3 boxed in by a jammed gear-cage.
            ClockBell(w, new Vector3(7f, 0f, 30f), 230f, new[] { 1f, 1.5f, 2f });
            GameObject gearCage = P.Cage(w, "Gear Cage (until the Gearworks is won)", new Vector3(7f, 0f, 30f), 1.6f, 3.8f, tick, "Jammed gear-cage");
            P.FightDoor(w, new Vector3(-7f, 0f, 31f), 20f, Chapter2Fights.Gearworks.Scene, "Climb into the Gearworks", Chapter2Fights.GearworksFlag,
                        "THE GEARWORKS", copper, tick, gearCage);
            P.ReturnSpawn(w, Chapter2Fights.Gearworks.ReturnSpawn, new Vector3(-6f, 0.1f, 28.5f), 160f);
            P.Solid(PrimitiveType.Cylinder, "Workshop", w, new Vector3(-9f, 1.6f, 20f), new Vector3(4f, 1.6f, 4f), wood);
            Prim(PrimitiveType.Cylinder, "Workshop Roof", w, new Vector3(-9f, 3.4f, 20f), new Vector3(4.6f, 0.3f, 4.6f), copper);
            Rot(Prim(PrimitiveType.Cylinder, "Workshop Clock", w, new Vector3(-6.95f, 2.2f, 20f), new Vector3(1.2f, 0.05f, 1.2f), face), 0f, 0f, 90f);

            // The clock tower (boss), sealed by a stopped clock door.
            P.Block("Tower Base", w, new Vector3(0f, 10f, 42f), new Vector3(10f, 10f, 6f), wood);
            P.Block("Tower Top", w, new Vector3(0f, 18f, 42f), new Vector3(8f, 8f, 5f), copper);
            Rot(Prim(PrimitiveType.Cylinder, "Tower Clock Face", w, new Vector3(0f, 15f, 38.9f), new Vector3(6f, 0.1f, 6f), face), 90f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Tower Clock Rim", w, new Vector3(0f, 15f, 38.95f), new Vector3(6.5f, 0.08f, 6.5f), brass), 90f, 0f, 0f);
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Tower Hour Hand", w, new Vector3(0.5f, 15.6f, 38.8f), new Vector3(0.25f, 1.6f, 0.05f), copper), 0f, 0f, -30f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Tower Minute Hand", w, new Vector3(-0.6f, 16f, 38.75f), new Vector3(0.18f, 2.4f, 0.05f), copper), 0f, 0f, 25f));
            var clockDoor = Empty("Clock Door (sealed)", w, new Vector3(0f, 0f, 38.8f));
            var dc = clockDoor.AddComponent<BoxCollider>();
            dc.center = new Vector3(0f, 2f, 0f);
            dc.size = new Vector3(4.4f, 4f, 0.8f);
            Prim(PrimitiveType.Cube, "Door", clockDoor.transform, new Vector3(0f, 2f, 0f), new Vector3(4.2f, 4f, 0.5f), copper);
            Rot(Prim(PrimitiveType.Cylinder, "Door Gear", clockDoor.transform, new Vector3(0f, 2.2f, -0.3f), new Vector3(2.4f, 0.08f, 2.4f), brass), 90f, 0f, 0f);
            NoShadow(Prim(PrimitiveType.Sphere, "Door Lock", clockDoor.transform, new Vector3(0f, 2.2f, -0.4f), new Vector3(0.6f, 0.6f, 0.1f), tick));
            P.Gate(w, new Vector3(0f, 0f, 37.6f), 0f, "Arena_2-3_TickTock", "Climb the clock tower", "The tower door is jammed... Ring the 3 clock bells first.",
                   "THE CLOCK TOWER", Hud.Coral);

            // Shards: behind the workshop, and on top of the west plateau's tall stump.
            P.Shard(w, new Vector3(-12.5f, 0.9f, 22.5f));
            P.Block("Tall Stump", w, new Vector3(-17f, 4.5f, 6f), new Vector3(1.4f, 1.8f, 1.4f), wood);
            P.Shard(w, new Vector3(-17f, 5.5f, 6f));

            // Gear-trees: trunks with brass gears for leaves, all round the walls and between the glades.
            for (int i = 0; i < 26; i++)
            {
                Vector3 p;
                if (i < 18)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    p = new Vector3(side * Rnd(rng, 21f, 22.5f), 0f, -12f + (i / 2) * 6.5f);
                }
                else p = new Vector3(Rnd(rng, -20f, 20f), 0f, Rnd(rng, -13f, -9f));
                float h = Rnd(rng, 6f, 10f);
                P.Solid(PrimitiveType.Cylinder, "Gear-Tree Trunk", w, p + Vector3.up * (h / 2f), new Vector3(0.9f, h / 2f, 0.9f), wood);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 c = p + new Vector3(Rnd(rng, -1.5f, 1.5f), h - k * 1.4f, Rnd(rng, -1.5f, 1.5f));
                    NoShadow(Prim(PrimitiveType.Sphere, "Gear-Tree Leaves", w, c, Vector3.one * Rnd(rng, 2.6f, 3.6f), (i + k) % 3 == 0 ? leafAutumn : leaf));
                }
                NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Tree Gear", w, p + new Vector3(0f, h * 0.55f, -0.95f), new Vector3(1.6f, 0.08f, 1.6f), brass), 90f, 0f, 0f));
            }
            for (int i = 0; i < 9; i++)   // a few leaf drifts and dropped cogs, not a carpet of them
            {
                Vector3 p = new Vector3(Rnd(rng, -16f, 16f), 0.05f, Rnd(rng, -9f, 36f));
                if (Mathf.Abs(p.x) < 2.5f) continue;   // Keep the path clear.
                if (i % 3 == 0) NoShadow(Prim(PrimitiveType.Sphere, "Fallen Leaves", w, p, new Vector3(0.8f, 0.08f, 0.8f), leafAutumn));
                else NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Loose Cog", w, p + Vector3.up * 0.05f, new Vector3(0.4f, 0.04f, 0.4f), i % 2 == 0 ? brass : copper), 0f, 0f, 0f));
            }
            Particles("Dandelion Fluff", w, new Vector3(0f, 3f, 14f), ParticleGlow("FX_ClockDust", new Color(2f, 1.6f, 0.8f)), new Vector3(40f, 5f, 50f), 14f, 6f, 0.08f, 0.16f, true);

            P.Checkpoint(w, new Vector3(1.5f, 0.05f, 12f), 0f);
            P.Checkpoint(w, new Vector3(-12f, 2.75f, 9f), 90f);
            P.Checkpoint(w, new Vector3(2f, 0.05f, 22f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, 0f), 5f, 8);
            P.CoinLine(w, new Vector3(0f, 0.9f, 10f), new Vector3(0f, 0.9f, 16f), 3);
            P.CoinRing(w, new Vector3(0f, 0.8f, 26f), 4f, 6);
            P.CoinLine(w, new Vector3(-13f, 3.6f, 9.5f), new Vector3(-17f, 3.6f, 9.5f), 2);

            // ---- The Cuckoo Barracks (bell 2 jammed on the gear staircase) and the Hour of Thorns (bell 1 under brambles) ----
            GameObject barracksCage = P.Cage(w, "Clockwork Jam (until the Cuckoo Barracks is won)", gears[4].top, 1.35f, 3.8f, tick, "Jammed by the cuckoos");
            P.FightDoor(w, new Vector3(13.5f, 0f, 0.5f), 0f, Chapter2Fights.Barracks.Scene, "March into the Cuckoo Barracks", Chapter2Fights.BarracksFlag,
                        "THE CUCKOO BARRACKS", wood, tick, barracksCage);
            P.ReturnSpawn(w, Chapter2Fights.Barracks.ReturnSpawn, new Vector3(13.5f, 0.1f, -1.4f), 180f);
            Material bramble = Glow("Clock_BrambleBars", new Color(1.6f, 2.6f, 0.6f));
            GameObject brambleCage = P.Cage(w, "Bramble Siege (until the Hour of Thorns is won)", new Vector3(-15f, 2.7f, 8.5f), 1.35f, 3.8f, bramble, "Wrapped in brambles");
            P.FightDoor(w, new Vector3(-16.5f, 0f, 14f), 0f, Chapter2Fights.Siege.Scene, "Break the Wilt King's siege", Chapter2Fights.SiegeFlag,
                        "THE HOUR OF THORNS", wood, bramble, brambleCage);
            P.ReturnSpawn(w, Chapter2Fights.Siege.ReturnSpawn, new Vector3(-14.5f, 0.1f, 15.6f), 90f);
            P.Npc(Models.Species.Bird, w, new Vector3(-18.6f, 0f, 15.4f), 110f, "Sentry Tick", BrassGold, new[]
            {
                "The thorns marched out of the dead trees at midnight. Hundreds of them! And toads with spears!",
                "They've wrapped the plateau bell in brambles. Break their siege through there, if you dare.",
            }, null, new[] { "The thorns ran away! Well. Withered away. Same thing, for thorns." }, false, 0.75f);
            // ---- Side quest: the Mainspring Trial (Tinker Ratchet by the landing glade) ----
            Transform sq = Empty("Side Quest: The Mainspring Trial", w, Vector3.zero).transform;
            P.SideQuestDoor(sq, new Vector3(6f, 0f, -6f), 135f, Chapter2Fights.MainspringTrial.Scene, "Enter the Mainspring Trial", "THE MAINSPRING TRIAL  (side quest)", copper, tick);
            P.ReturnSpawn(sq, Chapter2Fights.MainspringTrial.ReturnSpawn, new Vector3(4.6f, 0.1f, -4.6f), -45f);
            P.Npc(Models.Species.Nomad, sq, new Vector3(8.6f, 0f, -3.4f), 220f, "Tinker Ratchet", BrassGold, new[]
            {
                "Careful! That's the Master's testing workshop. Every machine in there is wound to the LIMIT.",
                "Three tests, and then Prototype Zero. Cogsworth's first machine. It never forgave him for not finishing it.",
                "Survive, and the MAINSPRING COIL is yours. Holding I will charge faster than ever.",
            }, null, new[] { "You beat ZERO! Enjoy the Mainspring Coil. And come back to test yourself any time!" }, false, 0.9f);

            P.Ship(w, new Vector3(-5f, 0f, -5f), 30f);
            P.Npc(Models.Species.Bird, w, new Vector3(-3f, 0f, 4f), 160f, "Tock", BrassGold, new[]
            {
                "Tweet-tick! A traveler! Welcome to Clockwood, where the trees keep time and the birds keep rhythm.",
                "Or they did. The great clocks stopped. No ticking, no seasons. It's been autumn for a hundred days!",
                "Master Cogsworth is in the square. He knows how to start the clocks again.",
            }, new[] { "Tick, tock! Listen! Time is MOVING again! Go get that mantis!" },
               new[] { "I can feel spring coming. Finally! My feathers were getting so dusty." });
            P.Npc(Models.Species.Nomad, w, new Vector3(-6f, 0.05f, 24f), 120f, "Master Cogsworth", Hud.Gold, new[]
            {
                "Ah! A botanist! Perfect. I am Cogsworth: I built every clock in this wood.",
                "The Wilt King's mantis, Tick-Tock, jammed my three great clock bells. Ring all three and the clocks will restart.",
                "One is on the west plateau, up the stone steps. One is atop the gear staircase on the east side.",
                "But the King's army got there first. Thorns wrapped the plateau bell, and my own cuckoo guards jammed the staircase bell from their barracks.",
                "The third is right there, caged in a jam of gears. The jam is powered from the Gearworks below. My Cog Knights guard it... for HIM now.",
                "Once the bells ring, the tower door will open. Tick-Tock waits at the top.",
            }, new[]
            {
                "Time is moving! The tower door is open. Up you go!",
                "Tick-Tock fights in rhythm. Count the beats. Low swing: jump. High swing: stay down. And knock its gears back!",
            }, new[] { "Clockwood ticks again. I'll build you a clock. A small one. With a cuckoo. Or a botanist!" }, false, 1.1f);
            P.Npc(Models.Species.Bird, w, new Vector3(6f, 0f, 3f), 230f, "Sprig", BrassGold, new[]
            {
                "The big gears there make a staircase! Hop up them to the bell at the top.",
                "There's a star-shard on the very last gear, too. I'd get it myself but I'm, um, scared of heights. For a bird.",
            }, null, new[] { "You're the best climber I ever saw. Better than a squirrel. Sorry, squirrels." }, false, 0.75f);
            P.Npc(Models.Species.Bird, w, new Vector3(-4.5f, 0.05f, 34f), 110f, "Apprentice Pinion", BrassGold, new[]
            {
                "Psst! See that hatch? It goes down into the Gearworks. Foreman Sprocket runs it now.",
                "He used to be nice. He used to whistle! Now he just counts. Forever.",
            }, null, new[] { "Sprocket is whistling again! Badly. But whistling!" }, false, 0.8f);
            // Clockwood's birds are cuckoo-folk: russet feathers, forest-green waistcoats, brass buttons.
            TintVillagers(w, "Beak", "Cuckoo", new Color(0.72f, 0.42f, 0.24f), new Color(0.2f, 0.42f, 0.3f), BrassGold);

            Chapter2Extras.Clockwood(w, stone, brass, wood);

            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -3f), 0f, -6f, sky);
            P.Stage("2-3", "Ring the clock bells", 3, "BONG! BONG! BONG! The clocks start ticking. The tower door swings open!",
                    player, new[] { clockDoor }, new GameObject[0], new[]
                    {
                        "Clockwood. Wow. The trees have gears for leaves. And they've all stopped turning.",
                        "Let's find someone who knows what happened. That bird looks friendly.",
                    });
            P.Volume("Volume_Planet_2-3", new Look { Bloom = 0.8f, BloomThreshold = 1.0f, Saturation = 10f, Contrast = 8f, PostExposure = 0.15f, Vignette = 0.22f });
            ArenaKit.Save(scene, Path23);
            Debug.Log($"[Bloom Beyond] 2-3: {P.Coins} coins, {P.Shards} shards");
        }

        // =====================================================================
        // 2F  THE WITHERED CROWN: the hollow heart of the Reach's world-tree. Objective: plant 3 Verdant Seeds.
        // Same layout as the Hollow Core: a round chamber, three root-beds (floor, steps, high ledge), all wrapped
        // in vines until the Thorn Guard is beaten, and the heartwood door to the Wilt King.
        // =====================================================================

        public static void BuildWitheredCrown()
        {
            var scene = ArenaKit.NewScene();
            P.Begin("2F");
            Color sky = new Color(0.05f, 0.07f, 0.03f);
            ArenaKit.Lighting(sky, new Color(0.5f, 0.6f, 0.4f), new Color(0.3f, 0.35f, 0.22f), new Color(0.1f, 0.08f, 0.05f),
                              new Color(0.9f, 1f, 0.75f), 0.95f, new Vector3(55f, 20f, 0f), 35f, 140f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            Material floor = Mat("Crown_Heartwood", new Color(0.5f, 0.36f, 0.24f), 0.35f);
            Material bark = Mat("Wilt_Bark", new Color(0.35f, 0.26f, 0.2f), 0.2f);
            Material moss = Mat("Crown_Moss", new Color(0.3f, 0.5f, 0.25f), 0.2f);
            Material sap = Glow("Crown_Sap", new Color(1.2f, 2.6f, 0.7f));
            Material leaf = Mat("Wilt_DeadLeaf", new Color(0.62f, 0.45f, 0.2f), 0.2f);
            Material door = Mat("Crown_HeartDoor", new Color(0.4f, 0.3f, 0.2f), 0.4f, new Color(0.15f, 0.3f, 0.05f));
            var rng = new System.Random(204);

            P.Disc("Heartwood Floor", w, Vector3.zero, 17f, 1f, floor);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.Cos(a)) < 0.12f && Mathf.Sin(a) > 0f) continue;   // The door's gap (north).
                Vector3 p = new Vector3(Mathf.Cos(a) * 18.5f, 0f, Mathf.Sin(a) * 18.5f);
                float h = 8f + (float)rng.NextDouble() * 6f;
                P.Block("Trunk Wall", w, p + Vector3.up * h, new Vector3(4.6f, h + 1f, 3f), bark, -a * Mathf.Rad2Deg + 90f);
                // Bark: vertical ridges on the inner face, a root flare at the foot, sometimes a fungus shelf.
                Vector3 inward = -new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 along = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 face = p + inward * 1.45f;
                for (int k = 0; k < 4; k++)
                {
                    float off = -1.7f + k * 1.13f + Rnd(rng, -0.2f, 0.2f);
                    float rh = h * Rnd(rng, 0.7f, 1f);
                    var ridge = NoShadow(Prim(PrimitiveType.Capsule, "Bark Ridge", w, face + along * off + Vector3.up * (rh * 0.5f), new Vector3(Rnd(rng, 0.45f, 0.7f), rh * 0.5f, 0.5f), bark));
                    ridge.transform.rotation = Quaternion.LookRotation(inward) * Quaternion.Euler(0f, 0f, Rnd(rng, -4f, 4f));
                }
                var flare = NoShadow(Prim(PrimitiveType.Sphere, "Root Flare", w, face + inward * 0.5f + Vector3.up * 0.2f, new Vector3(3.6f, 1.1f, 2.2f), bark));
                flare.transform.rotation = Quaternion.LookRotation(inward);
                if (i % 3 == 0)
                {
                    var shelf = NoShadow(Prim(PrimitiveType.Sphere, "Fungus Shelf", w, face + inward * 0.35f + along * Rnd(rng, -1f, 1f) + Vector3.up * Rnd(rng, 2.5f, 5f), new Vector3(1.4f, 0.22f, 0.9f), leaf));
                    shelf.transform.rotation = Quaternion.LookRotation(inward);
                }
            }
            P.Block("Door Frame L", w, new Vector3(-3.6f, 8f, 17.5f), new Vector3(1.6f, 9f, 3f), bark);
            P.Block("Door Frame R", w, new Vector3(3.6f, 8f, 17.5f), new Vector3(1.6f, 9f, 3f), bark);
            P.Block("Door Lintel", w, new Vector3(0f, 8f, 17.5f), new Vector3(8.8f, 1.6f, 3f), bark);
            P.Block("Beyond the Door", w, new Vector3(0f, 0f, 21f), new Vector3(6f, 1f, 5f), floor);
            P.Block("Back of the Passage", w, new Vector3(0f, 8f, 24f), new Vector3(8f, 9f, 1.5f), bark);
            for (int i = 0; i < 12; i++)
                NoShadow(Rot(Prim(PrimitiveType.Cube, "Sap Vein", w, new Vector3(Rnd(rng, -13f, 13f), 0.01f, Rnd(rng, -13f, 13f)), new Vector3(0.14f, 0.02f, 3f + (float)rng.NextDouble() * 3f), sap), 0f, (float)rng.NextDouble() * 180f, 0f));

            var heartDoor = Empty("Heartwood Door (sealed)", w, new Vector3(0f, 0f, 17.4f));
            var dc = heartDoor.AddComponent<BoxCollider>();
            dc.center = new Vector3(0f, 3.5f, 0f);
            dc.size = new Vector3(5.8f, 7f, 1f);
            Prim(PrimitiveType.Cube, "Door", heartDoor.transform, new Vector3(0f, 3.5f, 0f), new Vector3(5.6f, 7f, 0.6f), door);
            NoShadow(Prim(PrimitiveType.Sphere, "Door Leaf Sigil", heartDoor.transform, new Vector3(0f, 3.8f, -0.35f), new Vector3(1.1f, 1.6f, 0.1f), sap));
            P.Gate(w, new Vector3(0f, 0f, 16.2f), 0f, "Arena_2F_WiltKing", "Face the Wilt King", "The heartwood door is shut... Plant the 3 Verdant Seeds.",
                   "THE WILT KING'S THRONE", Hud.Coral);

            // Root-bed 1: the floor.  2: up a few root steps.  3: up a high branch ledge.
            SeedBed(w, new Vector3(-9f, 0f, 0f));
            P.Block("Root Step", w, new Vector3(5.5f, 0.8f, 1f), new Vector3(2f, 0.8f, 2f), bark);
            P.Block("Root Step", w, new Vector3(6.6f, 1.6f, -1.6f), new Vector3(2f, 1.6f, 2f), bark);
            P.Block("Root Platform", w, new Vector3(9.4f, 2.4f, 0.8f), new Vector3(4f, 2.4f, 4f), floor);
            SeedBed(w, new Vector3(9.4f, 2.4f, 0.8f));
            P.Block("Root Step", w, new Vector3(-5f, 1.2f, 6.5f), new Vector3(2.2f, 1.2f, 2.2f), bark);
            P.Block("Root Step", w, new Vector3(-5.2f, 2.4f, 9.6f), new Vector3(2.2f, 2.4f, 2.2f), bark);
            P.Block("High Branch", w, new Vector3(0f, 3.6f, 9f), new Vector3(5f, 3.6f, 3f), floor);
            SeedBed(w, new Vector3(0f, 3.6f, 9f));

            // Vines wrap all three beds. Three story fights, in order, each wither one wrap:
            // the Thorn Guard (bed 1), the Briar Prison (bed 2, and Corvus is freed), the Heartwood Gate (bed 3).
            Material vines = Glow("Crown_VineBars", new Color(0.9f, 1.8f, 0.5f));
            GameObject vine1 = P.Cage(w, "Vine Wrap 1 (until the Thorn Guard is beaten)", new Vector3(-9f, 0f, 0f), 1.2f, 2.6f, vines, "Thorny vines");
            GameObject vine2 = P.Cage(w, "Vine Wrap 2 (until the Briar Prison is won)", new Vector3(9.4f, 2.4f, 0.8f), 1.2f, 2.6f, vines, "Thorny vines");
            GameObject vine3 = P.Cage(w, "Vine Wrap 3 (until the Heartwood Gate is won)", new Vector3(0f, 3.6f, 9f), 1.2f, 2.6f, vines, "Thorny vines");
            P.FightDoor(w, new Vector3(-6.5f, 0f, -4.5f), 0f, Chapter2Fights.ThornGuard.Scene, "Descend to the roots", Chapter2Fights.ThornGuardFlag,
                        "THE THORN GUARD", bark, sap, vine1);
            P.ReturnSpawn(w, Chapter2Fights.ThornGuard.ReturnSpawn, new Vector3(-6.5f, 0.1f, -2.6f), 0f);
            Material briarGlow = Glow("Crown_BriarGlow", new Color(2.4f, 0.8f, 2.2f));
            var briarDoor = P.FightDoor(w, new Vector3(6.5f, 0f, -4.5f), 0f, Chapter2Fights.Briar.Scene, "Break into the Briar Prison", Chapter2Fights.BriarFlag,
                        "THE BRIAR PRISON", bark, briarGlow, vine2);
            P.ReturnSpawn(w, Chapter2Fights.Briar.ReturnSpawn, new Vector3(6.5f, 0.1f, -2.6f), 0f);
            var heartGate = P.FightDoor(w, new Vector3(7f, 0f, -12f), 0f, Chapter2Fights.Heartwood.Scene, "Storm the Heartwood Gate", Chapter2Fights.HeartwoodFlag,
                        "THE HEARTWOOD GATE", bark, sap, vine3);
            P.ReturnSpawn(w, Chapter2Fights.Heartwood.ReturnSpawn, new Vector3(7f, 0.1f, -10.1f), 0f);

            // Star-shards: atop a root spire, behind the ship, and on a perch above bed 2.
            float[] spire = { 1.2f, 2.4f, 3.6f, 4.8f };
            Vector3[] spireAt = { new Vector3(-11.5f, 0f, -5f), new Vector3(-13.4f, 0f, -3.2f), new Vector3(-12.8f, 0f, -0.6f), new Vector3(-14.4f, 0f, 1.4f) };
            for (int i = 0; i < 4; i++) P.Block("Root Spire", w, spireAt[i] + Vector3.up * spire[i], new Vector3(1.6f, spire[i], 1.6f), bark, i * 20f);
            P.Shard(w, spireAt[3] + Vector3.up * 5.8f);
            P.Shard(w, new Vector3(-7.5f, 0.9f, -15f));
            P.Block("Branch Perch", w, new Vector3(11.8f, 3.6f, 3.6f), new Vector3(1.4f, 3.6f, 1.4f), bark);
            P.Shard(w, new Vector3(11.8f, 4.6f, 3.6f));

            // The fading Evergreen Heart high above, hanging roots, falling leaves, moss on the walls.
            NoShadow(Prim(PrimitiveType.Sphere, "Evergreen Heart (fading)", w, new Vector3(0f, 32f, 60f), Vector3.one * 44f, Glow("Crown_Heart", new Color(0.6f, 1.2f, 0.35f))));
            // Roots trail down the inside of the trunk walls (hung from the wood, not floating in the middle of the room).
            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f + 0.03f) * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.Cos(a)) < 0.2f && Mathf.Sin(a) > 0f) continue;   // Not over the door.
                float len = Rnd(rng, 2f, 3.5f);
                NoShadow(Prim(PrimitiveType.Capsule, "Hanging Root", w, new Vector3(Mathf.Cos(a) * 16.7f, 10f - len, Mathf.Sin(a) * 16.7f), new Vector3(0.3f, len, 0.3f), bark));
            }
            _ = leaf;   // (Falling leaves are the Spores particles now: frozen leaf discs in mid-air read as litter.)
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                NoShadow(Prim(PrimitiveType.Sphere, "Wall Moss", w, new Vector3(Mathf.Cos(a) * 16.6f, Rnd(rng, 0.2f, 3f), Mathf.Sin(a) * 16.6f), new Vector3(1.8f, 0.8f, 1.2f), moss));
            }
            Particles("Spores", w, new Vector3(0f, 4f, 0f), ParticleGlow("FX_Spore", new Color(1.2f, 2.4f, 0.8f)), new Vector3(30f, 7f, 30f), 14f, 6f, 0.15f, 0.3f, true);
            CreateLight("Sap Light", w, new Vector3(0f, 8f, 0f), LightType.Point, new Color(0.65f, 1f, 0.5f), 3f, 30f);

            P.Checkpoint(w, new Vector3(2f, 0f, 4f), 0f);
            P.CoinRing(w, new Vector3(0f, 0.8f, -6f), 3.5f, 6);
            P.Coin(w, new Vector3(5.5f, 1.6f, 1f));
            P.Coin(w, new Vector3(6.6f, 2.4f, -1.6f));
            P.Coin(w, new Vector3(-5f, 2f, 6.5f));
            P.Coin(w, new Vector3(-5.2f, 3.2f, 9.6f));

            P.Ship(w, new Vector3(-5f, 0f, -12.5f), 20f);
            // Corvus was taken by the Wilt King (see the 2F story pages). He's only here once the Briar Prison is won.
            var corvus = P.Npc(Models.Species.Bird, w, new Vector3(3f, 0f, -9f), 200f, "Corvus", CrowGold, new[]
            {
                "Sprout. You came for me. After Whisper-Ring. After everything. ...Thank you.",
                "The Wilt King's champion guards the last vine-wrap: Sir Bramblethorn, at the Heartwood Gate.",
                "He was one of mine, once. I taught him the dark was safe. I'm going to help you show him it isn't.",
                "Grogg's coming too. Don't ask me how I feel about that. I haven't decided.",
            }, new[]
            {
                "The door's open. Remember everything: bubbles back, jump the rush, dash the waves, stand in the gaps.",
                "He's not a monster, sprout. He's a scared old gardener. Beat him anyway.",
            }, new[] { "Look up. The Heart is green again. ...I haven't seen anything this beautiful in a long time." });
            TestRoomBuilder.Set(briarDoor, so => { Refs(so, "showWhenDone", new Object[] { corvus.gameObject }); Prop(so, "requiresFlag").stringValue = Chapter2Fights.ThornGuardFlag;
                Prop(so, "lockedMessage").stringValue = "Thorns seal the way down. Beat the Thorn Guard first!"; });
            TestRoomBuilder.Set(heartGate, so => { Prop(so, "requiresFlag").stringValue = Chapter2Fights.BriarFlag;
                Prop(so, "lockedMessage").stringValue = "The gate won't budge... Free Corvus from the Briar Prison first!"; });
            NoShadow(Rot(Prim(PrimitiveType.Capsule, "Corvus's Dropped Feather", w, new Vector3(2.4f, 0.06f, -8.2f), new Vector3(0.12f, 0.4f, 0.05f), Mat("Squall_Feather", new Color(0.08f, 0.08f, 0.12f), 0.5f)), 90f, 30f, 0f));

            // King Grogg: the Royal Collector, who turned on the King. He waits by the ship, hat in his hands.
            P.Npc(Models.Species.Frog, w, new Vector3(-1.8f, 0f, -12.4f), 160f, "King Grogg", new Color(0.65f, 0.95f, 0.45f), new[]
            {
                "Don't. Don't give me that look. I know. Royal Collector. Toll booths. Your moths. I KNOW.",
                "The King took your bird. Thorns came up through the floor and just... swallowed him. I watched. I didn't stop it.",
                "So here's me, making it right. Beat the Thorn Guard, down by the roots. Then the Briar Prison opens. Corvus is in there.",
                "Then the Heartwood Gate. I'll be at your back for that one. Promise. A bandit's promise. ...A GOOD bandit's.",
            }, new[]
            {
                "All three beds open. The King's waiting. Go on. I'll guard the ship. Nobody steals from it. Except me. Kidding!",
            }, new[] { "So. Giving lanterns back. Turns out it feels... nice? Don't tell Mudjaw." }, false, 1.3f);

            Chapter2Extras.WitheredCrown(w);

            ExplorePlayer player = P.Player(new Vector3(0f, 0.1f, -11f), 0f, -8f, sky);
            P.Stage("2F", "Plant the Verdant Seeds", 3, "The seeds take root! The heartwood door creaks open. The Wilt King awaits!",
                    player, new[] { heartDoor }, new GameObject[0], new[]
                    {
                        "We're inside the world-tree. Everything's brown and crackly... it's dying.",
                        "Three root-beds, three Verdant Seeds. Let's bring this tree back to life.",
                        "...Corvus? CORVUS?! He's gone. There's just a feather. And... King Grogg?! Let's hear what he has to say.",
                    });
            P.Volume("Volume_Planet_2F", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 8f, Contrast = 10f, PostExposure = 0.35f, Vignette = 0.3f });
            ArenaKit.Save(scene, Path2F);
            Debug.Log($"[Bloom Beyond] 2F: {P.Coins} coins, {P.Shards} shards");
        }
    }
}
