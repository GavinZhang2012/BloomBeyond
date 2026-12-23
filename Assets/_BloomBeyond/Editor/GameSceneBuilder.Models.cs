using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.World;
using Object = UnityEngine.Object;

namespace BloomBeyond.EditorTools
{
    // Procedural placeholder art: every plant is built from Unity primitives using a color palette
    // per Element and a silhouette per Shape. Swap the prefabs for real models later; the
    // PlantData assets just point at whatever prefab you give them.
    public static partial class GameSceneBuilder
    {
        private struct Palette
        {
            public Material Body, Accent, Stem, Leaf, Stalk;
        }

        private static Palette ElementPalette(Element e)
        {
            var p = new Palette
            {
                Stem = Mat("Plant_Stem", new Color(0.22f, 0.45f, 0.18f), 0f, 0.25f),
                Leaf = Mat("Plant_Leaf", new Color(0.18f, 0.52f, 0.20f), 0f, 0.35f),
                Stalk = Mat("Plant_MushroomStalk", new Color(0.86f, 0.80f, 0.70f), 0f, 0.2f),
            };
            switch (e)
            {
                case Element.Glow:
                    p.Body = Mat("Plant_Glow_Body", new Color(0.10f, 0.32f, 0.24f), 0f, 0.2f, new Color(0.03f, 0.25f, 0.16f));
                    p.Accent = Mat("Plant_Glow_Accent", new Color(0.3f, 1f, 0.75f), 0f, 0.4f, new Color(0.5f, 3.2f, 2f));
                    break;
                case Element.Ember:
                    p.Body = Mat("Plant_Ember_Body", new Color(0.85f, 0.15f, 0.04f), 0f, 0.7f, new Color(2f, 0.4f, 0.06f));
                    p.Accent = Mat("Plant_Ember_Accent", new Color(1f, 0.55f, 0.1f), 0f, 0.5f, new Color(3f, 1f, 0.15f));
                    break;
                case Element.Mist:
                    p.Body = Mat("Plant_Mist_Body", new Color(0.88f, 0.80f, 1f), 0f, 0.45f, new Color(0.5f, 0.4f, 0.9f));
                    p.Accent = Mat("Plant_Mist_Accent", new Color(1f, 0.85f, 0.4f), 0f, 0.5f, new Color(2.8f, 2.1f, 0.7f));
                    break;
                default:
                    p.Body = Mat("Plant_Frost_Body", new Color(0.55f, 0.78f, 0.98f), 0f, 0.85f, new Color(0.15f, 0.35f, 0.6f));
                    p.Accent = Mat("Plant_Frost_Accent", new Color(0.8f, 0.97f, 1f), 0f, 0.9f, new Color(0.7f, 1.9f, 3f));
                    p.Leaf = Mat("Plant_FrostLeaf", new Color(0.55f, 0.72f, 0.78f), 0f, 0.6f);
                    break;
            }
            return p;
        }

        private static Dictionary<string, GameObject> BuildPlantModels()
        {
            var models = new Dictionary<string, GameObject>();
            int seed = 1;
            foreach (PlantSpec s in PlantSpecs)
            {
                var root = new GameObject(s.Id + "_Model");
                if (s.Star) BuildStarSeedModel(root.transform);
                else
                {
                    Palette p = ElementPalette(s.Element);
                    var rng = new System.Random(seed++ * 31);
                    switch (s.Shape)
                    {
                        case Shape.Moss: BuildMoss(root.transform, p, rng); break;
                        case Shape.Fruit: BuildFruit(root.transform, p); break;
                        case Shape.Flower: BuildFlower(root.transform, p, floating: s.Element == Element.Mist); break;
                        default: BuildMushroom(root.transform, p); break;
                    }
                }
                models[s.Id] = SavePrefab(root, s.Id + "_Model");
            }
            return models;
        }

        private static void BuildMoss(Transform root, Palette p, System.Random rng)
        {
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f * Mathf.Deg2Rad;
                float radius = 0.05f + Rand(rng, 0f, 0.17f);
                float s = Rand(rng, 0.14f, 0.24f);
                Prim(PrimitiveType.Sphere, "Clump", root, new Vector3(Mathf.Cos(angle) * radius, 0.04f, Mathf.Sin(angle) * radius),
                     new Vector3(s, s * 0.55f, s), i % 3 == 0 ? p.Accent : p.Body);
            }
            for (int i = 0; i < 6; i++)   // Little glowing spore stalks.
            {
                float angle = (i * 60f + 20f) * Mathf.Deg2Rad;
                float h = Rand(rng, 0.08f, 0.16f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.13f, 0f, Mathf.Sin(angle) * 0.13f);
                Prim(PrimitiveType.Cylinder, "Stalk", root, pos + Vector3.up * h * 0.5f, new Vector3(0.012f, h * 0.5f, 0.012f), p.Stem);
                Prim(PrimitiveType.Sphere, "Spore", root, pos + Vector3.up * h, Vector3.one * 0.035f, p.Accent);
            }
        }

