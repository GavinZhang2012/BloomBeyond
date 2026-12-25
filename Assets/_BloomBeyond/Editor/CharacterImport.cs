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
            ["Uppercut"] = new Spec { KeepY = true },
            ["PunchCombo"] = new Spec { Loop = true, KeepY = true },
            ["ReceiveUppercut"] = new Spec { KeepY = true },
            ["FlyingKick"] = new Spec { Airborne = true, KeepY = true },
            ["FlyingKneeCombo"] = new Spec { Airborne = true, KeepY = true },
            ["FlipKick"] = new Spec { Airborne = true, KeepY = true },
            ["DiveRoll"] = new Spec { Airborne = true, KeepY = true },
        };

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
            c.lockRootRotation = true;            // Turning: baked into the pose (the game turns the body).
            c.keepOriginalOrientation = true;
            c.lockRootPositionXZ = false;         // Travel: root motion, ignored = runs in place.
            c.lockRootHeightY = spec.KeepY;       // Up/down: kept in the pose...
            c.keepOriginalPositionY = spec.Airborne;
            c.heightFromFeet = !spec.Airborne;    // ...pinned by the feet on the ground, or as authored in the air.
            mi.clipAnimations = new[] { c };
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string p in imported)
                if (Ours(p)) { CharacterAnimators.RequestBuild(); return; }
        }
    }
}
