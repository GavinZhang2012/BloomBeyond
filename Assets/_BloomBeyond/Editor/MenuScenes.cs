using UnityEngine;
using UnityEngine.Rendering.Universal;
using BloomBeyond.Core;
using BloomBeyond.Galaxy;
using BloomBeyond.Interaction;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;
using P = BloomBeyond.EditorTools.PlanetKit;

namespace BloomBeyond.EditorTools
{
    /// <summary>Builds the Title screen, the Galaxy Map and the Ending scene.</summary>
    internal static class MenuScenes
    {
        public const string TitlePath = Root + "/Scenes/Menus/Title.unity";
        public const string GalaxyPath = Root + "/Scenes/Menus/GalaxyMap.unity";
        public const string EndingPath = Root + "/Scenes/Menus/Ending.unity";
        public const string Galaxy2Path = Root + "/Scenes/Menus/GalaxyMap_Ch2.unity";
        public const string Ending2Path = Root + "/Scenes/Menus/Ending_Ch2.unity";

        private static readonly Color Space = new Color(0.03f, 0.03f, 0.08f);

        private static Camera MakeCamera(string name, Transform parent, Vector3 pos, Vector3 euler, Color bg, float fov = 50f)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.tag = "MainCamera";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return cam;
        }

        private static GameObject PlanetBall(Transform parent, Vector3 pos, float radius, Color color, Color glow, string name)
        {
            var root = Empty(name, parent, pos);
            Prim(PrimitiveType.Sphere, "Body", root.transform, Vector3.zero, Vector3.one * radius * 2f, Mat("Planet_" + name, color, 0.35f, glow));
            return root;
        }

        // =====================================================================
        // Title
        // =====================================================================