        private static void BuildFruit(Transform root, Palette p)
        {
            Prim(PrimitiveType.Cylinder, "Stem", root, new Vector3(0f, 0.22f, 0f), new Vector3(0.035f, 0.22f, 0.035f), p.Stem);
            for (int i = 0; i < 4; i++)   // Leaves
            {
                float a = i * 90f + 45f;
                var leaf = Prim(PrimitiveType.Sphere, "Leaf", root, Vector3.zero, new Vector3(0.22f, 0.025f, 0.09f), p.Leaf);
                leaf.transform.localRotation = Quaternion.Euler(0f, a, -18f);
                leaf.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.1f, 0.3f + i * 0.03f, 0f);
            }
            for (int i = 0; i < 5; i++)   // Hanging fruit
            {
                float a = i * 72f;
                Vector3 pos = Quaternion.Euler(0f, a, 0f) * new Vector3(0.12f, 0.36f + (i % 2) * 0.07f, 0f);
                var fruit = Prim(PrimitiveType.Capsule, "Fruit", root, pos, new Vector3(0.055f, 0.075f, 0.055f), p.Body);
                fruit.transform.localRotation = Quaternion.Euler(0f, a, 25f);
            }
            Prim(PrimitiveType.Sphere, "Bud", root, new Vector3(0f, 0.46f, 0f), Vector3.one * 0.05f, p.Accent);
        }

        private static void BuildFlower(Transform root, Palette p, bool floating)
        {
            Prim(PrimitiveType.Cylinder, "Stem", root, new Vector3(0f, 0.2f, 0f), new Vector3(0.018f, 0.2f, 0.018f), p.Stem);
            var leafA = Prim(PrimitiveType.Sphere, "Leaf", root, new Vector3(0.06f, 0.15f, 0f), new Vector3(0.14f, 0.02f, 0.06f), p.Leaf);
            leafA.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            var leafB = Prim(PrimitiveType.Sphere, "Leaf", root, new Vector3(-0.06f, 0.22f, 0f), new Vector3(0.14f, 0.02f, 0.06f), p.Leaf);
            leafB.transform.localRotation = Quaternion.Euler(0f, 180f, 25f);

            // Mist flowers float above the stem tip and bob ("floats while growing").
            var bloom = new GameObject("Bloom");
            bloom.transform.SetParent(root, false);
            bloom.transform.localPosition = new Vector3(0f, floating ? 0.55f : 0.42f, 0f);
            if (floating) bloom.AddComponent<FloatBob>();

            Prim(PrimitiveType.Sphere, "Core", bloom.transform, Vector3.zero, Vector3.one * 0.07f, p.Accent);
            for (int i = 0; i < 7; i++)
            {
                float a = i * (360f / 7f);
                var petal = Prim(PrimitiveType.Sphere, "Petal", bloom.transform, Vector3.zero, new Vector3(0.2f, 0.02f, 0.08f), p.Body);
                petal.transform.localRotation = Quaternion.Euler(0f, a, 22f);
                petal.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.09f, 0.03f, 0f);
            }
        }

        private static void BuildMushroom(Transform root, Palette p)
        {
            Vector3[] spots = { new Vector3(0f, 0f, 0f), new Vector3(0.14f, 0f, 0.06f), new Vector3(-0.1f, 0f, -0.1f) };
            float[] sizes = { 1f, 0.65f, 0.5f };
            for (int i = 0; i < 3; i++)
            {
                float s = sizes[i];
                Vector3 b = spots[i];
                Prim(PrimitiveType.Cylinder, "Stalk", root, b + new Vector3(0f, 0.14f * s, 0f), new Vector3(0.05f, 0.14f, 0.05f) * s, p.Stalk);
                Prim(PrimitiveType.Sphere, "Cap", root, b + new Vector3(0f, 0.29f * s, 0f), new Vector3(0.26f, 0.13f, 0.26f) * s, p.Body);
                for (int d = 0; d < 4; d++)
                {
                    float a = d * 90f + i * 30f;
                    Vector3 dot = Quaternion.Euler(0f, a, 0f) * new Vector3(0.08f * s, 0.33f * s, 0f);
                    Prim(PrimitiveType.Sphere, "Spot", root, b + dot, Vector3.one * 0.03f * s, p.Accent);
                }
            }
        }

        private static void BuildStarSeedModel(Transform root)
        {
            Prim(PrimitiveType.Cylinder, "Stem", root, new Vector3(0f, 0.2f, 0f), new Vector3(0.025f, 0.2f, 0.025f), Mat("Plant_StarStem", new Color(0.9f, 0.85f, 0.6f), 0.6f, 0.8f, new Color(0.6f, 0.5f, 0.2f)));
            var bloom = new GameObject("StarBloom");
            bloom.transform.SetParent(root, false);
            bloom.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var bob = bloom.AddComponent<FloatBob>();
            SetProps(bob, so => so.FindProperty("spinDegreesPerSecond").floatValue = 25f);

            Prim(PrimitiveType.Sphere, "Core", bloom.transform, Vector3.zero, Vector3.one * 0.12f, Glow("Plant_StarCore", new Color(4f, 3.6f, 2.4f)));
            for (int e = 0; e < 4; e++)
            {
                Palette p = ElementPalette((Element)e);
                for (int i = 0; i < 3; i++)
                {
                    float a = e * 90f + i * 30f - 30f;
                    var petal = Prim(PrimitiveType.Sphere, "Petal", bloom.transform, Vector3.zero, new Vector3(0.24f, 0.02f, 0.08f), p.Accent);
                    petal.transform.localRotation = Quaternion.Euler(0f, a, 18f + i * 8f);
                    petal.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.12f, 0.02f * i, 0f);
                }
                Prim(PrimitiveType.Sphere, "Orb", bloom.transform, Quaternion.Euler(0f, e * 90f + 45f, 0f) * new Vector3(0.28f, 0.1f, 0f), Vector3.one * 0.04f, p.Accent);
            }
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            NoShadowSmall(go);
            string path = $"{Root}/Prefabs/Plants/{name}.prefab";
            // A prefab = Godot's saved PackedScene (.tscn) you can instance anywhere.
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Tiny plant parts don't need to cast shadows (saves GPU time on laptops).</summary>
        private static void NoShadowSmall(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (r.transform.lossyScale.magnitude < 0.12f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Places a plant model in the scene (not in a pot), e.g. as planet scenery.</summary>
        private static GameObject PlacePlant(string plantId, Transform parent, Vector3 localPos, float scale)
        {
            PlantData p = plants[plantId];
            if (p.PlantModelPrefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p.PlantModelPrefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            go.transform.localRotation = Quaternion.Euler(0f, localPos.x * 37f % 360f, 0f);
            return go;
        }

        // =====================================================================
        // Aliens (built facing local +Z; rotate the root to aim them)
        // =====================================================================

        private enum Species { Frog, Nomad, Bird, Moth }

        private static GameObject BuildAlien(Species species, Transform parent, Vector3 localPos, float yRotation, float scale = 1f, string name = null)
        {
            var root = Empty(name ?? species.ToString(), parent, localPos, yRotation);
            root.transform.localScale = Vector3.one * scale;
            Transform body = Empty("Body", root.transform, Vector3.zero).transform;
            Material black = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0f, 0.95f);

            switch (species)
            {
                case Species.Frog:
                {
                    Material skin = Mat("Alien_FrogSkin", new Color(0.30f, 0.62f, 0.32f), 0f, 0.6f, new Color(0.02f, 0.08f, 0.03f));
                    Material belly = Mat("Alien_FrogBelly", new Color(0.82f, 0.88f, 0.58f), 0f, 0.4f);
                    Material gold = Mat("Alien_Gold", new Color(1f, 0.78f, 0.3f), 1f, 0.85f, new Color(0.4f, 0.28f, 0.05f));
                    Prim(PrimitiveType.Sphere, "Body", body, new Vector3(0f, 0.38f, 0f), new Vector3(0.8f, 0.62f, 0.72f), skin);
                    Prim(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, 0.34f, 0.17f), new Vector3(0.56f, 0.46f, 0.42f), belly);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.18f * s, 0.7f, 0.12f), Vector3.one * 0.22f, skin);
                        Prim(PrimitiveType.Sphere, "Pupil", body, new Vector3(0.19f * s, 0.73f, 0.22f), Vector3.one * 0.1f, black);
                        Prim(PrimitiveType.Sphere, "Foot", body, new Vector3(0.24f * s, 0.05f, 0.22f), new Vector3(0.24f, 0.08f, 0.3f), skin);
                    }
                    for (int i = 0; i < 7; i++)   // Shiny necklace: they love shiny things!
                    {
                        float a = (i - 3) * 22f * Mathf.Deg2Rad;
                        Prim(PrimitiveType.Sphere, "Bead", body, new Vector3(Mathf.Sin(a) * 0.3f, 0.52f - Mathf.Cos(a) * 0.04f, 0.22f + Mathf.Cos(a) * 0.06f), Vector3.one * 0.06f, gold);
                    }
                    break;
                }
                case Species.Nomad:
                {
                    Material skin = Mat("Alien_NomadSkin", new Color(0.62f, 0.48f, 0.36f), 0f, 0.3f);
                    Material shell = Mat("Alien_NomadShell", new Color(0.36f, 0.30f, 0.28f), 0f, 0.15f);
                    Material scarf = Mat("Alien_NomadScarf", new Color(0.75f, 0.32f, 0.18f), 0f, 0.2f);
                    Material eye = Glow("Alien_NomadEye", new Color(3f, 1.4f, 0.3f));
                    Material wood = Mat("Wood", new Color(0.42f, 0.27f, 0.16f), 0f, 0.35f);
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
                    Material feathers = Mat("Alien_BirdFeathers", new Color(1f, 0.72f, 0.82f), 0f, 0.35f);
                    Material head = Mat("Alien_BirdHead", new Color(0.97f, 0.95f, 1f), 0f, 0.35f);
                    Material wing = Mat("Alien_BirdWing", new Color(0.6f, 0.78f, 1f), 0f, 0.4f, new Color(0.05f, 0.1f, 0.25f));
                    Material beak = Mat("Alien_BirdBeak", new Color(1f, 0.65f, 0.2f), 0f, 0.6f);
                    Prim(PrimitiveType.Sphere, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.58f, 0.46f), feathers);
                    Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.0f, 0.08f), Vector3.one * 0.32f, head);
                    Rot(Prim(PrimitiveType.Capsule, "Beak", body, new Vector3(0f, 0.98f, 0.27f), new Vector3(0.06f, 0.1f, 0.06f), beak), 90f, 0f, 0f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.09f * s, 1.04f, 0.2f), Vector3.one * 0.05f, black);
                        Rot(Prim(PrimitiveType.Sphere, "Wing", body, new Vector3(0.28f * s, 0.65f, -0.02f), new Vector3(0.1f, 0.42f, 0.34f), wing), 0f, 0f, 18f * s);
                        Prim(PrimitiveType.Cylinder, "Leg", body, new Vector3(0.1f * s, 0.18f, 0f), new Vector3(0.03f, 0.18f, 0.03f), beak);
                    }
                    for (int i = -1; i <= 1; i++)
                        Rot(Prim(PrimitiveType.Capsule, "Crest", body, new Vector3(i * 0.05f, 1.2f, 0.02f - Mathf.Abs(i) * 0.04f), new Vector3(0.04f, 0.1f, 0.04f), wing), -15f, 0f, i * 20f);
                    Rot(Prim(PrimitiveType.Sphere, "Tail", body, new Vector3(0f, 0.45f, -0.26f), new Vector3(0.24f, 0.06f, 0.3f), wing), -25f, 0f, 0f);
                    break;
                }
                default:
                {
                    Material fluff = Mat("Alien_MothFluff", new Color(0.95f, 0.95f, 0.98f), 0f, 0.05f);
                    Material wing = Clear("Alien_MothWing", new Color(0.8f, 0.75f, 1f, 0.45f), 0.6f, new Color(0.15f, 0.12f, 0.3f));
                    Material tip = Glow("Alien_MothAntenna", new Color(0.8f, 1.8f, 3f));
                    Prim(PrimitiveType.Capsule, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.42f, 0.45f, 0.4f), fluff);
                    Prim(PrimitiveType.Sphere, "Ruff", body, new Vector3(0f, 0.88f, 0.02f), new Vector3(0.5f, 0.22f, 0.45f), fluff);
                    Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.02f, 0.05f), Vector3.one * 0.3f, fluff);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0.09f * s, 1.04f, 0.15f), Vector3.one * 0.1f, black);
                        NoShadow(Rot(Prim(PrimitiveType.Sphere, "Wing", body, new Vector3(0.36f * s, 0.85f, -0.12f), new Vector3(0.05f, 0.7f, 0.55f), wing), 0f, -20f * s, 25f * s));
                        Rot(Prim(PrimitiveType.Cylinder, "Antenna", body, new Vector3(0.07f * s, 1.25f, 0.08f), new Vector3(0.012f, 0.12f, 0.012f), fluff), 0f, 0f, -20f * s);
                        Prim(PrimitiveType.Sphere, "AntennaTip", body, new Vector3(0.12f * s, 1.37f, 0.08f), Vector3.one * 0.05f, tip);
                    }
                    break;
                }
            }

            body.gameObject.AddComponent<AlienIdle>();
            NoShadowSmall(root);
            return root;
        }
    }
}
