using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.Combat;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Dresses a side-view level with the Blender biome kits (Blender/env/kit_build.py →
    /// Art/Environment/Kits/Kit_<Biome>.fbx), the way the boss arenas are dressed, but laid out by rule so it
    /// works for a level of ANY length, indoor or outdoor, in any biome. Called for every scene from
    /// ArenaKit.Save; scenes without a recipe (planets, menus, the hand-built boss arenas) are left alone.
    ///
    /// The level's extent comes from its ArenaCamera (side-scroll minX/maxX, or the fixed ±15 m of a duel),
    /// and everything follows the shared side-view layout: stage floor top at y 0, stage from z -2 to 3,
    /// orthographic camera looking down +z. So nothing here depends on one particular level.
    ///
    ///   Lip    along the stage front (z ≈ -2.2), always below y -0.1, so it never hides feet
    ///   Frame  tall pieces at both ends of the level
    ///   Low    small pieces on the back of the stage (z 2.2–2.9), under 1 m, behind the fighters
    ///   Mid    S/M/L pieces behind the stage (z 4–14 outdoors, 3.6–7.4 inside), the midground
    ///   Float  drifting pieces (bob gently)
    ///   Bg     far skyline (outdoors only), fogged by distance
    ///   Wall   back-wall segments + Hang pieces from the ceiling (indoors only)
    ///
    /// A recipe also lists the placeholder primitives it replaces ("Backdrop Piece", "Stalactite"...), which are
    /// deleted. Colliders are never touched: all scenery is visual only.
    /// </summary>
    internal static partial class EnvironmentDresser
    {
        internal class Recipe
        {
            public string Biome;                 // Marsh, Cinder, Sky, Hollow
            public bool Indoor;
            public bool Lip = true, Frame = true, Low = true, Mid = true, Float = true, Bg = true;
            public bool BackGround = true;       // a ground slab behind the stage for mid pieces to stand on
            public float MidNear = 4f;           // keep the midground behind this z (hand-built props in front)
            public float Density = 1f;
            public string[] Strip = new string[0];
        }

        private static readonly string[] GauntletStrip = { "Backdrop Piece", "Stalactite", "Glow Column" };

        /// <summary>Scene name → how to dress it. The single place to add a new side-view level.</summary>
        private static readonly Dictionary<string, Recipe> Recipes = new Dictionary<string, Recipe>
        {
            ["Story_1-1_ColdOpen"] = new Recipe { Biome = "Marsh", BackGround = false, Strip = new[] { "Shroom Stem", "Shroom Cap" } },
            ["Fight_1-2_EmberPass"] = new Recipe { Biome = "Cinder", Indoor = true, Strip = new[] { "Rock Spire", "Stalactite", "Lavafall" } },
            ["Fight_1-1_Hideout"] = new Recipe { Biome = "Marsh", Indoor = true, Density = 0.75f, Strip = GauntletStrip },
            ["Fight_1-2_ScorchCamp"] = new Recipe { Biome = "Cinder", Strip = GauntletStrip },
            ["Fight_1-3_Belfry"] = new Recipe { Biome = "Sky", BackGround = false, Strip = GauntletStrip },
            ["Fight_1-3_Gallery"] = new Recipe { Biome = "Sky", BackGround = false, Strip = GauntletStrip },
            ["Fight_1-3_Overture"] = new Recipe { Biome = "Sky", BackGround = false, Strip = GauntletStrip },
            ["Fight_F_Barracks"] = new Recipe { Biome = "Hollow", Indoor = true, Strip = GauntletStrip },
            ["Fight_F_Echoes"] = new Recipe { Biome = "Hollow", Indoor = true, Strip = GauntletStrip },
            ["Fight_F_Vanguard"] = new Recipe { Biome = "Hollow", Indoor = true, Strip = GauntletStrip },
            // Duels are hand-built sets; the kits only add what's missing around them.
            ["Duel_1-2_Brakka"] = new Recipe { Biome = "Cinder", Indoor = true, Frame = false, Mid = false, Float = false, BackGround = false },
            ["Duel_1-3_Zephyra"] = new Recipe { Biome = "Sky", Frame = false, BackGround = false, MidNear = 6f, Strip = new[] { "Far Cloud" } },
            ["Duel_1-3_Kestrel"] = new Recipe { Biome = "Sky", Lip = false, Frame = false, Low = false, BackGround = false, MidNear = 13f, Strip = new[] { "Cloud Sea" } },
            ["SideQuest_SunkenDojo"] = new Recipe { Biome = "Marsh", BackGround = false, MidNear = 6.5f },
            ["SideQuest_IronDuel"] = new Recipe { Biome = "Cinder", Strip = GauntletStrip },
            ["SideQuest_SkyGauntlet"] = new Recipe { Biome = "Sky", BackGround = false, Strip = GauntletStrip },
            ["TestRoom_Phase1"] = new Recipe { Biome = "Marsh", BackGround = false, Strip = new[] { "Shroom Stem", "Shroom Cap" } },
            // Chapter 2 story fights reuse the chapter 1 kits.
            ["Fight_2-1_BilgeGrotto"] = new Recipe { Biome = "Reef", Indoor = true, Density = 0.75f, Strip = GauntletStrip },
            ["Fight_2-2_HowlingDen"] = new Recipe { Biome = "Frost", BackGround = false, Strip = GauntletStrip },
            ["Fight_2-3_Gearworks"] = new Recipe { Biome = "Clock", Indoor = true, Strip = GauntletStrip },
            ["Fight_2F_ThornGuard"] = new Recipe { Biome = "Crown", Indoor = true, Strip = GauntletStrip },
            ["Fight_2-1_CollectorsToll"] = new Recipe { Biome = "Reef", Strip = GauntletStrip },
            ["Fight_2-2_BlackIceMine"] = new Recipe { Biome = "Frost", Indoor = true, Density = 0.75f, Strip = GauntletStrip },
            ["Fight_2-3_CuckooBarracks"] = new Recipe { Biome = "Clock", Indoor = true, Strip = GauntletStrip },
            ["Fight_2-3_HourOfThorns"] = new Recipe { Biome = "Clock", Strip = GauntletStrip },
            ["Fight_2F_BriarPrison"] = new Recipe { Biome = "Crown", Indoor = true, Strip = GauntletStrip },
            ["Fight_2F_HeartwoodGate"] = new Recipe { Biome = "Crown", Indoor = true, Strip = GauntletStrip },
            ["Duel_2-2_RoyalCollector"] = new Recipe { Biome = "Frost", Frame = false, BackGround = false, MidNear = 6f },
            ["SideQuest_TideTrial"] = new Recipe { Biome = "Reef", Indoor = true, Density = 0.75f, Strip = GauntletStrip },
            ["SideQuest_AuroraTrial"] = new Recipe { Biome = "Frost", BackGround = false, Strip = GauntletStrip },
            // Chapter 2 boss arenas: their own kits around the hand-built backdrops (lagoon, aurora, great clock, the Heart).
            ["Arena_2-1_Clawdette"] = new Recipe { Biome = "Reef", Mid = false, BackGround = false, Strip = new[] { "Reef Spire" } },
            ["Arena_2-2_Rimefang"] = new Recipe { Biome = "Frost", BackGround = false, MidNear = 6f, Strip = new[] { "Pine" } },
            ["Arena_2-3_TickTock"] = new Recipe { Biome = "Clock", Mid = false, Bg = false, BackGround = false, Strip = new[] { "Creeping Vine" } },
            ["Arena_2F_WiltKing"] = new Recipe { Biome = "Crown", Bg = false, BackGround = false, MidNear = 10.5f },   // behind the seed beds (z 9)
            ["SideQuest_MainspringTrial"] = new Recipe { Biome = "Clock", Indoor = true, Strip = GauntletStrip },
        };

        public static bool Has(string sceneName) => Recipes.ContainsKey(sceneName);

        // ---------------------------------------------------------------- the kit pieces
        private class Piece
        {
            public string Name, Role;
            public Mesh Mesh;
            public Material[] Mats;
            public Bounds Bounds;   // in Unity space, at the piece's pivot
        }

        private static Dictionary<string, List<Piece>> LoadKit(string biome)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentImport.Root + "Kits/Kit_" + biome + ".fbx");
            if (model == null) return null;
            var roles = new Dictionary<string, List<Piece>>();
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                string[] parts = mf.name.Split('_');   // KIT_<Biome>_<Role>_<Name>
                if (parts.Length < 4 || mf.sharedMesh == null) continue;
                // Bare floating shards read as flat black triangles against an orthographic side view; skip them.
                if (parts[2] == "Float" && (parts[3].StartsWith("Shard") || parts[3] == "EmberRock" || parts[3] == "ChainedRock")) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                Material[] mats = mr.sharedMaterials;
                bool far = parts[2] == "Bg";
                for (int i = 0; i < mats.Length; i++)
                {
                    Material swap = mats[i] != null ? EnvironmentKit.For(mats[i].name, far) : null;
                    if (swap != null) mats[i] = swap;
                }
                var p = new Piece { Name = mf.name, Role = parts[2], Mesh = mf.sharedMesh, Mats = mats, Bounds = mf.sharedMesh.bounds };
                if (!roles.TryGetValue(p.Role, out var list)) roles[p.Role] = list = new List<Piece>();
                list.Add(p);
            }
            return roles;
        }

        // ---------------------------------------------------------------- dressing
        /// <summary>Dresses the open scene if it has a recipe. Returns the number of pieces placed.</summary>
        public static int Dress(string sceneName)
        {
            if (WorldRecipes.ContainsKey(sceneName)) return DressWorld(sceneName);
            if (MenuRecipes.ContainsKey(sceneName)) return DressMenu(sceneName);
            if (!Recipes.TryGetValue(sceneName, out Recipe r)) return 0;
            var kit = LoadKit(r.Biome);
            if (kit == null)
            {
                Debug.LogWarning($"[Bloom Beyond] {sceneName}: the {r.Biome} kit isn't exported yet (Blender/env/kit_export.py); left undressed.");
                return 0;
            }

            // Placeholder scenery the kit replaces.
            int stripped = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && System.Array.IndexOf(r.Strip, t.name) >= 0 && t.GetComponent<Collider2D>() == null && t.GetComponentInChildren<Collider2D>() == null)
                { Object.DestroyImmediate(t.gameObject); stripped++; }

            // The level's extent, from its camera.
            float left = -15f, right = 15f;
            var cam = Object.FindFirstObjectByType<ArenaCamera>();
            if (cam != null)
            {
                var so = new SerializedObject(cam);
                if (so.FindProperty("sideScroll").boolValue)
                {
                    left = so.FindProperty("minX").floatValue - 13.3f;
                    right = so.FindProperty("maxX").floatValue + 13.3f;
                }
            }

            var rng = new System.Random(Hash(sceneName));
            var root = new GameObject($"Environment (Kit {r.Biome})").transform;
            int n = 0;
            float d = Mathf.Max(0.3f, r.Density);
            float span = right - left;

            Transform G(string name) { var g = new GameObject(name).transform; g.SetParent(root, false); return g; }

            // Lip: a continuous strip of kit pieces along the stage front.
            if (r.Lip && kit.ContainsKey("Lip"))
            {
                var g = G("Lip");
                for (float x = left - 3f; x < right + 4f; x += 3.6f)
                    n += Put(g, Pick(kit, "Lip", rng), new Vector3(x + Rand(rng, -0.3f, 0.3f), 0f, -2.15f), Rand(rng, -6f, 6f), 1f, shadows: true);
            }

            // Frames at both ends.
            if (r.Frame && kit.ContainsKey("Frame"))
            {
                var g = G("Frames");
                n += Put(g, Pick(kit, "Frame", rng), new Vector3(left - 0.6f, -0.3f, 3.4f), Rand(rng, -15f, 15f), 1.1f, shadows: true);
                n += Put(g, Pick(kit, "Frame", rng), new Vector3(right + 0.6f, -0.3f, 3.4f), 180f + Rand(rng, -15f, 15f), 1.1f, shadows: true);
            }

            // Low pieces on the back of the stage.
            if (r.Low && kit.ContainsKey("Low"))
            {
                var g = G("Low");
                for (float x = left + 1f; x < right - 1f; x += Rand(rng, 4.5f, 8f) / d)
                    n += Put(g, Pick(kit, "Low", rng), new Vector3(x, -0.05f, Rand(rng, 2.3f, 2.85f)), Rand(rng, -30f, 30f), Rand(rng, 0.8f, 1.1f), shadows: true);
            }

            // Ground slab behind the stage, so midground pieces stand on something (perspective cutscene shots).
            if (r.BackGround)
            {
                float far = r.Indoor ? 9f : 40f;
                string slot = r.Biome switch { "Cinder" => "CIN_Ash", "Hollow" => "HOL_Obsidian", "Reef" => "REEF_Sand", "Frost" => "FRO_Snow", "Clock" => "CLK_LeafLitter", "Crown" => "CRN_Bark", _ => "ENV_Rock" };
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Back Ground";
                Object.DestroyImmediate(slab.GetComponent<Collider>());
                slab.transform.SetParent(root, false);
                slab.transform.position = new Vector3((left + right) / 2f, -0.35f, (3f + far) / 2f);
                slab.transform.localScale = new Vector3(span + 80f, 0.5f, far - 3f);
                var mr = slab.GetComponent<MeshRenderer>();
                mr.sharedMaterial = EnvironmentKit.For(slot, false);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(slab, StaticEditorFlags.BatchingStatic);
            }

            // Midground: small near, medium in the middle, large landmarks at the back.
            if (r.Mid)
            {
                var g = G("Midground");
                float zMax = r.Indoor ? 7.4f : 14f;
                float zNear = Mathf.Min(r.MidNear, zMax - 1f);
                if (r.Indoor) zNear = Mathf.Max(zNear, 3.6f);
                float zMid = Mathf.Lerp(zNear, zMax, 0.45f);
                if (kit.ContainsKey("MgS"))
                    for (float x = left - 4f; x < right + 4f; x += Rand(rng, 3.5f, 6f) / d)
                        n += Put(g, Pick(kit, "MgS", rng), new Vector3(x, -0.1f, Rand(rng, zNear, zNear + 1.2f)), Rand(rng, -40f, 40f), Rand(rng, 0.9f, 1.25f), shadows: false);
                if (kit.ContainsKey("MgM"))
                    for (float x = left - 6f; x < right + 6f; x += Rand(rng, 5f, 8f) / d)
                        n += Put(g, Pick(kit, "MgM", rng), new Vector3(x, -0.2f, Rand(rng, zMid - 0.8f, zMid + 0.8f)), Rand(rng, -25f, 25f), Rand(rng, 0.9f, 1.3f), shadows: false);
                if (kit.ContainsKey("MgL"))
                    for (float x = left - 6f + Rand(rng, 0f, 4f); x < right + 8f; x += Rand(rng, 10f, 15f) / d)
                        n += Put(g, Pick(kit, "MgL", rng), new Vector3(x, -0.3f, Rand(rng, zMax - 1.5f, zMax)), Rand(rng, -20f, 20f),
                                 r.Indoor ? Rand(rng, 0.8f, 1.0f) : Rand(rng, 1.0f, 1.35f), shadows: false);
            }

            // Floating pieces.
            if (r.Float && kit.ContainsKey("Float"))
            {
                var g = G("Floating");
                float yTop = r.Indoor ? 10f : 11f;
                for (float x = left; x < right; x += Rand(rng, 7f, 12f) / d)
                {
                    var go = PutGo(g, Pick(kit, "Float", rng), new Vector3(x, Rand(rng, 4.5f, yTop), Rand(rng, r.Indoor ? 4f : 6f, r.Indoor ? 7f : 16f)),
                                   Rand(rng, 0f, 360f), r.Indoor ? Rand(rng, 0.55f, 0.85f) : Rand(rng, 0.8f, 1.4f), false);
                    if (go == null) continue;
                    n++;
                    var bob = go.AddComponent<FloatBob>();
                    var so = new SerializedObject(bob);
                    so.FindProperty("height").floatValue = 0.2f;
                    so.FindProperty("speed").floatValue = Rand(rng, 0.35f, 0.7f);
                    so.FindProperty("spinDegreesPerSecond").floatValue = Rand(rng, -6f, 6f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (r.Indoor)
            {
                // Back wall: kit segments in front of the old flat wall (which stays behind as a dark fill).
                if (kit.ContainsKey("Wall"))
                {
                    var g = G("Back Wall");
                    for (float x = left - 10f; x < right + 12f; x += 7.6f)
                        n += Put(g, Pick(kit, "Wall", rng), new Vector3(x, -1f, 8.3f + Rand(rng, -0.25f, 0.2f)), Rand(rng, -4f, 4f), 1f, shadows: false);
                }
                if (kit.ContainsKey("Hang"))
                {
                    var g = G("Ceiling");
                    for (float x = left - 2f; x < right + 2f; x += Rand(rng, 3.5f, 6.5f) / d)
                        n += Put(g, Pick(kit, "Hang", rng), new Vector3(x, 14.6f, Rand(rng, 2.5f, 7f)), Rand(rng, 0f, 360f), Rand(rng, 0.9f, 1.3f), shadows: false);
                }
            }
            else if (r.Bg && kit.ContainsKey("Bg"))
            {
                // Far skyline, two staggered rows; distance fog does the depth.
                var g = G("Skyline");
                for (int row = 0; row < 2; row++)
                    for (float x = left - 20f + row * 7f; x < right + 20f; x += Rand(rng, 12f, 17f))
                        n += Put(g, Pick(kit, "Bg", rng), new Vector3(x, row == 0 ? -1.5f : -3f, row == 0 ? Rand(rng, 22f, 28f) : Rand(rng, 34f, 42f)),
                                 Rand(rng, -20f, 20f), row == 0 ? Rand(rng, 0.65f, 0.85f) : Rand(rng, 0.85f, 1.1f), shadows: false);
            }

            Debug.Log($"[Bloom Beyond] {sceneName}: dressed with the {r.Biome} kit, {n} pieces ({stripped} placeholder objects replaced), x {left:0}..{right:0}");
            return n;
        }

        // ---------------------------------------------------------------- helpers
        /// <summary>
        /// For level builders: places one kit piece by role and index (e.g. "Frost", "Prop", 1 = the second Prop piece),
        /// a real Blender model instead of a primitive stand-in. Returns null if the kit isn't exported.
        /// </summary>
        internal static GameObject PlaceKitPiece(string biome, string role, int index, Transform parent, Vector3 pos, float yaw, float scale, bool shadows = true)
        {
            var kit = LoadKit(biome);
            if (kit == null || !kit.TryGetValue(role, out var list) || list.Count == 0) return null;
            return PutGo(parent, list[((index % list.Count) + list.Count) % list.Count], pos, yaw, scale, shadows);
        }

        /// <summary>
        /// For level builders: one hero prop from Kit_Props by name ("ChestBase", "Tree_Blossom" or just "Blossom"...),
        /// placed in parent's LOCAL space. Returns null if the kit isn't exported (callers keep their primitive look).
        /// </summary>
        internal static GameObject PlaceProp(string name, Transform parent, Vector3 localPos, float localYaw, float scale, bool isStatic = true, bool shadows = true)
        {
            var kit = LoadKit("Props");
            if (kit == null) return null;
            Piece piece = null;
            foreach (var list in kit.Values)
                foreach (Piece p in list)
                    if (p.Name.EndsWith("_" + name)) { piece = p; break; }
            if (piece == null) { Debug.LogWarning($"[Bloom Beyond] Kit_Props has no piece '{name}'"); return null; }
            var go = PutGo(parent, piece, parent != null ? parent.position : Vector3.zero, 0f, 1f, shadows);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (!isStatic) GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go;
        }

        private static Piece Pick(Dictionary<string, List<Piece>> kit, string role, System.Random rng)
        {
            var list = kit[role];
            return list[rng.Next(list.Count)];
        }

        private static int Put(Transform parent, Piece p, Vector3 pos, float yaw, float scale, bool shadows) =>
            PutGo(parent, p, pos, yaw, scale, shadows) != null ? 1 : 0;

        private static GameObject PutGo(Transform parent, Piece p, Vector3 pos, float yaw, float scale, bool shadows)
        {
            if (p == null) return null;
            var go = new GameObject(p.Name.Substring(4));   // drop "KIT_"
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = p.Mats;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            if (p.Role != "Float") GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static float Rand(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        private static int Hash(string s)
        {
            uint h = 5381;
            foreach (char c in s) h = (h * 33) ^ c;
            return (int)(h & 0x7fffffff);
        }
    }
}
