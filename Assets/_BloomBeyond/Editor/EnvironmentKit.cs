using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Places a Blender environment set (see Blender/env/marsh_env_build.py) into an arena while it is being built.
    /// Each layer FBX goes in as a prefab instance, so re-exporting from Blender updates the arena automatically.
    ///
    /// Materials: every Blender slot (ENV_Rock, ENV_Cap_Cyan, ...) is swapped for a project material
    /// in Art/Materials named Env_<Slot>. Swap THOSE for your cel shader and every arena using the set follows.
    /// </summary>
    internal static class EnvironmentKit
    {
        /// <summary>The project material for each Blender slot (lit for surfaces, unlit HDR for anything that glows).</summary>
        internal static Material For(string slot, bool far)
        {
            // Far scenery (the giant mushrooms, the far clusters and everything in Background) gets darker, calmer
            // versions of the bright materials, so the fight in front always reads first.
            if (far)
            {
                switch (slot)
                {
                    case "ENV_Stalk": return Mat("Env_StalkFar", new Color(0.3f, 0.38f, 0.4f), 0.1f);
                    case "ENV_Gill": return Mat("Env_GillFar", new Color(0.08f, 0.16f, 0.18f), 0.1f, new Color(0.03f, 0.14f, 0.13f));
                    case "ENV_Cap_Cyan": return Glow("Env_CapCyanFar", new Color(0.1f, 0.42f, 0.4f));
                    case "ENV_Cap_Pink": return Glow("Env_CapPinkFar", new Color(0.42f, 0.17f, 0.36f));
                    case "ENV_Stone": return Mat("Env_StoneFar", new Color(0.26f, 0.32f, 0.33f), 0.05f);
                }
            }
            switch (slot)
            {
                case "ENV_Rock": return Mat("Env_Rock", new Color(0.22f, 0.28f, 0.3f), 0.12f);
                case "ENV_Moss": return Mat("Env_Moss", new Color(0.3f, 0.56f, 0.38f), 0.12f);
                case "ENV_Stone": return Mat("Env_Stone", new Color(0.44f, 0.49f, 0.48f), 0.1f);
                case "ENV_Stalk": return Mat("Env_Stalk", new Color(0.6f, 0.67f, 0.65f), 0.2f);
                case "ENV_Gill": return Mat("Env_Gill", new Color(0.1f, 0.22f, 0.24f), 0.2f, new Color(0.05f, 0.3f, 0.27f));
                case "ENV_Foliage": return Mat("Env_Foliage", new Color(0.1f, 0.24f, 0.24f), 0.05f);
                case "ENV_Silhouette": return Mat("Env_Silhouette", new Color(0.12f, 0.26f, 0.27f), 0.05f);
                case "ENV_Reed": return Mat("Env_Reed", new Color(0.36f, 0.42f, 0.25f), 0.1f);
                case "ENV_Cap_Cyan": return Glow("Env_CapCyan", new Color(0.25f, 0.95f, 0.85f));
                case "ENV_Cap_Pink": return Glow("Env_CapPink", new Color(0.95f, 0.42f, 0.78f));
                case "ENV_Rune": return Glow("Env_Rune", new Color(0.4f, 2.2f, 2.2f));
                case "ENV_LampGlow": return Glow("Env_LampGlow", new Color(2.0f, 1.4f, 0.6f));
                case "ENV_Sea": return Mat("Env_Sea", new Color(0.05f, 0.17f, 0.2f), 0.45f);
                case "SKY_Sea": return Mat("Env_Sky_Sea", new Color(0.4f, 0.6f, 0.92f), 0.45f);
                case "ENV_HutWall": return Mat("Env_HutWall", new Color(0.36f, 0.5f, 0.38f), 0.1f);
                case "ENV_Thatch": return Mat("Env_Thatch", new Color(0.52f, 0.38f, 0.3f), 0.05f);
                case "ENV_Wood": return Mat("Env_Wood", new Color(0.34f, 0.25f, 0.19f), 0.1f);

                // ---- Cinder (Arena 1-2: basalt, ash, lava) ----
                case "CIN_Basalt": return Mat("Env_Cin_Basalt", new Color(0.16f, 0.12f, 0.12f), 0.15f);
                case "CIN_Ash": return Mat("Env_Cin_Ash", new Color(0.48f, 0.38f, 0.33f), 0.05f);
                case "CIN_ForgeStone": return Mat("Env_Cin_ForgeStone", new Color(0.4f, 0.28f, 0.23f), 0.1f);
                case "CIN_Cliff": return Mat("Env_Cin_Cliff", new Color(0.36f, 0.2f, 0.18f), 0.05f);
                case "CIN_Obsidian": return Mat("Env_Cin_Obsidian", new Color(0.07f, 0.05f, 0.09f), 0.7f);
                case "CIN_Bone": return Mat("Env_Cin_Bone", new Color(0.72f, 0.64f, 0.52f), 0.1f);
                case "CIN_Banner": return Mat("Env_Cin_Banner", new Color(0.62f, 0.18f, 0.1f), 0.05f);
                case "CIN_LavaGlow": return Glow("Env_Cin_LavaGlow", new Color(3.0f, 1.0f, 0.18f));
                case "CIN_Lava": return Glow("Env_Cin_Lava", new Color(3.2f, 1.2f, 0.2f));
                case "CIN_Brazier": return Glow("Env_Cin_Brazier", new Color(2.6f, 1.6f, 0.5f));

                // ---- Sky (Arena 1-3: marble, gold, blossom, clouds) ----
                case "SKY_IslandRock": return Mat("Env_Sky_IslandRock", new Color(0.62f, 0.58f, 0.72f), 0.05f);
                case "SKY_Grass": return Mat("Env_Sky_Grass", new Color(0.5f, 0.82f, 0.55f), 0.1f);
                case "SKY_Marble": return Mat("Env_Sky_Marble", new Color(0.95f, 0.93f, 0.97f), 0.3f);
                case "SKY_Gold": return Mat("Env_Sky_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
                case "SKY_FarIsland": return Mat("Env_Sky_FarIsland", new Color(0.68f, 0.74f, 0.92f), 0.05f);
                case "SKY_Blossom": return Mat("Env_Sky_Blossom", new Color(1f, 0.66f, 0.8f), 0.1f);
                case "SKY_Wood": return Mat("Env_Sky_Wood", new Color(0.48f, 0.32f, 0.22f), 0.1f);
                case "SKY_Cloud": return Mat("Env_Sky_Cloud", new Color(0.97f, 0.97f, 1f), 0.1f);
                case "SKY_CloudShade": return Mat("Env_Sky_CloudShade", new Color(0.82f, 0.86f, 0.97f), 0.1f);
                case "SKY_CloudDeep": return Mat("Env_Sky_CloudDeep", new Color(0.62f, 0.7f, 0.92f), 0.1f);
                case "SKY_Waterfall": return Mat("Env_Sky_Waterfall", new Color(0.85f, 0.94f, 1f), 0.5f, new Color(0.3f, 0.4f, 0.5f));
                case "SKY_GoldGlow": return Glow("Env_Sky_GoldGlow", new Color(2.2f, 1.7f, 0.6f));
                case "SKY_Lantern": return Glow("Env_Sky_Lantern", new Color(2.4f, 2.1f, 1.4f));

                // ---- Hollow (Arena F: obsidian, violet crystal) ----
                case "HOL_Obsidian": return Mat("Env_Hol_Obsidian", new Color(0.12f, 0.09f, 0.17f), 0.6f);
                case "HOL_CrystalDust": return Mat("Env_Hol_CrystalDust", new Color(0.42f, 0.3f, 0.7f), 0.3f);
                case "HOL_RuinStone": return Mat("Env_Hol_RuinStone", new Color(0.28f, 0.25f, 0.38f), 0.1f);
                case "HOL_Crystal": return Mat("Env_Hol_Crystal", new Color(0.45f, 0.35f, 0.75f), 0.9f, new Color(0.2f, 0.1f, 0.4f));
                case "HOL_Spire": return Mat("Env_Hol_Spire", new Color(0.16f, 0.11f, 0.26f), 0.2f);
                case "HOL_Chain": return Mat("Env_Hol_Chain", new Color(0.25f, 0.25f, 0.3f), 0.5f);
                case "HOL_Vein": return Glow("Env_Hol_Vein", new Color(1.2f, 0.7f, 2.8f));
                case "HOL_CyanGlow": return Glow("Env_Hol_CyanGlow", new Color(0.8f, 2.2f, 2.8f));
                case "HOL_CrystalGlow": return Glow("Env_Hol_CrystalGlow", new Color(1.6f, 1.0f, 2.8f));
                case "HOL_Lamp": return Glow("Env_Hol_Lamp", new Color(1.4f, 2.0f, 2.6f));
                default: return null;
            }
        }

        /// <summary>
        /// Adds Art/Environment/<set>/<set>_{Foreground,Midground,Background}.fbx under 'parent'.
        /// Returns false (and adds nothing) when the set hasn't been exported yet, so callers can fall back.
        /// </summary>
        public static bool Place(string set, Transform parent)
        {
            string folder = EnvironmentImport.Root + set + "/";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(folder + set + "_Midground.fbx") == null) return false;

            var root = Empty("Environment (" + set + ")", parent, Vector3.zero);
            foreach (string layer in new[] { "Foreground", "Midground", "Background" })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + set + "_" + layer + ".fbx");
                if (model == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                go.name = layer;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;

                foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    bool far = layer == "Background" || r.name.Contains("GiantMushroom") || r.name.StartsWith("MG_FloatingShards");
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material swap = mats[i] != null ? For(mats[i].name, far) : null;
                        if (swap != null) mats[i] = swap;
                    }
                    r.sharedMaterials = mats;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    // Only the foreground lip and rocks are near enough to need shadows; the rest is far, fogged scenery.
                    r.shadowCastingMode = layer == "Foreground" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = layer != "Background";

                    // Things that float drift gently: orbs, shards, sky islands, torn-loose rocks and stairs.
                    bool orb = r.name.StartsWith("MG_FloatingOrb") || r.name.StartsWith("MG_FloatingShards");
                    bool drifter = r.name.StartsWith("MG_Island") || r.name.StartsWith("MG_FloatingRock") || r.name.StartsWith("MG_FloatingStairs");
                    if (orb || drifter)
                    {
                        var bob = r.gameObject.AddComponent<FloatBob>();
                        var so = new SerializedObject(bob);
                        so.FindProperty("height").floatValue = drifter ? 0.18f : r.name.Contains("Orb") ? 0.25f : 0.15f;
                        so.FindProperty("speed").floatValue = drifter ? 0.3f + (r.name.Length % 5) * 0.03f : r.name.Contains("Orb") ? 0.9f : 0.45f;
                        so.FindProperty("spinDegreesPerSecond").floatValue = drifter ? 0f : r.name.Contains("Orb") ? 0f : 4f;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        // Static batching: hundreds of scenery pieces drawn in a handful of batches (integrated GPUs).
                        GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
                    }
                }
            }
            return true;
        }
    }
}