        public static void BuildTitle()
        {
            var scene = ArenaKit.NewScene();
            ArenaKit.Lighting(Space, new Color(0.4f, 0.45f, 0.65f), new Color(0.25f, 0.25f, 0.4f), new Color(0.08f, 0.08f, 0.12f),
                              new Color(1f, 0.92f, 0.85f), 1.3f, new Vector3(25f, -60f, 0f), 200f, 600f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            // A big blooming planet in the corner, with a ring.
            var planet = PlanetBall(w, new Vector3(17f, -12f, 30f), 11f, new Color(0.35f, 0.7f, 0.5f), new Color(0.04f, 0.12f, 0.08f), "Title World");
            Add<FloatBob>(planet, so => { Prop(so, "spinDegreesPerSecond").floatValue = 4f; Prop(so, "height").floatValue = 0f; });
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a * 1.7f) * 0.5f, Mathf.Sin(a)).normalized * 11f;
                NoShadow(Prim(PrimitiveType.Sphere, "Bloom Patch", planet.transform, p, Vector3.one * 2.2f, Glow("Title_Bloom" + (i % 3), i % 3 == 0 ? new Color(2.4f, 1.1f, 1.8f) : i % 3 == 1 ? new Color(2.6f, 2f, 0.7f) : new Color(0.7f, 2.4f, 1.8f))));
            }
            Material ring = Glow("Title_Ring", new Color(1.4f, 1.2f, 2.2f));
            var ringRoot = Empty("Ring", w, new Vector3(17f, -12f, 30f));
            ringRoot.transform.localRotation = Quaternion.Euler(70f, 0f, 15f);
            for (int i = 0; i < 60; i++)
            {
                float a = i / 60f * Mathf.PI * 2f;
                NoShadow(Prim(PrimitiveType.Sphere, "Ring Dust", ringRoot.transform, new Vector3(Mathf.Cos(a) * 17f, 0f, Mathf.Sin(a) * 17f), Vector3.one * 0.6f, ring));
            }

            // The little ship flies loops around the planet.
            var pivot = Empty("Ship Orbit", w, new Vector3(17f, -12f, 30f));
            pivot.transform.localRotation = Quaternion.Euler(-12f, 0f, 8f);
            Add<Orbiter>(pivot, so => Prop(so, "degreesPerSecond").floatValue = -14f);
            var ship = Models.BuildShip(pivot.transform);
            ship.Root.transform.localPosition = new Vector3(14f, 0f, 0f);
            ship.Root.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            ship.Root.transform.localScale = Vector3.one * 1.4f;
            var trail = Particles("Ship Trail", ship.Thruster, Vector3.zero, ParticleGlow("FX_ShipFlame", new Color(0.8f, 2.4f, 2.6f)), Vector3.zero, 40f, 1.2f, 0.4f, 0.3f, true);

            CreateLight("Fill", w, new Vector3(-10f, 5f, 0f), LightType.Point, new Color(0.6f, 0.7f, 1f), 2f, 40f);
            MakeCamera("Main Camera", null, new Vector3(0f, 0f, -14f), Vector3.zero, Space, 55f);
            Add<TitleScreen>(new GameObject("Title Screen"));
            GlobalVolume("Volume_Title", new Look { Bloom = 1.1f, BloomThreshold = 0.9f, Saturation = 15f, Contrast = 8f, PostExposure = 0.2f, Vignette = 0.3f });
            ArenaKit.Save(scene, TitlePath);
            _ = trail;
        }

        // =====================================================================
        // Galaxy map (seen from above: X/Z plane)
        // =====================================================================

        public static void BuildGalaxy() => BuildGalaxyFor(1);
        public static void BuildGalaxy2() => BuildGalaxyFor(2);

        private static void BuildGalaxyFor(int chapter)
        {
            var scene = ArenaKit.NewScene();
            ArenaKit.Lighting(Space, new Color(0.45f, 0.5f, 0.7f), new Color(0.3f, 0.3f, 0.45f), new Color(0.1f, 0.1f, 0.15f),
                              new Color(1f, 0.95f, 0.88f), 1.25f, new Vector3(60f, -30f, 0f), 200f, 600f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            (string id, Vector3 pos, float r, Color color, Color glow)[] planets = chapter == 2 ? new[]
            {
                ("2-1", new Vector3(-20f, 0f, -10f), 3.5f, new Color(0.25f, 0.6f, 0.8f), new Color(0.05f, 0.18f, 0.3f)),
                ("2-2", new Vector3(-14f, 0f, 16f), 3.5f, new Color(0.85f, 0.9f, 0.98f), new Color(0.15f, 0.2f, 0.35f)),
                ("2-3", new Vector3(16f, 0f, 14f), 3.5f, new Color(0.75f, 0.55f, 0.28f), new Color(0.3f, 0.18f, 0.04f)),
                ("2F", new Vector3(2f, 0f, 1f), 5f, new Color(0.4f, 0.55f, 0.25f), new Color(0.1f, 0.25f, 0.05f)),
            } : new[]
            {
                ("1-1", new Vector3(-20f, 0f, -10f), 3.5f, new Color(0.25f, 0.55f, 0.45f), new Color(0.05f, 0.2f, 0.15f)),
                ("1-2", new Vector3(-14f, 0f, 16f), 3.5f, new Color(0.7f, 0.35f, 0.22f), new Color(0.35f, 0.08f, 0.02f)),
                ("1-3", new Vector3(16f, 0f, 14f), 3.5f, new Color(0.7f, 0.82f, 0.98f), new Color(0.15f, 0.18f, 0.3f)),
                ("F", new Vector3(2f, 0f, 1f), 5f, new Color(0.35f, 0.25f, 0.6f), new Color(0.15f, 0.08f, 0.3f)),
            };
            Material lockedMat = Mat("Planet_Locked", new Color(0.18f, 0.18f, 0.22f), 0.3f);
            Material lockRing = Mat("Planet_LockRing", new Color(0.45f, 0.45f, 0.5f), 0.6f, null, 0.8f);
            Material goldRing = Glow("Planet_ClearedRing", new Color(2.6f, 2f, 0.6f));
            Material beaconMat = Glow("Planet_Beacon", new Color(0.8f, 2.6f, 2f));

            foreach (var (id, pos, r, color, glow) in planets)
            {
                LevelInfo info = Levels.Get(id);
                var root = Empty($"Planet {id} {info.Title}", w, pos);
                var col = root.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = r + 1.6f;

                var unlocked = Empty("Unlocked", root.transform, Vector3.zero);
                Add<FloatBob>(unlocked, so => { Prop(so, "spinDegreesPerSecond").floatValue = 10f; Prop(so, "height").floatValue = 0f; });
                Prim(PrimitiveType.Sphere, "Body", unlocked.transform, Vector3.zero, Vector3.one * r * 2f, Mat("Galaxy_" + id, color, 0.35f, glow));
                // A little surface detail per world.
                var rng = new System.Random(id.GetHashCode());
                for (int i = 0; i < 7; i++)
                {
                    Vector3 d = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized * r * 0.9f;
                    Prim(PrimitiveType.Sphere, "Feature", unlocked.transform, d, Vector3.one * r * 0.45f, Mat("Galaxy_" + id + "_Feature", color * 0.75f, 0.3f, glow * 2f));
                }

                var locked = Empty("Locked", root.transform, Vector3.zero);
                Prim(PrimitiveType.Sphere, "Body", locked.transform, Vector3.zero, Vector3.one * r * 2f, lockedMat);
                Rot(Prim(PrimitiveType.Cylinder, "Lock Ring", locked.transform, Vector3.zero, new Vector3(r * 2.6f, 0.04f, r * 2.6f), lockRing), 20f, 0f, 10f);

                var cleared = Empty("Cleared", root.transform, Vector3.zero);
                Material ringMat = goldRing;
                for (int i = 0; i < 36; i++)
                {
                    float a = i / 36f * Mathf.PI * 2f;
                    NoShadow(Prim(PrimitiveType.Sphere, "Gold Ring", cleared.transform, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + 1f), Vector3.one * 0.3f, ringMat));
                }

                var beacon = Empty("Beacon", root.transform, Vector3.zero);
                NoShadow(Prim(PrimitiveType.Cylinder, "Beam", beacon.transform, new Vector3(0f, r + 3f, 0f), new Vector3(0.25f, 3f, 0.25f), beaconMat));
                var bob = NoShadow(Prim(PrimitiveType.Sphere, "Beacon Orb", beacon.transform, new Vector3(0f, r + 6.4f, 0f), Vector3.one * 0.9f, beaconMat));
                Add<FloatBob>(bob, so => { Prop(so, "height").floatValue = 0.4f; Prop(so, "speed").floatValue = 2f; });
                CreateLight("Beacon Light", beacon.transform, new Vector3(0f, r + 2f, 0f), LightType.Point, new Color(0.5f, 1f, 0.8f), 3f, 10f);

                WorldLabel label = P.Label(root.transform, new Vector3(0f, 0f, -(r + 2.2f)), info.Title, info.Color, 400f);
                Add<PlanetNode>(root, so =>
                {
                    Prop(so, "levelId").stringValue = id;
                    Prop(so, "radius").floatValue = r;
                    Ref(so, "lockedVisual", locked);
                    Ref(so, "unlockedVisual", unlocked);
                    Ref(so, "clearedVisual", cleared);
                    Ref(so, "beacon", beacon);
                    Ref(so, "label", label);
                });
            }

            WarpGateAt(w, chapter == 2 ? 1 : 2, new Vector3(chapter == 2 ? -27f : 27f, 0f, 2f));

            // Route dots: 1-1 -> 1-2 -> 1-3 -> F.
            Material dot = Glow("Galaxy_Route", new Color(0.8f, 0.9f, 1.4f));
            for (int k = 0; k < planets.Length - 1; k++)
            {
                Vector3 a = planets[k].pos, b = planets[k + 1].pos;
                Vector3 dir = (b - a).normalized;
                a += dir * (planets[k].r + 1.5f);
                b -= dir * (planets[k + 1].r + 1.5f);
                int n = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.6f));
                for (int i = 0; i <= n; i++)
                    NoShadow(Prim(PrimitiveType.Sphere, "Route Dot", w, Vector3.Lerp(a, b, i / (float)n) + Vector3.down * 0.5f, Vector3.one * 0.22f, dot));
            }

            // The Bloom Station (upgrades).
            var station = Empty("Bloom Station", w, new Vector3(14f, 0f, -14f));
            var sc = station.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 3.4f;
            var spin = Empty("Spin", station.transform, Vector3.zero);
            Add<FloatBob>(spin, so => { Prop(so, "spinDegreesPerSecond").floatValue = 25f; Prop(so, "height").floatValue = 0.2f; });
            Material hull = Mat("Ship_Hull", new Color(0.96f, 0.93f, 0.86f), 0.45f);
            Material leaf = Glow("Station_Leaf", new Color(0.6f, 2.2f, 1.1f));
            Prim(PrimitiveType.Sphere, "Hub", spin.transform, Vector3.zero, Vector3.one * 2.2f, hull);
            Prim(PrimitiveType.Cylinder, "Ring", spin.transform, Vector3.zero, new Vector3(4.6f, 0.12f, 4.6f), Mat("Hero_Trim", new Color(0.36f, 0.78f, 0.72f), 0.3f));
            for (int i = 0; i < 4; i++)
                NoShadow(Rot(Prim(PrimitiveType.Sphere, "Leaf Panel", spin.transform, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0f, 2.8f), new Vector3(1.2f, 0.1f, 1.8f), leaf), 0f, i * 90f, 0f));
            NoShadow(Prim(PrimitiveType.Sphere, "Heart", spin.transform, new Vector3(0f, 1.4f, 0f), Vector3.one * 0.7f, Glow("Station_Heart", new Color(2.8f, 0.7f, 0.9f))));
            CreateLight("Station Light", station.transform, new Vector3(0f, 3f, 0f), LightType.Point, new Color(0.7f, 1f, 0.8f), 3f, 10f);
            P.Label(station.transform, new Vector3(0f, 0f, -4.2f), "BLOOM STATION  ·  upgrades", Hud.Mint, 400f);
            Add<UpgradeStation>(station);

            // The ship.
            var shipGo = new GameObject("Ship");
            shipGo.tag = "Player";
            shipGo.transform.position = new Vector3(-20f, 0f, -18f);
            var visual = Empty("Visual", shipGo.transform, Vector3.zero);
            var model = Models.BuildShip(visual.transform);
            ParticleSystem thruster = Particles("Thruster", model.Thruster, Vector3.zero, ParticleGlow("FX_ShipFlame", new Color(0.8f, 2.4f, 2.6f)), Vector3.zero, 10f, 0.7f, 0.35f, 0.5f, true);
            var shape = thruster.shape;
            shape.radius = 0.15f;
            var main = thruster.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Add<PlayerInteractor>(shipGo, so =>
            {
                Prop(so, "radius").floatValue = 4f;
                Prop(so, "offset").vector3Value = Vector3.zero;
            });
            Camera cam = MakeCamera("Main Camera", null, shipGo.transform.position + new Vector3(0f, 26f, -18f), new Vector3(55f, 0f, 0f), Space, 50f);
            var ship = Add<ShipController>(shipGo, so =>
            {
                Ref(so, "visual", visual.transform);
                Ref(so, "thruster", thruster);
                Ref(so, "cameraTransform", cam.transform);
            });
            var follow = Add<FollowCamera>(cam.gameObject, so => Ref(so, "target", shipGo.transform));

            var start = Empty("Start Point", w, new Vector3(-20f, 0f, -18f));
            var warpArrival = Empty("Warp Arrival", w, new Vector3(chapter == 2 ? -27f : 27f, 0f, -5f));
            Add<GalaxyMap>(new GameObject("Galaxy Map"), so =>
            {
                Ref(so, "ship", ship);
                Ref(so, "followCamera", follow);
                Ref(so, "startPoint", start.transform);
                Ref(so, "warpArrival", warpArrival.transform);
                Prop(so, "chapter").intValue = chapter;
            });

            // Space dressing: faint nebula puffs below the map plane (no stars or sun: a clean, calm backdrop).
            Material[] nebula = chapter == 2
                ? new[] { Glow("Nebula_Green", new Color(0.03f, 0.08f, 0.04f)), Glow("Nebula_Teal", new Color(0.02f, 0.07f, 0.09f)) }
                : new[] { Glow("Nebula_Pink", new Color(0.09f, 0.03f, 0.08f)), Glow("Nebula_Blue", new Color(0.03f, 0.05f, 0.11f)) };
            var nrng = new System.Random(5);
            for (int i = 0; i < 10; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Nebula", w, new Vector3((float)nrng.NextDouble() * 140f - 70f, -60f, (float)nrng.NextDouble() * 120f - 50f),
                    new Vector3(34f, 2f, 24f), nebula[i % 2]));
            GlobalVolume(chapter == 2 ? "Volume_Galaxy_Ch2" : "Volume_Galaxy", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 15f, Contrast = 8f, PostExposure = 0.2f, Vignette = 0.28f });
            ArenaKit.Save(scene, chapter == 2 ? Galaxy2Path : GalaxyPath);
        }

        /// <summary>The warp gate to the other sector: a ring of stones, its portal lit (and spinning) once that chapter is open.</summary>
        private static void WarpGateAt(Transform w, int toChapter, Vector3 pos)
        {
            var root = Empty(toChapter == 2 ? "Warp Gate (to Chapter 2)" : "Warp Gate (to Chapter 1)", w, pos);
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 5f;
            Material frame = Mat("Warp_Frame", new Color(0.55f, 0.55f, 0.65f), 0.7f, null, 0.8f);
            Material on = Glow(toChapter == 2 ? "Warp_OnGreen" : "Warp_OnBlue", toChapter == 2 ? new Color(0.7f, 2.6f, 1.2f) : new Color(0.8f, 1.4f, 2.8f));
            Material off = Mat("Warp_Off", new Color(0.2f, 0.2f, 0.25f), 0.4f);
            // Tilted up toward the camera, which looks down at the map from the south.
            var tilt = Empty("Tilt", root.transform, Vector3.up * 1.5f);
            tilt.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var ring = Empty("Ring", tilt.transform, Vector3.zero);
            var open = Empty("Open", tilt.transform, Vector3.zero);
            var closed = Empty("Closed", tilt.transform, Vector3.zero);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 3.2f, 0f);
                Rot(Prim(PrimitiveType.Cube, "Gate Stone", ring.transform, p, new Vector3(0.9f, 0.6f, 0.6f), frame), 0f, 0f, a * Mathf.Rad2Deg);
                NoShadow(Prim(PrimitiveType.Sphere, "Gate Light", ring.transform, p * 0.86f, Vector3.one * 0.3f, on));
            }
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Portal", open.transform, Vector3.zero, new Vector3(5.4f, 0.02f, 5.4f), on), 90f, 0f, 0f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Dark Portal", closed.transform, Vector3.zero, new Vector3(5.4f, 0.02f, 5.4f), off), 90f, 0f, 0f));
            CreateLight("Gate Glow", open.transform, Vector3.back, LightType.Point, toChapter == 2 ? new Color(0.5f, 1f, 0.6f) : new Color(0.6f, 0.8f, 1f), 3f, 12f);
            WorldLabel label = P.Label(root.transform, new Vector3(0f, 0f, -4.8f), "WARP GATE", Hud.Mint, 400f);
            Add<WarpGate>(root, so =>
            {
                Prop(so, "toChapter").intValue = toChapter;
                Ref(so, "openVisual", open);
                Ref(so, "closedVisual", closed);
                Ref(so, "ring", ring.transform);
                Ref(so, "label", label);
            });
        }

        // =====================================================================
        // Ending: a hill on Glimmermarsh at sunrise, everyone together, flowers everywhere
        // =====================================================================

        // The friends' hill: a squashed sphere, top 3 m up, meeting the meadow about 15.6 m out
        // (inside the kit scenery ring EnvironmentDresser lays from 16 m).
        private const float HillRx = 20f, HillRy = 8f, HillCy = -5f;

        /// <summary>The point on the hill (or the meadow, past its foot) at x, z.</summary>
        private static Vector3 OnHill(float x, float z)
        {
            float d = Mathf.Sqrt(x * x + z * z) / HillRx;
            float y = d >= 1f ? 0f : Mathf.Max(0f, HillCy + HillRy * Mathf.Sqrt(1f - d * d));
            return new Vector3(x, y, z);
        }

        public static void BuildEnding() => BuildEndingFor(1);
        public static void BuildEnding2() => BuildEndingFor(2);

        private static void BuildEndingFor(int chapter)
        {
            var scene = ArenaKit.NewScene();
            Color sky = chapter == 2 ? new Color(0.8f, 0.92f, 0.72f) : new Color(0.98f, 0.72f, 0.62f);
            ArenaKit.Lighting(sky, new Color(1f, 0.85f, 0.8f), new Color(0.8f, 0.6f, 0.6f), new Color(0.35f, 0.3f, 0.3f),
                              new Color(1f, 0.85f, 0.7f), 1.35f, new Vector3(20f, -40f, 0f), 40f, 160f);
            Transform w = Empty("World", null, Vector3.zero).transform;
            Material grass = Mat("Ending_Grass", new Color(0.45f, 0.75f, 0.45f), 0.2f);
            NoShadow(Prim(PrimitiveType.Cube, "Meadow", w, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f), grass));
            // A low, wide dome: everything standing on it is placed with OnHill, so nothing floats or sinks.
            GameObject hill = Prim(PrimitiveType.Sphere, "Hill", w, new Vector3(0f, HillCy, 0f), new Vector3(HillRx * 2f, HillRy * 2f, HillRx * 2f), grass);
            Object.DestroyImmediate(hill.GetComponent<Collider>());   // Scenery only (a squashed sphere collider is wrong anyway).

            // Who stands where on the hilltop (x, z, facing): the hero in front, friends in an arc, all facing the camera (-Z).
            Vector3[] spots =
            {
                new Vector3(0f, -0.6f, 180f), new Vector3(-1.5f, 0.1f, 168f), new Vector3(1.6f, 0.2f, 192f),
                new Vector3(-2.9f, 1.1f, 158f), new Vector3(2.9f, 1.1f, 202f),
            };
            const float shipX = 0.6f, shipZ = 4.4f;

            // Flowers: they grow in one by one, all over the hill and the meadow, leaving room for the friends and the ship.
            var blooms = new System.Collections.Generic.List<Object>();
            var rng = new System.Random(77);
            Color[] petals = { new Color(1f, 0.55f, 0.75f), new Color(1f, 0.85f, 0.35f), new Color(0.6f, 0.75f, 1f), new Color(0.85f, 0.6f, 1f), new Color(1f, 0.6f, 0.45f) };
            for (int i = 0, placed = 0; placed < 64 && i < 400; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 1.6f + Mathf.Sqrt((float)rng.NextDouble()) * 15f;   // Evenly spread over the area.
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                bool crowded = new Vector2(x - shipX, (z - shipZ) * 1.6f).magnitude < 3.2f;
                crowded |= z < -0.8f && z > -11f && Mathf.Abs(x) < 2.2f - z * 0.35f;   // The camera's view of the friends.
                foreach (Vector3 s in spots) crowded |= new Vector2(x - s.x, z - s.y).magnitude < 0.9f;
                if (crowded) continue;
                GameObject f = Models.BuildFlower(w, OnHill(x, z) - Vector3.up * 0.04f, petals[placed % petals.Length], 0.8f + (float)rng.NextDouble() * 0.9f, placed);
                blooms.Add(f.transform);
                placed++;
            }

            // Everyone together on the hilltop. The hero becomes the real animated hero (EndingHero), the friends the
            // animated villagers (AlienIdle -> FolkRig); the code-built models stay underneath as the fallback.
            Transform top = Empty("Friends", w, Vector3.zero).transform;
            var heroSpot = Empty("Hero", top, OnHill(spots[0].x, spots[0].y), spots[0].z);
            Models.BuildHero(heroSpot.transform);
            heroSpot.AddComponent<EndingHero>();
            if (chapter == 2)
            {
                Models.BuildAlien(Models.Species.Frog, top, OnHill(spots[1].x, spots[1].y), spots[1].z, 1.2f, "Queen Nacre");
                Models.BuildAlien(Models.Species.Nomad, top, OnHill(spots[2].x, spots[2].y), spots[2].z, 1.1f, "Master Cogsworth");
                Chapter2Models.BuildCorvus(top, OnHill(spots[3].x, spots[3].y), spots[3].z, 1.05f);
            }
            else
            {
                Models.BuildAlien(Models.Species.Frog, top, OnHill(spots[1].x, spots[1].y), spots[1].z, 1.2f, "Elder Ribbit");
                Models.BuildAlien(Models.Species.Nomad, top, OnHill(spots[2].x, spots[2].y), spots[2].z, 1.1f, "Grumblestone");
                Models.BuildAlien(Models.Species.Bird, top, OnHill(spots[3].x, spots[3].y), spots[3].z, 1f, "Maestro Trill");
            }
            Models.BuildAlien(Models.Species.Moth, top, OnHill(spots[4].x, spots[4].y), spots[4].z, 1f, "Lumen");
            // The ship, landed just behind them (hovering a hand's width over the grass on its thrusters).
            var ship = Models.BuildShip(top);
            ship.Root.transform.localPosition = OnHill(shipX, shipZ) + Vector3.up * 0.95f;
            ship.Root.transform.localRotation = Quaternion.Euler(0f, 100f, 0f);

            // Lanterns around the hilltop (the frogs have theirs back): glowing only, no real lights (cheap on laptops).
            Material post = Mat("Ending_LanternPost", new Color(0.22f, 0.17f, 0.14f), 0.2f);
            Material glass = Glow("Ending_Lantern", new Color(3.2f, 2.1f, 0.7f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(0.05f, 0.95f, i / 5f) * Mathf.PI;   // An arc behind and beside the friends.
                float x = Mathf.Cos(a) * 5.4f, z = Mathf.Sin(a) * 4.6f + 0.6f;
                Transform l = Empty("Lantern", w, OnHill(x, z)).transform;
                Prim(PrimitiveType.Cylinder, "Post", l, Vector3.up * 0.55f, new Vector3(0.11f, 0.55f, 0.11f), post);
                Prim(PrimitiveType.Cube, "Arm", l, new Vector3(0f, 1.08f, 0.14f), new Vector3(0.06f, 0.06f, 0.34f), post);
                NoShadow(Prim(PrimitiveType.Sphere, "Glow", l, new Vector3(0f, 0.86f, 0.3f), new Vector3(0.24f, 0.3f, 0.24f), glass));
                Prim(PrimitiveType.Cylinder, "Cap", l, new Vector3(0f, 1.03f, 0.3f), new Vector3(0.22f, 0.03f, 0.22f), post);
                l.rotation = Quaternion.LookRotation(new Vector3(-x, 0f, -z));   // The lamp hangs toward the friends.
            }

            Particles("Petals", w, new Vector3(0f, 7f, 0f), ParticleGlow("FX_Petal", new Color(2.4f, 1.3f, 1.8f)), new Vector3(30f, 4f, 30f), 18f, 6f, 0.25f, 0.6f, true);
            Particles("Fireflies", w, OnHill(0f, 0f) + Vector3.up * 1.2f, ParticleGlow("FX_EndingFirefly", new Color(1.6f, 2.6f, 0.9f)), new Vector3(14f, 2f, 12f), 9f, 5f, 0.09f, 0.25f, true);

            // The camera: a pivot over the hilltop, the camera on its -Z side. EndingSequence pushes it in from a wide
            // shot and then sways it gently from side to side, so the friends always face it.
            var pivot = Empty("Camera Rig", w, OnHill(0f, 0f) + Vector3.up * 1.1f);
            Camera cam = MakeCamera("Main Camera", pivot.transform, new Vector3(0f, 0.75f, -8.5f), new Vector3(5f, 0f, 0f), sky, 45f);
            Add<EndingSequence>(new GameObject("Ending Sequence"), so =>
            {
                Refs(so, "blooms", blooms);
                Ref(so, "cameraRig", pivot.transform);
                Ref(so, "cameraShot", cam.transform);
                Prop(so, "chapter").intValue = chapter;
            });
            GlobalVolume("Volume_Ending", new Look { Bloom = 0.8f, BloomThreshold = 1.0f, Saturation = 12f, Contrast = 6f, PostExposure = 0.1f, Vignette = 0.2f });
            ArenaKit.Save(scene, chapter == 2 ? Ending2Path : EndingPath);
        }
    }
}
