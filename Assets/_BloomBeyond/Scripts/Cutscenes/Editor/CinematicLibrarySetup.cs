using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BloomBeyond.Cutscenes.EditorTools
{
    /// <summary>
    /// Makes Resources/Cutscenes/CinematicLibrary.asset (the hero's cutscene poses) if it's missing, from the
    /// Mixamo clips in Art/Characters/Mixamo. Runs when the editor loads; also from the menu.
    /// </summary>
    internal static class CinematicLibrarySetup
    {
        private const string AssetPath = "Assets/_BloomBeyond/Resources/Cutscenes/CinematicLibrary.asset";
        private const string ClipFolder = "Assets/_BloomBeyond/Art/Characters/Mixamo";

        [InitializeOnLoadMethod]
        private static void AutoCreate()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<CinematicLibrary>(AssetPath) == null) Ensure();
            };
        }

        [MenuItem("Bloom Beyond/Cutscenes/Rebuild Cinematic Library", priority = 60)]
        public static CinematicLibrary Ensure()
        {
            var lib = AssetDatabase.LoadAssetAtPath<CinematicLibrary>(AssetPath);
            bool created = lib == null;
            if (created)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                lib = ScriptableObject.CreateInstance<CinematicLibrary>();
            }
            if (lib.victoryPose == null) lib.victoryPose = Clip("PowerUp");
            if (lib.cockyPose == null) lib.cockyPose = Clip("Taunt");
            if (lib.squareUp == null) lib.squareUp = Clip("FightIdle");
            if (created) AssetDatabase.CreateAsset(lib, AssetPath);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        private static AnimationClip Clip(string name)
        {
            string fbx = ClipFolder + "/" + name + ".fbx";
            if (!File.Exists(fbx)) return null;
            var all = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview__")).ToList();
            return all.FirstOrDefault(x => x.name == name) ?? all.FirstOrDefault();
        }
    }
}
