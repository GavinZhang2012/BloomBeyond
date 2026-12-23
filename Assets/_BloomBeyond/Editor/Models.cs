using UnityEngine;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Placeholder character models built from primitives (spheres, capsules, cylinders).
    /// Every model is built FACING +Z, standing on y = 0. Rotate its root to aim it.
    /// They're meant to be replaced by Blender models later: keep the same pivot (feet) and facing.
    /// "using static Kit" lets us write Mat(...) instead of Kit.Mat(...).
    /// </summary>
    internal static partial class Models
    {
        public enum Species { Frog, Nomad, Bird, Moth }

        // =====================================================================
        // The hero: a little space botanist with a sprout on the helmet and a leaf-blade
        // =====================================================================

        public static GameObject BuildHero(Transform parent)
        {
            var root = Empty("Hero Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material suit = Mat("Hero_Suit", new Color(0.96f, 0.94f, 0.9f), 0.35f);
            Material trim = Mat("Hero_Trim", new Color(0.36f, 0.78f, 0.72f), 0.3f);
            Material pack = Mat("Hero_Pack", new Color(1f, 0.55f, 0.45f), 0.3f);
            Material visor = Mat("Hero_Visor", new Color(0.08f, 0.1f, 0.2f), 0.9f, new Color(0.05f, 0.15f, 0.3f));
            Material boot = Mat("Hero_Boot", new Color(0.25f, 0.27f, 0.35f), 0.3f);
            Material leaf = Mat("Hero_Leaf", new Color(0.4f, 0.85f, 0.45f), 0.3f, new Color(0.1f, 0.5f, 0.15f));
            Material blade = Glow("Hero_Blade", new Color(0.6f, 2.4f, 1.5f));

            Prim(PrimitiveType.Capsule, "Body", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.38f, 0.5f), suit);
            Prim(PrimitiveType.Cylinder, "Belt", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.57f, 0.04f, 0.52f), trim);
            Prim(PrimitiveType.Sphere, "Helmet", t, new Vector3(0f, 1.12f, 0f), Vector3.one * 0.62f, suit);
            Prim(PrimitiveType.Sphere, "Visor", t, new Vector3(0f, 1.12f, 0.16f), new Vector3(0.48f, 0.36f, 0.34f), visor);
            Prim(PrimitiveType.Cube, "Backpack", t, new Vector3(0f, 0.7f, -0.3f), new Vector3(0.4f, 0.45f, 0.2f), pack);
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Capsule, "Boot", t, new Vector3(0.13f * s, 0.12f, 0.04f), new Vector3(0.2f, 0.12f, 0.24f), boot);
                Rot(Prim(PrimitiveType.Capsule, "Arm", t, new Vector3(0.3f * s, 0.62f, 0f), new Vector3(0.14f, 0.2f, 0.14f), suit), 0f, 0f, 15f * s);
            }
            // The sprout on top: a tiny botanist's signature.
            Prim(PrimitiveType.Cylinder, "Sprout Stem", t, new Vector3(0f, 1.5f, 0f), new Vector3(0.025f, 0.08f, 0.025f), leaf);
            Rot(Prim(PrimitiveType.Sphere, "Sprout Leaf", t, new Vector3(0.07f, 1.6f, 0f), new Vector3(0.16f, 0.04f, 0.08f), leaf), 0f, 0f, 25f);
            Rot(Prim(PrimitiveType.Sphere, "Sprout Leaf", t, new Vector3(-0.07f, 1.62f, 0f), new Vector3(0.16f, 0.04f, 0.08f), leaf), 0f, 0f, -25f);
            // Leaf-blade held in the right hand (points forward and up).
            NoShadow(Rot(Prim(PrimitiveType.Capsule, "Leaf Blade", t, new Vector3(0.36f, 0.75f, 0.28f), new Vector3(0.08f, 0.32f, 0.03f), blade), 50f, 0f, 0f));
            return root;
        }

        // =====================================================================
        // Marsh-Toad Bandit (boss): big swamp toad, red bandana mask, sack of stolen lanterns
        // =====================================================================

        public struct ToadParts
        {
            public GameObject Root;
            public Transform Mouth, ThroatSac;
        }

        public static ToadParts BuildMarshToad(Transform parent)
        {
            var root = Empty("Toad Model", parent, Vector3.zero);
            Transform t = root.transform;
            Material skin = Mat("Toad_Skin", new Color(0.42f, 0.52f, 0.28f), 0.45f);
            Material wart = Mat("Toad_Wart", new Color(0.3f, 0.38f, 0.2f), 0.3f);
            Material belly = Mat("Toad_Belly", new Color(0.93f, 0.86f, 0.6f), 0.3f);
            Material bandana = Mat("Toad_Bandana", new Color(0.86f, 0.22f, 0.22f), 0.3f);
            Material eye = Mat("Toad_Eye", new Color(1f, 0.85f, 0.3f), 0.8f, new Color(0.4f, 0.3f, 0.05f));
            Material pupil = Mat("Toad_Pupil", new Color(0.02f, 0.02f, 0.03f), 0.9f);
            Material sack = Mat("Toad_Sack", new Color(0.55f, 0.4f, 0.26f), 0.15f);
            Material lantern = Glow("Toad_StolenLantern", new Color(2.6f, 1.5f, 0.5f));
            Material sac = Glow("Toad_ThroatSac", new Color(0.6f, 2.2f, 1.6f));

            Prim(PrimitiveType.Sphere, "Body", t, new Vector3(0f, 0.7f, 0f), new Vector3(2.1f, 1.35f, 1.8f), skin);
            Prim(PrimitiveType.Sphere, "Belly", t, new Vector3(0f, 0.55f, 0.45f), new Vector3(1.5f, 0.95f, 1.05f), belly);
            var rng = new System.Random(7);
            for (int i = 0; i < 10; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float h = 0.75f + (float)rng.NextDouble() * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.95f, h, Mathf.Sin(a) * 0.8f - 0.1f);
                if (p.z > 0.4f) continue;   // Warts on the back and sides, not the belly.
                Prim(PrimitiveType.Sphere, "Wart", t, p, Vector3.one * 0.16f, wart);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Sphere, "Eye Bump", t, new Vector3(0.45f * s, 1.3f, 0.35f), Vector3.one * 0.55f, skin);
                Prim(PrimitiveType.Sphere, "Eye", t, new Vector3(0.47f * s, 1.36f, 0.55f), Vector3.one * 0.34f, eye);
                Prim(PrimitiveType.Sphere, "Pupil", t, new Vector3(0.48f * s, 1.37f, 0.7f), new Vector3(0.22f, 0.12f, 0.08f), pupil);
                Prim(PrimitiveType.Sphere, "Front Foot", t, new Vector3(0.55f * s, 0.08f, 0.65f), new Vector3(0.5f, 0.15f, 0.45f), skin);
                Prim(PrimitiveType.Sphere, "Back Leg", t, new Vector3(0.85f * s, 0.3f, -0.35f), new Vector3(0.55f, 0.55f, 0.8f), skin);
            }
            // Bandit mask: a band across the eyes with two tails flapping behind.
            Prim(PrimitiveType.Cylinder, "Bandana", t, new Vector3(0f, 1.3f, 0.12f), new Vector3(1.35f, 0.09f, 1.2f), bandana);
            Rot(Prim(PrimitiveType.Capsule, "Bandana Tail", t, new Vector3(0.18f, 1.18f, -0.62f), new Vector3(0.12f, 0.3f, 0.05f), bandana), 60f, 0f, 20f);
            Rot(Prim(PrimitiveType.Capsule, "Bandana Tail", t, new Vector3(-0.12f, 1.1f, -0.6f), new Vector3(0.12f, 0.26f, 0.05f), bandana), 70f, 0f, -15f);
            // Wide grin.
            Rot(Prim(PrimitiveType.Capsule, "Mouth", t, new Vector3(0f, 0.92f, 0.86f), new Vector3(0.06f, 0.5f, 0.06f), pupil), 0f, 0f, 90f);
            // Glowing throat sac (swells before he spits).
            var sacGo = NoShadow(Prim(PrimitiveType.Sphere, "Throat Sac", t, new Vector3(0f, 0.72f, 0.88f), new Vector3(0.6f, 0.45f, 0.4f), sac));
            var mouth = Empty("Mouth Point", t, new Vector3(0f, 0.95f, 1.15f));
            // The loot: a sack of the frogs' lanterns.
            Prim(PrimitiveType.Sphere, "Loot Sack", t, new Vector3(0f, 1.25f, -0.75f), new Vector3(0.85f, 0.75f, 0.7f), sack);
            for (int i = 0; i < 3; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Stolen Lantern", t, new Vector3(-0.25f + i * 0.25f, 1.62f + (i % 2) * 0.08f, -0.7f), new Vector3(0.18f, 0.22f, 0.18f), lantern));

            return new ToadParts { Root = root, Mouth = mouth.transform, ThroatSac = sacGo.transform };
        }

        // =====================================================================
        // Aliens (planet NPCs). Same models as the farming prototype.
        // =====================================================================

        public static GameObject BuildAlien(Species species, Transform parent, Vector3 localPos, float yRotation, float scale = 1f, string name = null)
        {
            var root = Empty(name ?? species.ToString(), parent, localPos, yRotation);
            root.transform.localScale = Vector3.one * scale;
            Transform body = Empty("Body", root.transform, Vector3.zero).transform;
            Material black = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);

            switch (species)
            {
                case Species.Frog:
                {
                    Material skin = Mat("Alien_FrogSkin", new Color(0.35f, 0.72f, 0.42f), 0.5f);
                    Material belly = Mat("Alien_FrogBelly", new Color(0.88f, 0.92f, 0.65f), 0.3f);
                    Material gold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
                    Prim(PrimitiveType.Sphere, "Body", body, new Vector3(0f, 0.38f, 0f), new Vector3(0.8f, 0.62f, 0.72f), skin);
                    Prim(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, 0.34f, 0.17f), new Vector3(0.56f, 0.46f, 0.42f), belly);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.18f * s, 0.7f, 0.12f), Vector3.one * 0.22f, skin);
                        Prim(PrimitiveType.Sphere, "Pupil", body, new Vector3(0.19f * s, 0.73f, 0.22f), Vector3.one * 0.1f, black);
                        Prim(PrimitiveType.Sphere, "Foot", body, new Vector3(0.24f * s, 0.05f, 0.22f), new Vector3(0.24f, 0.08f, 0.3f), skin);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i - 3) * 22f * Mathf.Deg2Rad;
                        Prim(PrimitiveType.Sphere, "Bead", body, new Vector3(Mathf.Sin(a) * 0.3f, 0.52f - Mathf.Cos(a) * 0.04f, 0.22f + Mathf.Cos(a) * 0.06f), Vector3.one * 0.06f, gold);
                    }
                    break;
                }
                case Species.Nomad:
                {
                    Material skin = Mat("Alien_NomadSkin", new Color(0.66f, 0.52f, 0.4f), 0.3f);
                    Material shell = Mat("Alien_NomadShell", new Color(0.4f, 0.34f, 0.32f), 0.15f);
                    Material scarf = Mat("Alien_NomadScarf", new Color(0.85f, 0.4f, 0.25f), 0.2f);
                    Material eye = Glow("Alien_NomadEye", new Color(3f, 1.4f, 0.3f));
                    Material wood = Mat("Wood", new Color(0.45f, 0.3f, 0.18f), 0.3f);
                    Prim(PrimitiveType.Capsule, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.55f, 0.5f), skin);
                    Prim(PrimitiveType.Sphere, "Shell", body, new Vector3(0f, 0.75f, -0.18f), new Vector3(0.95f, 0.85f, 0.8f), shell);
                    Prim(PrimitiveType.Cylinder, "Scarf", body, new Vector3(0f, 1.0f, 0.05f), new Vector3(0.42f, 0.05f, 0.42f), scarf);
                    Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.18f, 0.14f), Vector3.one * 0.32f, skin);
                    for (int s = -1; s <= 1; s += 2)
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.07f * s, 1.21f, 0.29f), Vector3.one * 0.05f, eye);
                    Prim(PrimitiveType.Cylinder, "Staff", body, new Vector3(0.38f, 0.8f, 0.12f), new Vector3(0.04f, 0.8f, 0.04f), wood);
                    break;
                }
                case Species.Bird:
                {
                    Material feathers = Mat("Alien_BirdFeathers", new Color(1f, 0.75f, 0.85f), 0.35f);
                    Material head = Mat("Alien_BirdHead", new Color(0.97f, 0.95f, 1f), 0.35f);
                    Material wing = Mat("Alien_BirdWing", new Color(0.62f, 0.8f, 1f), 0.4f);
                    Material beak = Mat("Alien_BirdBeak", new Color(1f, 0.68f, 0.25f), 0.5f);
                    Prim(PrimitiveType.Sphere, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.58f, 0.46f), feathers);
                    Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.0f, 0.08f), Vector3.one * 0.32f, head);
                    Rot(Prim(PrimitiveType.Capsule, "Beak", body, new Vector3(0f, 0.98f, 0.27f), new Vector3(0.06f, 0.1f, 0.06f), beak), 90f, 0f, 0f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.09f * s, 1.04f, 0.2f), Vector3.one * 0.05f, black);
                        Rot(Prim(PrimitiveType.Sphere, "Wing", body, new Vector3(0.28f * s, 0.65f, -0.02f), new Vector3(0.1f, 0.42f, 0.34f), wing), 0f, 0f, 18f * s);
                        Prim(PrimitiveType.Cylinder, "Leg", body, new Vector3(0.1f * s, 0.18f, 0f), new Vector3(0.03f, 0.18f, 0.03f), beak);
                    }
                    Rot(Prim(PrimitiveType.Sphere, "Tail", body, new Vector3(0f, 0.45f, -0.26f), new Vector3(0.24f, 0.06f, 0.3f), wing), -25f, 0f, 0f);
                    break;
                }
                default:
                {
                    Material fluff = Mat("Alien_MothFluff", new Color(0.95f, 0.95f, 0.98f), 0.05f);
                    Material wing = Clear("Alien_MothWing", new Color(0.8f, 0.75f, 1f, 0.5f), 0.6f);
                    Material tip = Glow("Alien_MothAntenna", new Color(0.8f, 1.8f, 3f));
                    Prim(PrimitiveType.Capsule, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.42f, 0.45f, 0.4f), fluff);
                    Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.02f, 0.05f), Vector3.one * 0.3f, fluff);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.09f * s, 1.04f, 0.15f), Vector3.one * 0.1f, black);
                        NoShadow(Rot(Prim(PrimitiveType.Sphere, "Wing", body, new Vector3(0.36f * s, 0.85f, -0.12f), new Vector3(0.05f, 0.7f, 0.55f), wing), 0f, -20f * s, 25f * s));
                        Prim(PrimitiveType.Sphere, "AntennaTip", body, new Vector3(0.12f * s, 1.37f, 0.08f), Vector3.one * 0.05f, tip);
                    }
                    break;
                }
            }
            body.gameObject.AddComponent<AlienIdle>();
            return root;
        }
    }
}
