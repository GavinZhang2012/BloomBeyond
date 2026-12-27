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
                case "ENV_Sea": return Water("Env_Sea", new Color(0.04f, 0.14f, 0.16f), new Color(0.1f, 0.3f, 0.33f), new Color(0.3f, 1.1f, 0.95f), 0.4f);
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
                // Hung cloth in a dim forge: a deep, smoky red so it reads as fabric, not a flat red card.
                case "CIN_Banner": return Mat("Env_Cin_Banner", new Color(0.36f, 0.11f, 0.08f), 0.02f);
                case "CIN_Hide": return Mat("Env_Cin_Hide", new Color(0.58f, 0.41f, 0.28f), 0.05f);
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
                case "SKY_BlossomDeep": return Mat("Env_Sky_BlossomDeep", new Color(0.88f, 0.44f, 0.64f), 0.1f);
                case "SKY_BlossomLight": return Mat("Env_Sky_BlossomLight", new Color(1f, 0.86f, 0.92f), 0.1f);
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

                // ==== Chapter 2 kits (Blender/env/kit2_build.py) ====
                // ---- Reef (Coralume: night reef, coral, anemones, clams) ----
                case "REEF_Rock": return Mat("Env_Reef_Rock", new Color(0.3f, 0.26f, 0.36f), 0.15f);
                case "REEF_Sand": return Mat("Env_Reef_Sand", new Color(0.82f, 0.74f, 0.58f), 0.05f);
                case "REEF_Shell": return Mat("Env_Reef_Shell", new Color(0.93f, 0.85f, 0.8f), 0.55f);
                case "REEF_CrabRed": return Mat("Env_Reef_CrabRed", new Color(0.92f, 0.32f, 0.25f), 0.45f);
                case "REEF_Claw": return Mat("Env_Reef_Claw", new Color(0.98f, 0.45f, 0.32f), 0.5f);
                case "REEF_Hat": return Mat("Env_Reef_Hat", new Color(0.12f, 0.1f, 0.14f), 0.3f);
                case "REEF_Gold": return Mat("Env_Reef_Gold", new Color(1f, 0.8f, 0.35f), 0.75f, null, 0.8f);
                case "REEF_EyeWhite": return Mat("Env_Reef_EyeWhite", new Color(0.95f, 0.95f, 0.92f), 0.5f);
                case "REEF_Pupil": return Mat("Env_Reef_Pupil", new Color(0.02f, 0.02f, 0.03f), 0.9f);
                case "REEF_Stalk": return Mat("Env_Reef_Stalk", new Color(0.85f, 0.74f, 0.78f), 0.25f);
                case "REEF_Gill": return Mat("Env_Reef_Gill", new Color(0.32f, 0.17f, 0.28f), 0.2f);
                case "REEF_CoralPink": return Mat("Env_Reef_CoralPink", new Color(1f, 0.45f, 0.58f), 0.3f, new Color(0.18f, 0.05f, 0.08f));
                case "REEF_CoralTeal": return Mat("Env_Reef_CoralTeal", new Color(0.2f, 0.7f, 0.68f), 0.3f, new Color(0.02f, 0.14f, 0.13f));
                case "REEF_CoralOrange": return Mat("Env_Reef_CoralOrange", new Color(1f, 0.58f, 0.3f), 0.3f, new Color(0.16f, 0.07f, 0.02f));
                case "REEF_Kelp": return Mat("Env_Reef_Kelp", new Color(0.18f, 0.44f, 0.3f), 0.2f);
                case "REEF_Driftwood": return Mat("Env_Reef_Driftwood", new Color(0.56f, 0.46f, 0.37f), 0.05f);
                case "REEF_FarReef": return Mat("Env_Reef_FarReef", new Color(0.14f, 0.24f, 0.32f), 0.05f);
                case "REEF_AnemoneGlow": return Glow("Env_Reef_AnemoneGlow", new Color(0.4f, 2.2f, 1.9f));
                case "REEF_PinkGlow": return Glow("Env_Reef_PinkGlow", new Color(2.2f, 0.8f, 1.7f));
                case "REEF_PearlGlow": return Glow("Env_Reef_PearlGlow", new Color(1.9f, 2.3f, 2.4f));
                case "REEF_LampGlow": return Glow("Env_Reef_LampGlow", new Color(2.4f, 1.7f, 0.9f));

                // ---- Frost (Frostveil: snow, pines, ice, aurora) ----
                case "FRO_Rock": return Mat("Env_Fro_Rock", new Color(0.38f, 0.42f, 0.52f), 0.12f);
                case "FRO_Snow": return Mat("Env_Fro_Snow", new Color(0.92f, 0.95f, 1f), 0.2f);
                case "FRO_IceStone": return Mat("Env_Fro_IceStone", new Color(0.68f, 0.76f, 0.86f), 0.35f);
                case "FRO_Ice": return Mat("Env_Fro_Ice", new Color(0.55f, 0.8f, 0.95f), 0.85f, new Color(0.08f, 0.2f, 0.3f));
                case "FRO_Pine": return Mat("Env_Fro_Pine", new Color(0.13f, 0.32f, 0.33f), 0.05f);
                case "FRO_Bark": return Mat("Env_Fro_Bark", new Color(0.3f, 0.24f, 0.22f), 0.05f);
                case "FRO_FarPeak": return Mat("Env_Fro_FarPeak", new Color(0.6f, 0.67f, 0.85f), 0.05f);
                case "FRO_IceGlow": return Glow("Env_Fro_IceGlow", new Color(1.0f, 1.9f, 2.4f));
                case "FRO_AuroraGlow": return Glow("Env_Fro_AuroraGlow", new Color(0.6f, 2.4f, 1.5f));
                case "FRO_Lantern": return Glow("Env_Fro_Lantern", new Color(2.4f, 1.9f, 1.2f));
                case "FRO_MothSilk": return Mat("Env_Fro_MothSilk", new Color(0.66f, 0.58f, 0.86f), 0.15f);
                case "FRO_SilkTrim": return Mat("Env_Fro_SilkTrim", new Color(0.92f, 0.84f, 0.62f), 0.2f);
                case "FRO_WolfFur": return Mat("Env_Fro_WolfFur", new Color(0.8f, 0.86f, 0.94f), 0.15f);
                case "FRO_WolfFurDark": return Mat("Env_Fro_WolfFurDark", new Color(0.36f, 0.44f, 0.6f), 0.15f);
                case "FRO_WolfNose": return Mat("Env_Fro_WolfNose", new Color(0.07f, 0.07f, 0.1f), 0.5f);

                // ---- Clock (Clockwood: autumn forest, brass, cuckoo houses) ----
                case "CLK_Rock": return Mat("Env_Clk_Rock", new Color(0.46f, 0.39f, 0.33f), 0.1f);
                case "CLK_LeafLitter": return Mat("Env_Clk_LeafLitter", new Color(0.8f, 0.46f, 0.2f), 0.05f);
                case "CLK_Stone": return Mat("Env_Clk_Stone", new Color(0.62f, 0.56f, 0.48f), 0.1f);
                case "CLK_Brass": return Mat("Env_Clk_Brass", new Color(0.88f, 0.67f, 0.32f), 0.65f, new Color(0.12f, 0.08f, 0.02f), 0.8f);
                case "CLK_Copper": return Mat("Env_Clk_Copper", new Color(0.72f, 0.4f, 0.24f), 0.55f, null, 0.7f);
                case "CLK_Wood": return Mat("Env_Clk_Wood", new Color(0.42f, 0.28f, 0.19f), 0.05f);
                case "CLK_AutumnRed": return Mat("Env_Clk_AutumnRed", new Color(0.86f, 0.32f, 0.16f), 0.05f);
                case "CLK_AutumnGold": return Mat("Env_Clk_AutumnGold", new Color(0.96f, 0.7f, 0.26f), 0.05f);
                case "CLK_Roof": return Mat("Env_Clk_Roof", new Color(0.56f, 0.22f, 0.16f), 0.1f);
                case "CLK_Plaster": return Mat("Env_Clk_Plaster", new Color(0.92f, 0.86f, 0.73f), 0.05f);
                case "CLK_FarHills": return Mat("Env_Clk_FarHills", new Color(0.42f, 0.3f, 0.26f), 0.05f);
                case "CLK_Steel": return Mat("Env_Clk_Steel", new Color(0.72f, 0.74f, 0.8f), 0.75f);
                case "CLK_Ink": return Mat("Env_Clk_Ink", new Color(0.12f, 0.08f, 0.06f), 0.3f);
                case "CLK_TickGlow": return Glow("Env_Clk_TickGlow", new Color(2.6f, 1.8f, 0.7f));
                case "CLK_Lamp": return Glow("Env_Clk_Lamp", new Color(2.4f, 1.9f, 1.1f));

                // ---- Crown (Withered Crown: inside the world-tree) ----
                case "CRN_Bark": return Mat("Env_Crn_Bark", new Color(0.33f, 0.25f, 0.19f), 0.05f);
                case "CRN_Moss": return Mat("Env_Crn_Moss", new Color(0.34f, 0.5f, 0.27f), 0.05f);
                case "CRN_Heartwood": return Mat("Env_Crn_Heartwood", new Color(0.52f, 0.37f, 0.25f), 0.1f);
                case "CRN_Thorn": return Mat("Env_Crn_Thorn", new Color(0.2f, 0.13f, 0.14f), 0.25f);
                case "CRN_DeadLeaf": return Mat("Env_Crn_DeadLeaf", new Color(0.62f, 0.45f, 0.21f), 0.05f);
                case "CRN_FungusStalk": return Mat("Env_Crn_FungusStalk", new Color(0.8f, 0.74f, 0.65f), 0.15f);
                case "CRN_Gill": return Mat("Env_Crn_Gill", new Color(0.3f, 0.25f, 0.2f), 0.1f);
                case "CRN_FarRoots": return Mat("Env_Crn_FarRoots", new Color(0.16f, 0.12f, 0.1f), 0.05f);
                case "CRN_WiltRobe": return Mat("Env_Crn_WiltRobe", new Color(0.3f, 0.2f, 0.34f), 0.12f);
                case "CRN_WiltTrim": return Mat("Env_Crn_WiltTrim", new Color(0.62f, 0.52f, 0.28f), 0.45f);
                case "CRN_Socket": return Mat("Env_Crn_Socket", new Color(0.03f, 0.02f, 0.02f), 0.05f);
                case "CRN_SapGlow": return Glow("Env_Crn_SapGlow", new Color(1.2f, 2.4f, 0.6f));
                case "CRN_BriarGlow": return Glow("Env_Crn_BriarGlow", new Color(2.3f, 0.8f, 2.0f));
                case "CRN_Lamp": return Glow("Env_Crn_Lamp", new Color(1.9f, 2.3f, 1.2f));

                // ---- Hero props (Kit_Props: chests, lore tablets, rune stones, boulders, hero trees, island rocks) ----
                case "PROP_Wood": return Mat("Env_Prop_Wood", new Color(0.5f, 0.31f, 0.17f), 0.15f);
                case "PROP_WoodDark": return Mat("Env_Prop_WoodDark", new Color(0.24f, 0.14f, 0.08f), 0.1f);
                case "PROP_Iron": return Mat("Env_Prop_Iron", new Color(0.2f, 0.21f, 0.24f), 0.55f, null, 0.7f);
                case "PROP_Gold": return Mat("Env_Prop_Gold", new Color(1f, 0.78f, 0.32f), 0.75f, new Color(0.25f, 0.16f, 0.02f), 0.9f);
                case "PROP_Stone": return Mat("Env_Prop_Stone", new Color(0.5f, 0.48f, 0.45f), 0.1f);
                case "PROP_StoneDark": return Mat("Env_Prop_StoneDark", new Color(0.3f, 0.29f, 0.28f), 0.08f);
                case "PROP_Moss": return Mat("Env_Prop_Moss", new Color(0.3f, 0.52f, 0.28f), 0.08f);
                case "PROP_Glyph": return Glow("Env_Prop_Glyph", new Color(2.2f, 1.7f, 0.8f));
                case "PROP_Bark": return Mat("Env_Prop_Bark", new Color(0.3f, 0.23f, 0.19f), 0.08f);
                case "PROP_MangroveLeaf": return Mat("Env_Prop_MangroveLeaf", new Color(0.12f, 0.34f, 0.3f), 0.1f);
                case "PROP_MangroveLeafLight": return Mat("Env_Prop_MangroveLeafLight", new Color(0.22f, 0.48f, 0.36f), 0.1f);
                case "PROP_MossGlow": return Glow("Env_Prop_MossGlow", new Color(0.6f, 2.2f, 1.7f));
                case "PROP_Blossom": return Mat("Env_Prop_Blossom", new Color(0.98f, 0.55f, 0.74f), 0.15f);
                case "PROP_BlossomLight": return Mat("Env_Prop_BlossomLight", new Color(1f, 0.78f, 0.88f), 0.15f);
                case "PROP_BlossomBark": return Mat("Env_Prop_BlossomBark", new Color(0.45f, 0.3f, 0.22f), 0.1f);
                case "PROP_Charred": return Mat("Env_Prop_Charred", new Color(0.1f, 0.08f, 0.08f), 0.2f);
                case "PROP_Ember": return Glow("Env_Prop_Ember", new Color(3.2f, 1.2f, 0.25f));
                case "PROP_Basalt": return Mat("Env_Prop_Basalt", new Color(0.22f, 0.17f, 0.16f), 0.15f);
                case "PROP_Ash": return Mat("Env_Prop_Ash", new Color(0.55f, 0.44f, 0.38f), 0.05f);
                case "PROP_Marble": return Mat("Env_Prop_Marble", new Color(0.86f, 0.85f, 0.92f), 0.35f);
                case "PROP_Grass": return Mat("Env_Prop_Grass", new Color(0.45f, 0.75f, 0.45f), 0.1f);
                case "PROP_Crystal": return Mat("Env_Prop_Crystal", new Color(0.55f, 0.42f, 0.9f), 0.85f, new Color(0.3f, 0.18f, 0.6f));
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
