using UnityEngine;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// More placeholder models: the ship, the three new bosses and planet props.
    /// Same rules as Models.cs: built facing +Z, standing on y = 0 (unless noted).
    /// </summary>
    internal static partial class Models
    {
        // =====================================================================
        // The ship: a rounded little seed-pod rocket with a sprout antenna
        // =====================================================================

        public struct ShipParts
        {
            public GameObject Root;
            public Transform Thruster;
        }

        /// <summary>About 3.4 long. Its pivot is the middle of the hull.</summary>
        public static ShipParts BuildShip(Transform parent)
        {
            var root = Empty("Ship Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material hull = Mat("Ship_Hull", new Color(0.96f, 0.93f, 0.86f), 0.45f);
            Material trim = Mat("Hero_Trim", new Color(0.36f, 0.78f, 0.72f), 0.3f);
            Material fin = Mat("Hero_Pack", new Color(1f, 0.55f, 0.45f), 0.3f);
            Material glass = Mat("Ship_Glass", new Color(0.15f, 0.35f, 0.5f), 0.95f, new Color(0.05f, 0.2f, 0.3f));
            Material leaf = Mat("Hero_Leaf", new Color(0.4f, 0.85f, 0.45f), 0.3f, new Color(0.1f, 0.5f, 0.15f));
            Material flame = Glow("Ship_Flame", new Color(0.8f, 2.4f, 2.6f));

            Rot(Prim(PrimitiveType.Capsule, "Hull", t, Vector3.zero, new Vector3(1.3f, 1.6f, 1.2f), hull), 90f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Band", t, new Vector3(0f, 0f, -0.2f), new Vector3(1.34f, 0.08f, 1.24f), trim), 90f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "Cockpit", t, new Vector3(0f, 0.38f, 0.55f), new Vector3(0.8f, 0.55f, 0.95f), glass);
            for (int s = -1; s <= 1; s += 2)
                Rot(Prim(PrimitiveType.Cube, "Wing", t, new Vector3(0.85f * s, -0.15f, -0.6f), new Vector3(0.9f, 0.08f, 0.7f), fin), 0f, 15f * s, -18f * s);
            Rot(Prim(PrimitiveType.Cube, "Tail Fin", t, new Vector3(0f, 0.65f, -1.0f), new Vector3(0.08f, 0.6f, 0.6f), fin), -20f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Nozzle", t, new Vector3(0f, 0f, -1.55f), new Vector3(0.6f, 0.15f, 0.6f), trim), 90f, 0f, 0f);
            NoShadow(Prim(PrimitiveType.Sphere, "Engine Glow", t, new Vector3(0f, 0f, -1.7f), new Vector3(0.5f, 0.5f, 0.25f), flame));
            Prim(PrimitiveType.Cylinder, "Antenna", t, new Vector3(0f, 0.75f, -0.2f), new Vector3(0.04f, 0.25f, 0.04f), leaf);
            Rot(Prim(PrimitiveType.Sphere, "Antenna Leaf", t, new Vector3(0.1f, 1.02f, -0.2f), new Vector3(0.25f, 0.05f, 0.12f), leaf), 0f, 0f, 25f);
            Rot(Prim(PrimitiveType.Sphere, "Antenna Leaf", t, new Vector3(-0.1f, 1.05f, -0.2f), new Vector3(0.25f, 0.05f, 0.12f), leaf), 0f, 0f, -25f);
            var thruster = Empty("Thruster Point", t, new Vector3(0f, 0f, -1.8f));
            return new ShipParts { Root = root, Thruster = thruster.transform };
        }

        // =====================================================================
        // Magma Beetle (1-2 boss): basalt shell with glowing cracks and a lava tail
        // =====================================================================

        public struct BeetleParts
        {
            public GameObject Root;
            public Transform Shell;
            public Renderer Tail;
        }

        /// <summary>Built around its body's center (y = 0 is the middle): the arena puts it 0.75 up.</summary>
        public static BeetleParts BuildMagmaBeetle(Transform parent, Material tailDim)
        {
            var root = Empty("Beetle Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material body = Mat("Beetle_Body", new Color(0.2f, 0.16f, 0.15f), 0.3f);
            Material shellMat = Mat("Beetle_Shell", new Color(0.3f, 0.22f, 0.2f), 0.4f);
            Material crack = Glow("Beetle_Crack", new Color(3f, 1.1f, 0.25f));
            Material eye = Glow("Beetle_Eye", new Color(3f, 2.4f, 0.4f));
            Material leg = Mat("Beetle_Leg", new Color(0.14f, 0.12f, 0.12f), 0.2f);
            const float y0 = -0.75f;   // Feet at -0.75 so the center is the pivot.

            Prim(PrimitiveType.Sphere, "Body", t, new Vector3(0f, y0 + 0.75f, 0f), new Vector3(1.7f, 1.15f, 2.0f), body);
            // The shell hinges at the back: it lifts open (rotating around X) when dizzy.
            var hinge = Empty("Shell Hinge", t, new Vector3(0f, y0 + 1.15f, -0.85f));
            var shellGo = Prim(PrimitiveType.Sphere, "Shell", hinge.transform, new Vector3(0f, 0.05f, 0.85f), new Vector3(1.95f, 0.95f, 2.25f), shellMat);
            var rng = new System.Random(3);
            for (int i = 0; i < 7; i++)
            {
                float a = -60f + i * 20f;
                var c = NoShadow(Prim(PrimitiveType.Cube, "Lava Crack", hinge.transform, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.55f, 0.46f, 0.85f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.2f - 0.1f),
                    new Vector3(0.06f, 0.05f, 0.6f + (float)rng.NextDouble() * 0.5f), crack));
                Rot(c, 0f, a * 0.6f, 0f);
            }
            NoShadow(Prim(PrimitiveType.Cube, "Center Seam", hinge.transform, new Vector3(0f, 0.49f, 0.85f), new Vector3(0.07f, 0.05f, 2.0f), crack));

            Prim(PrimitiveType.Sphere, "Head", t, new Vector3(0f, y0 + 0.62f, 1.1f), new Vector3(0.95f, 0.72f, 0.8f), body);
            for (int s = -1; s <= 1; s += 2)
            {
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", t, new Vector3(0.27f * s, y0 + 0.78f, 1.43f), Vector3.one * 0.18f, eye));
                Rot(Prim(PrimitiveType.Capsule, "Mandible", t, new Vector3(0.22f * s, y0 + 0.42f, 1.5f), new Vector3(0.12f, 0.25f, 0.12f), leg), 70f, -25f * s, 0f);
                for (int l = 0; l < 3; l++)
                    Rot(Prim(PrimitiveType.Capsule, "Leg", t, new Vector3(0.85f * s, y0 + 0.25f, 0.6f - l * 0.6f), new Vector3(0.12f, 0.32f, 0.12f), leg), 0f, 0f, 40f * s);
                Rot(Prim(PrimitiveType.Capsule, "Horn", t, new Vector3(0.18f * s, y0 + 1.05f, 1.25f), new Vector3(0.1f, 0.25f, 0.1f), shellMat), -40f, 0f, 20f * s);
            }
            var tail = NoShadow(Prim(PrimitiveType.Sphere, "Glowing Tail", t, new Vector3(0f, y0 + 0.6f, -1.05f), new Vector3(0.6f, 0.55f, 0.5f), tailDim));
            return new BeetleParts { Root = root, Shell = hinge.transform, Tail = tail.GetComponent<Renderer>() };
        }

        // =====================================================================
        // Storm-Crow Rival (1-3 boss): an indigo crow with a punk feather crest and a gold beak
        // =====================================================================

        public struct CrowParts
        {
            public GameObject Root;
            public Transform WingLeft, WingRight, Beak;
        }

        public static CrowParts BuildStormCrow(Transform parent)
        {
            var root = Empty("Crow Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material feathers = Mat("Crow_Feathers", new Color(0.2f, 0.2f, 0.38f), 0.35f);
            Material belly = Mat("Crow_Belly", new Color(0.36f, 0.38f, 0.6f), 0.3f);
            Material crest = Mat("Crow_Crest", new Color(0.95f, 0.35f, 0.75f), 0.4f, new Color(0.35f, 0.05f, 0.25f));
            Material gold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            Material eye = Glow("Crow_Eye", new Color(2.8f, 2.8f, 3.2f));
            Material wingMat = Mat("Crow_Wing", new Color(0.15f, 0.15f, 0.3f), 0.4f);
            Material storm = Glow("Crow_Storm", new Color(0.8f, 1.6f, 3f));

            Prim(PrimitiveType.Sphere, "Body", t, new Vector3(0f, 0.95f, 0f), new Vector3(1.0f, 1.15f, 0.9f), feathers);
            Prim(PrimitiveType.Sphere, "Belly", t, new Vector3(0f, 0.85f, 0.22f), new Vector3(0.7f, 0.8f, 0.55f), belly);
            Prim(PrimitiveType.Sphere, "Head", t, new Vector3(0f, 1.65f, 0.22f), Vector3.one * 0.62f, feathers);
            var beak = Rot(Prim(PrimitiveType.Capsule, "Beak", t, new Vector3(0f, 1.6f, 0.62f), new Vector3(0.16f, 0.24f, 0.13f), gold), 80f, 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", t, new Vector3(0.16f * s, 1.74f, 0.47f), Vector3.one * 0.1f, eye));
                Rot(Prim(PrimitiveType.Capsule, "Leg", t, new Vector3(0.18f * s, 0.2f, 0f), new Vector3(0.07f, 0.22f, 0.07f), gold), 0f, 0f, 0f);
                Prim(PrimitiveType.Sphere, "Foot", t, new Vector3(0.18f * s, 0.03f, 0.1f), new Vector3(0.22f, 0.06f, 0.3f), gold);
            }
            for (int i = 0; i < 3; i++)
                Rot(Prim(PrimitiveType.Capsule, "Crest Feather", t, new Vector3(0f, 2.0f + i * 0.02f, 0.15f - i * 0.15f), new Vector3(0.09f, 0.26f - i * 0.03f, 0.09f), crest), -25f - i * 20f, 0f, 0f);
            for (int i = 0; i < 3; i++)
                Rot(Prim(PrimitiveType.Capsule, "Tail Feather", t, new Vector3((i - 1) * 0.15f, 0.65f, -0.5f), new Vector3(0.12f, 0.35f, 0.06f), wingMat), -60f, (i - 1) * 18f, 0f);

            // Wings: a pivot at each shoulder, the feathers sticking out sideways.
            var wl = Empty("Wing Left", t, new Vector3(-0.42f, 1.15f, -0.05f));
            Prim(PrimitiveType.Sphere, "Feathers", wl.transform, new Vector3(-0.55f, -0.05f, 0f), new Vector3(1.2f, 0.16f, 0.6f), wingMat);
            NoShadow(Prim(PrimitiveType.Sphere, "Storm Tip", wl.transform, new Vector3(-1.1f, -0.05f, 0f), new Vector3(0.25f, 0.12f, 0.3f), storm));
            var wr = Empty("Wing Right", t, new Vector3(0.42f, 1.15f, -0.05f));
            Prim(PrimitiveType.Sphere, "Feathers", wr.transform, new Vector3(0.55f, -0.05f, 0f), new Vector3(1.2f, 0.16f, 0.6f), wingMat);
            NoShadow(Prim(PrimitiveType.Sphere, "Storm Tip", wr.transform, new Vector3(1.1f, -0.05f, 0f), new Vector3(0.25f, 0.12f, 0.3f), storm));
            return new CrowParts { Root = root, WingLeft = wl.transform, WingRight = wr.transform, Beak = beak.transform };
        }

        // =====================================================================
        // Hollow Warden (finale): a dark crystal heart with an orbiting ring of shards
        // =====================================================================

        public struct WardenParts
        {
            public GameObject Root;
            public Transform Ring;
            public Renderer Core;
        }

        /// <summary>Built around its center.</summary>
        public static WardenParts BuildWarden(Transform parent, Material coreCalm)
        {
            var root = Empty("Warden Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material shell = Mat("Warden_Shell", new Color(0.22f, 0.16f, 0.34f), 0.85f, new Color(0.08f, 0.03f, 0.15f));
            Material shard = Mat("Warden_Shard", new Color(0.5f, 0.4f, 0.8f), 0.9f, new Color(0.25f, 0.15f, 0.55f));
            Material eye = Glow("Warden_Eye", new Color(3f, 2.6f, 3.2f));

            // A cage of crystal plates around a glowing core ("hollow").
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                var plate = Prim(PrimitiveType.Cube, "Shell Plate", t, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.72f), new Vector3(0.75f, 1.9f, 0.18f), shell);
                plate.transform.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-8f, 0f, 0f);
            }
            Rot(Prim(PrimitiveType.Cube, "Crown", t, new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.6f, 0.6f), shell), 45f, 0f, 45f);
            Rot(Prim(PrimitiveType.Cube, "Keel", t, new Vector3(0f, -1.15f, 0f), new Vector3(0.5f, 0.5f, 0.5f), shell), 45f, 0f, 45f);
            var core = NoShadow(Prim(PrimitiveType.Sphere, "Core", t, Vector3.zero, Vector3.one * 0.95f, coreCalm));
            for (int s = -1; s <= 1; s += 2)
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", t, new Vector3(0.22f * s, 0.35f, 0.8f), new Vector3(0.16f, 0.08f, 0.05f), eye));

            var ring = Empty("Orbit Ring", t, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var s = Rot(Prim(PrimitiveType.Cube, "Orbit Shard", ring.transform, new Vector3(Mathf.Cos(a) * 1.7f, 0f, Mathf.Sin(a) * 1.7f), new Vector3(0.22f, 0.5f, 0.22f), shard), 0f, -i * 45f, 30f);
                NoShadow(s);
            }
            return new WardenParts { Root = root, Ring = ring.transform, Core = core.GetComponent<Renderer>() };
        }

        // =====================================================================
        // Props
        // =====================================================================

        /// <summary>A Power Core: a spinning golden crystal with a ring (arena rewards, pedestals).</summary>
        public static GameObject BuildPowerCore(Transform parent, Vector3 localPos, float scale = 1f)
        {
            var core = Empty("Power Core", parent, localPos);
            core.transform.localScale = Vector3.one * scale;
            var spin = Empty("Spin", core.transform, Vector3.zero);
            spin.AddComponent<World.FloatBob>();
            SetProps(spin.GetComponent<World.FloatBob>(), so => { Prop(so, "spinDegreesPerSecond").floatValue = 90f; Prop(so, "height").floatValue = 0.15f; });
            Material gold = Glow("FX_PowerCore", new Color(3f, 2.2f, 0.7f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Crystal", spin.transform, Vector3.zero, Vector3.one * 0.8f, gold), 45f, 0f, 45f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Ring", spin.transform, Vector3.zero, new Vector3(1.8f, 0.02f, 1.8f), Glow("FX_PowerCoreRing", new Color(1.6f, 1.4f, 2.4f))), 70f, 0f, 0f));
            return core;
        }

        /// <summary>A flower with a glowing bloom (decor; the ending grows lots of them).</summary>
        public static GameObject BuildFlower(Transform parent, Vector3 localPos, Color petal, float scale = 1f, int seed = 0)
        {
            var root = Empty("Flower", parent, localPos, seed * 47f);
            root.transform.localScale = Vector3.one * scale;
            Material stem = Mat("Flower_Stem", new Color(0.3f, 0.6f, 0.32f), 0.2f);
            string key = $"Flower_{Mathf.RoundToInt(petal.r * 10)}{Mathf.RoundToInt(petal.g * 10)}{Mathf.RoundToInt(petal.b * 10)}";
            Material bloom = Glow(key, petal * 1.8f);
            Material middle = Glow("Flower_Middle", new Color(2.4f, 2f, 0.6f));
            Prim(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.06f, 0.35f, 0.06f), stem);
            Rot(Prim(PrimitiveType.Sphere, "Leaf", root.transform, new Vector3(0.12f, 0.25f, 0f), new Vector3(0.25f, 0.05f, 0.12f), stem), 0f, 0f, 30f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                NoShadow(Prim(PrimitiveType.Sphere, "Petal", root.transform, new Vector3(Mathf.Cos(a) * 0.14f, 0.74f, Mathf.Sin(a) * 0.14f), new Vector3(0.2f, 0.06f, 0.2f), bloom));
            }
            NoShadow(Prim(PrimitiveType.Sphere, "Middle", root.transform, new Vector3(0f, 0.76f, 0f), Vector3.one * 0.12f, middle));
            return root;
        }
    }
}
