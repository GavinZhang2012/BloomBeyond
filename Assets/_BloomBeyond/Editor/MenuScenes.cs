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

        private static void Stars(Transform parent, int count, float radius, int seed)
        {
            var rng = new System.Random(seed);
            var root = Empty("Stars", parent, Vector3.zero).transform;
            Material[] mats =
            {
                Glow("Star_White", new Color(2.5f, 2.5f, 2.8f)), Glow("Star_Gold", new Color(2.6f, 2f, 1f)),
                Glow("Star_Blue", new Color(1.2f, 1.8f, 3f)), Glow("Star_Pink", new Color(2.6f, 1.2f, 2f)),
            };
            for (int i = 0; i < count; i++)
            {
                Vector3 d = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f);
                if (d.sqrMagnitude < 0.01f) continue;
                d = d.normalized * radius * (0.7f + (float)rng.NextDouble() * 0.3f);
                float s = 0.4f + (float)rng.NextDouble() * 1.2f;
                NoShadow(Prim(PrimitiveType.Sphere, "Star", root, d, Vector3.one * s, mats[i % mats.Length]));
            }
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

            Stars(w, 220, 140f, 7);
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

        public static void BuildGalaxy()
        {
            var scene = ArenaKit.NewScene();
            ArenaKit.Lighting(Space, new Color(0.45f, 0.5f, 0.7f), new Color(0.3f, 0.3f, 0.45f), new Color(0.1f, 0.1f, 0.15f),
                              new Color(1f, 0.95f, 0.88f), 1.25f, new Vector3(60f, -30f, 0f), 200f, 600f);
            Transform w = Empty("World", null, Vector3.zero).transform;

            (string id, Vector3 pos, float r, Color color, Color glow)[] planets =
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
            Add<GalaxyMap>(new GameObject("Galaxy Map"), so =>
            {
                Ref(so, "ship", ship);
                Ref(so, "followCamera", follow);
                Ref(so, "startPoint", start.transform);
            });

            // Space dressing: stars below the map plane, nebula puffs, a distant sun.
            Stars(w, 260, 160f, 11);
            Material[] nebula = { Glow("Nebula_Pink", new Color(0.09f, 0.03f, 0.08f)), Glow("Nebula_Blue", new Color(0.03f, 0.05f, 0.11f)) };
            var nrng = new System.Random(5);
            for (int i = 0; i < 10; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Nebula", w, new Vector3((float)nrng.NextDouble() * 140f - 70f, -60f, (float)nrng.NextDouble() * 120f - 50f),
                    new Vector3(34f, 2f, 24f), nebula[i % 2]));
            NoShadow(Prim(PrimitiveType.Sphere, "Distant Sun", w, new Vector3(-50f, -30f, 60f), Vector3.one * 16f, Glow("Galaxy_Sun", new Color(3f, 2.4f, 1.4f))));
            GlobalVolume("Volume_Galaxy", new Look { Bloom = 1.0f, BloomThreshold = 0.9f, Saturation = 15f, Contrast = 8f, PostExposure = 0.2f, Vignette = 0.28f });
            ArenaKit.Save(scene, GalaxyPath);
        }

        // =====================================================================
        // Ending: a hill on Glimmermarsh at sunrise, everyone together, flowers everywhere
        // =====================================================================

        public static void BuildEnding()
        {
            var scene = ArenaKit.NewScene();
            Color sky = new Color(0.98f, 0.72f, 0.62f);
            ArenaKit.Lighting(sky, new Color(1f, 0.85f, 0.8f), new Color(0.8f, 0.6f, 0.6f), new Color(0.35f, 0.3f, 0.3f),
                              new Color(1f, 0.85f, 0.7f), 1.35f, new Vector3(20f, -40f, 0f), 40f, 160f);
            Transform w = Empty("World", null, Vector3.zero).transform;
            Material grass = Mat("Ending_Grass", new Color(0.45f, 0.75f, 0.45f), 0.2f);
            NoShadow(Prim(PrimitiveType.Cube, "Meadow", w, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f), grass));
            Prim(PrimitiveType.Sphere, "Hill", w, new Vector3(0f, -6f, 0f), new Vector3(22f, 12.6f, 22f), grass);

            // Flowers: they grow in one by one.
            var blooms = new System.Collections.Generic.List<Object>();
            var rng = new System.Random(77);
            Color[] petals = { new Color(1f, 0.55f, 0.75f), new Color(1f, 0.85f, 0.35f), new Color(0.6f, 0.75f, 1f), new Color(0.85f, 0.6f, 1f), new Color(1f, 0.6f, 0.45f) };
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 2.2f + (float)rng.NextDouble() * 14f;
                Vector3 p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                p.y = d < 10.5f ? Mathf.Sqrt(Mathf.Max(0f, 1f - (d / 11f) * (d / 11f))) * 6.3f - 0.05f : 0f;
                GameObject f = Models.BuildFlower(w, p, petals[i % petals.Length], 0.8f + (float)rng.NextDouble() * 0.9f, i);
                blooms.Add(f.transform);
            }

            // Everyone together on the hilltop.
            Transform top = Empty("Friends", w, new Vector3(0f, 6.3f, 0f)).transform;
            Models.BuildHero(Empty("Hero", top, Vector3.zero, 180f).transform);
            Models.BuildAlien(Models.Species.Frog, top, new Vector3(-1.6f, 0f, 0.4f), 160f, 1.2f, "Elder Ribbit");
            Models.BuildAlien(Models.Species.Nomad, top, new Vector3(1.7f, 0f, 0.5f), 200f, 1.1f, "Grumblestone");
            Models.BuildAlien(Models.Species.Bird, top, new Vector3(-2.9f, 0f, 1.6f), 150f, 1f, "Maestro Trill");
            Models.BuildAlien(Models.Species.Moth, top, new Vector3(2.9f, 0f, 1.6f), 210f, 1f, "Lumen");
            var ship = Models.BuildShip(top);
            ship.Root.transform.localPosition = new Vector3(0f, 1.5f, 3.6f);
            ship.Root.transform.localRotation = Quaternion.Euler(0f, 100f, 0f);

            // The Hollow Core, shining in the sky now.
            NoShadow(Prim(PrimitiveType.Sphere, "Star-Heart (shining)", w, new Vector3(-30f, 40f, 90f), Vector3.one * 18f, Glow("Ending_StarHeart", new Color(3f, 2.6f, 1.6f))));
            Particles("Petals", w, new Vector3(0f, 8f, 0f), ParticleGlow("FX_Petal", new Color(2.4f, 1.3f, 1.8f)), new Vector3(30f, 4f, 30f), 18f, 6f, 0.25f, 0.6f, true);

            // The camera slowly circles the hill.
            var pivot = Empty("Camera Orbit", w, new Vector3(0f, 6.3f, 0f));
            Add<Orbiter>(pivot, so => Prop(so, "degreesPerSecond").floatValue = 6f);
            MakeCamera("Main Camera", pivot.transform, new Vector3(0f, 3.2f, -11f), new Vector3(12f, 0f, 0f), sky, 50f);
            Add<EndingSequence>(new GameObject("Ending Sequence"), so => Refs(so, "blooms", blooms));
            GlobalVolume("Volume_Ending", new Look { Bloom = 0.8f, BloomThreshold = 1.0f, Saturation = 12f, Contrast = 6f, PostExposure = 0.1f, Vignette = 0.2f });
            ArenaKit.Save(scene, EndingPath);
        }
    }
}
