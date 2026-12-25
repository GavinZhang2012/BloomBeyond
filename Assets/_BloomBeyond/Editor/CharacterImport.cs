using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Import settings for the Mixamo characters and clips, applied automatically:
    ///   Resources/Characters/XBot.fbx        the skinned model (+ its breathing idle)
    ///   Art/Characters/Mixamo/*.fbx          animation clips (no skin), all on the same Mixamo skeleton
    ///
    /// Everything is Humanoid, so any clip can drive any of our characters. Clips are made "in place":
    /// the forward travel goes into root motion, which the game ignores (the controllers move the bodies),
    /// and turning is baked out. Height is kept from the feet on grounded clips and from the original
    /// motion on airborne ones (cartwheels, flying kicks). Long clips are trimmed to the useful part.
    ///
    /// To add a clip: drop "Name.fbx" into Art/Characters/Mixamo, add a row to Specs, then
    /// Bloom Beyond → Rebuild Character Animators.
    /// </summary>
    internal sealed class CharacterImport : AssetPostprocessor
    {
        public const string ModelPath = "Assets/_BloomBeyond/Resources/Characters/XBot.fbx";
        public const string ClipFolder = "Assets/_BloomBeyond/Art/Characters/Mixamo";

        private struct Spec
        {
            public bool Loop;
            public bool Airborne;    // Keep the clip's own up/down motion (vs. pinning the feet to the ground).
            public bool KeepY;       // false = throw the vertical motion away too (the game's jump moves the body).
            public int From, To;     // Frames (as Blender/Mixamo count them, from 1). 0 = whole clip.
            public Cut[] Cuts;       // Several named clips from one file instead (a combo split into its moves).
        }

        /// <summary>One named clip cut out of a file: frames From..To (from 1). Ends on the move's peak, so holding it holds the strike.</summary>
        private struct Cut
        {
            public string Name;
            public int From, To;
            public bool Loop, KeepY;
            public Cut(string name, int from, int to, bool keepY = true, bool loop = false) { Name = name; From = from; To = to; KeepY = keepY; Loop = loop; }
        }

        private static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            ["XBot"] = new Spec { Loop = true, KeepY = true },           // Breathing idle.
            ["Walk"] = new Spec { Loop = true, KeepY = true },
            ["Run"] = new Spec { Loop = true, KeepY = true },
            ["JumpUp"] = new Spec { KeepY = false, From = 16, To = 26 },  // From the push-off: no slow crouch first.
            ["Fall"] = new Spec { Loop = true, Airborne = true, KeepY = true },
            ["Land"] = new Spec { KeepY = true, From = 9, To = 33 },      // From touchdown.
            ["Cartwheel"] = new Spec { Airborne = true, KeepY = true, From = 19, To = 77 },
            ["Hit"] = new Spec { KeepY = true },
            ["Talk"] = new Spec { Loop = true, KeepY = true },
            ["Wave"] = new Spec { KeepY = true },
            ["FightIdle"] = new Spec { Loop = true, KeepY = true },
            ["PunchCombo"] = new Spec { Loop = true, KeepY = true },
            ["ReceiveUppercut"] = new Spec { KeepY = true },
            ["FlyingKick"] = new Spec { Airborne = true, KeepY = true },
            ["FlyingKneeCombo"] = new Spec { Airborne = true, KeepY = true },
            ["FlipKick"] = new Spec { Airborne = true, KeepY = true },
            ["DiveRoll"] = new Spec { Airborne = true, KeepY = true },

            // Hero fight moves (each cut ends on its strike; the fight hero holds the last frame through a hit-stop).
            ["JabCross"] = new Spec { Cuts = new[] { new Cut("Jab", 7, 13), new Cut("Cross", 15, 21) } },
            ["Roundhouse"] = new Spec { Cuts = new[] { new Cut("RoundKick", 18, 33) } },
            ["Magic2H"] = new Spec { Cuts = new[] { new Cut("KiPush", 30, 39), new Cut("Cast", 13, 50, true, true) } },
            ["CrouchIdle"] = new Spec { Loop = true, KeepY = true },
            ["JumpAttack"] = new Spec { Cuts = new[] { new Cut("SmashRise", 18, 31, false), new Cut("SmashDive", 31, 47, false) } },
            ["RunJumpAttack"] = new Spec { Cuts = new[] { new Cut("CometPunch", 41, 52, false) } },
            ["DropKick"] = new Spec { Cuts = new[] { new Cut("AirKick", 29, 43, false) } },
            ["PowerUp"] = new Spec { From = 4, To = 40, KeepY = true },
            ["Uppercut"] = new Spec { Cuts = new[] { new Cut("Uppercut", 1, 33), new Cut("UppercutRise", 4, 16) } },

            // Enemy fighters: stance, the three phases of each swing, shield, throw, slam, spin, stun, KO, taunt.
            ["SwordIdle"] = new Spec { Loop = true, KeepY = true },
            ["SwordSlash"] = new Spec { Cuts = new[] { new Cut("SwordWindup", 4, 16), new Cut("SwordSwing", 16, 23), new Cut("SwordRecover", 23, 41) } },
            ["GreatSlash"] = new Spec { Cuts = new[] { new Cut("HeavyWindup", 4, 19), new Cut("HeavySwing", 19, 26), new Cut("HeavyRecover", 26, 42) } },
            ["SwordBlock"] = new Spec { KeepY = true },
            ["Throw"] = new Spec { Cuts = new[] { new Cut("ThrowAim", 4, 19), new Cut("ThrowRelease", 19, 34) } },
            ["MeleeDown"] = new Spec { Cuts = new[] { new Cut("Slam", 10, 40) } },
            ["Spin360"] = new Spec { Cuts = new[] { new Cut("Spin", 14, 46) } },
            ["Dizzy"] = new Spec { Loop = true, KeepY = true },
            ["Dying"] = new Spec { KeepY = true },
            ["Taunt"] = new Spec { KeepY = true },
        };

        // Bump when the specs change: Unity then re-imports every character file with the new settings
        // (without it, files imported before a spec changed keep their old clips, e.g. no UppercutRise).
        public override uint GetVersion() => 4;

        private static bool Ours(string path) =>
            path.Replace('\\', '/') == ModelPath || path.Replace('\\', '/').StartsWith(ClipFolder + "/");

        private void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;   // The game puts toon materials on at runtime.
            mi.importAnimation = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
        }

        private void OnPreprocessAnimation()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!Specs.TryGetValue(name, out Spec spec)) spec = new Spec { KeepY = true };

            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            if (spec.Cuts != null)
            {
                var cuts = new List<ModelImporterClipAnimation>();
                foreach (Cut cut in spec.Cuts)
                {
                    ModelImporterClipAnimation k = mi.defaultClipAnimations[0];   // A fresh copy per cut.
                    float start = k.firstFrame, end = k.lastFrame;
                    k.name = cut.Name;
                    k.firstFrame = start + cut.From - 1;
                    k.lastFrame = Mathf.Min(end, start + cut.To - 1);
                    k.loopTime = cut.Loop;
                    k.loopPose = cut.Loop;
                    InPlace(k, cut.KeepY, false);
                    cuts.Add(k);
                }
                mi.clipAnimations = cuts.ToArray();
                return;
            }
            var c = clips[0];
            c.name = name == "XBot" ? "Idle" : name;
            if (spec.From > 0)
            {
                float first = c.firstFrame;
                c.firstFrame = first + spec.From - 1;
                c.lastFrame = Mathf.Min(c.lastFrame, first + spec.To - 1);
            }
            c.loopTime = spec.Loop;
            c.loopPose = spec.Loop;
            InPlace(c, spec.KeepY, spec.Airborne);
            mi.clipAnimations = new[] { c };
        }

        private static void InPlace(ModelImporterClipAnimation c, bool keepY, bool airborne)
        {
            c.lockRootRotation = true;            // Turning: baked into the pose (the game turns the body).
            c.keepOriginalOrientation = true;
            c.lockRootPositionXZ = false;         // Travel: root motion, ignored = runs in place.
            c.lockRootHeightY = keepY;            // Up/down: kept in the pose...
            c.keepOriginalPositionY = airborne;
            c.heightFromFeet = !airborne;         // ...pinned by the feet on the ground, or as authored in the air.
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string p in imported)
                if (Ours(p)) { CharacterAnimators.RequestBuild(); return; }
        }
    }
}
