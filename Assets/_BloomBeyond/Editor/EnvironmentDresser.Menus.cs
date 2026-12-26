using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Menus: the worlds on the Title screen and the Galaxy Map become the detailed planet models
    /// (KIT_<Biome>_Planet_Planet from Blender/env/planet_build.py), fitted to the old spheres; the Ending's meadow
    /// gets a ring of kit scenery around the friends' hill. Locked planets keep their grey "locked" material.
    /// </summary>
    internal static partial class EnvironmentDresser
    {
        internal class MenuRecipe
        {
            public Dictionary<string, string> Planets = new Dictionary<string, string>();   // root name prefix → biome
            public string[] HideUnder = { "Feature", "Bloom Patch" };                        // old surface bumps
            public string RingBiome;                                                         // scenery ring (Ending)
            public Vector3 RingCenter;
            public float RingInner = 16f;
        }

        private static readonly Dictionary<string, MenuRecipe> MenuRecipes = new Dictionary<string, MenuRecipe>
        {
            ["Title"] = new MenuRecipe { Planets = { ["Title World"] = "Marsh" } },
            ["GalaxyMap"] = new MenuRecipe { Planets = { ["Planet 1-1"] = "Marsh", ["Planet 1-2"] = "Cinder", ["Planet 1-3"] = "Sky", ["Planet F"] = "Hollow" } },
            ["Ending"] = new MenuRecipe { RingBiome = "Sky", RingCenter = Vector3.zero, RingInner = 16f },
            // Chapter 2: its planets keep their own code-built looks (so they don't read as chapter 1's worlds).
            ["Ending_Ch2"] = new MenuRecipe { RingBiome = "Marsh", RingCenter = Vector3.zero, RingInner = 16f },
        };

        private static int DressMenu(string sceneName)
        {
            MenuRecipe r = MenuRecipes[sceneName];
            int n = 0;
            var rng = new System.Random(Hash(sceneName));
            var roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var kv in r.Planets)
            {
                var kit = LoadKit(kv.Value);
                Piece piece = kit != null && kit.TryGetValue("Planet", out var list) ? list[0] : null;
                if (piece == null) { Debug.LogWarning($"[Bloom Beyond] {sceneName}: no planet model in the {kv.Value} kit"); continue; }
                foreach (Transform root in roots.Where(t => t.name.StartsWith(kv.Key)))
                {
                    foreach (MeshRenderer body in root.GetComponentsInChildren<MeshRenderer>(true).Where(m => m.name == "Body").ToArray())
                    {
                        var go = PutGo(body.transform.parent, piece, body.bounds.center, 0f, 1f, false);
                        go.name = "Planet Model";
                        go.transform.localPosition = body.transform.localPosition;
                        go.transform.localRotation = Quaternion.Euler(Rand(rng, -20f, 20f), Rand(rng, 0f, 360f), Rand(rng, -20f, 20f));
                        go.transform.localScale = body.transform.localScale / 2.05f;   // the sphere mesh is 1 wide; the model's radius is ~1
                        UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, 0);     // it spins with its parent
                        if (body.transform.parent.name == "Locked")
                        {
                            var mr = go.GetComponent<MeshRenderer>();
                            mr.sharedMaterials = Enumerable.Repeat(body.sharedMaterial, mr.sharedMaterials.Length).ToArray();
                        }
                        body.enabled = false;
                        n++;
                    }
                    foreach (MeshRenderer bump in root.GetComponentsInChildren<MeshRenderer>(true).Where(m => r.HideUnder.Contains(m.name)))
                        bump.enabled = false;
                }
            }

            if (r.RingBiome != null)
            {
                var kit = LoadKit(r.RingBiome);
                if (kit != null)
                {
                    var root = new GameObject($"Environment (Kit {r.RingBiome})").transform;
                    void Ring(string role, int count, float r0, float r1, float y, float s0, float s1)
                    {
                        if (!kit.ContainsKey(role)) return;
                        for (int i = 0; i < count; i++)
                        {
                            float a = (i + Rand(rng, -0.35f, 0.35f)) / count * Mathf.PI * 2f;
                            float rad = Rand(rng, r0, r1);
                            var pos = r.RingCenter + new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                            Vector3 toCenter = (r.RingCenter - pos); toCenter.y = 0f;
                            var go = PutGo(root, Pick(kit, role, rng), pos, 0f, Rand(rng, s0, s1), role != "Bg");
                            if (go == null) continue;
                            go.transform.rotation = Quaternion.LookRotation(-toCenter.normalized) * Quaternion.Euler(0f, Rand(rng, -35f, 35f), 0f);
                            n++;
                        }
                    }
                    Ring("MgS", 22, r.RingInner, r.RingInner + 8f, -0.05f, 0.9f, 1.3f);
                    Ring("MgM", 16, r.RingInner + 6f, r.RingInner + 18f, -0.1f, 1.1f, 1.5f);
                    Ring("MgL", 12, r.RingInner + 16f, r.RingInner + 32f, -0.2f, 1.4f, 2.0f);
                    Ring("Bg", 18, r.RingInner + 55f, r.RingInner + 85f, -2f, 1.6f, 2.4f);
                }
            }
            Debug.Log($"[Bloom Beyond] {sceneName}: menu dressing, {n} pieces");
            return n;
        }
    }
}
