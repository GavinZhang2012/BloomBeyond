using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Makes a Windows build (dev or release) or the Android phone build (APK) of every scene in the build list.
    /// Menu: Bloom Beyond > Make Windows Dev Build, or from the command line:
    ///   Unity.exe -batchmode -quit -projectPath ... -executeMethod BloomBeyond.EditorTools.DevBuild.BuildWindows -bbout "C:/path/BloomBeyond.exe"
    /// </summary>
    public static class DevBuild
    {
        [MenuItem("Bloom Beyond/Make Windows Dev Build", priority = 60)]
        private static void BuildFromMenu()
        {
            string path = EditorUtility.SaveFilePanel("Save Windows build", "", "BloomBeyond", "exe");
            if (!string.IsNullOrEmpty(path)) Build(path);
        }

        [MenuItem("Bloom Beyond/Make Windows Release Build", priority = 61)]
        private static void ReleaseFromMenu()
        {
            string path = EditorUtility.SaveFilePanel("Save Windows release build", "", "BloomBeyond", "exe");
            if (!string.IsNullOrEmpty(path)) Build(path, false);
        }

        /// <summary>The finished game (no development overlay): -executeMethod BloomBeyond.EditorTools.DevBuild.BuildWindowsRelease [-bbout path]</summary>
        public static void BuildWindowsRelease()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbout");
            Build(i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/Windows/BloomBeyond.exe", false);
        }

        public static void BuildWindows()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbout");
            Build(i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/Windows/BloomBeyond.exe");
        }

        // ---------------- Mobile (Android) ----------------

        [MenuItem("Bloom Beyond/Make Android Build (APK)", priority = 62)]
        private static void AndroidFromMenu()
        {
            string path = EditorUtility.SaveFilePanel("Save Android build", "", "BloomBeyond", "apk");
            if (!string.IsNullOrEmpty(path)) BuildAndroidTo(path);
        }

        /// <summary>
        /// The phone version, as an APK to install on any Android phone or tablet (Android 8+, 64-bit):
        ///   -executeMethod BloomBeyond.EditorTools.DevBuild.BuildAndroid [-bbout Builds/Android/BloomBeyond.apk]
        /// Needs Unity's "Android Build Support" module (Unity Hub > Installs > 6000.7.1f1 > Add modules, with the
        /// OpenJDK and Android SDK & NDK tools ticked). The touch controls switch on by themselves on a phone.
        /// The first Android build re-imports the textures for phones, so it takes a while.
        /// </summary>
        public static void BuildAndroid()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbout");
            BuildAndroidTo(i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/Android/BloomBeyond.apk");
        }

        private static void BuildAndroidTo(string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Bloom Beyond] Android build: the Android Build Support module isn't installed. " +
                               "Unity Hub > Installs > 6000.7.1f1 > Add modules > Android Build Support (with OpenJDK and Android SDK & NDK Tools).");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }
            ApplyAndroidSettings();
            var options = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Bloom Beyond] Android build {report.summary.result}: {path} ({report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime})");
        }

        /// <summary>Phone settings: 64-bit IL2CPP (what Google Play needs), sideways only, modern texture compression.</summary>
        public static void ApplyAndroidSettings()
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.bloombeyond.game");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;   // Landscape, either way up.
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion)) PlayerSettings.bundleVersion = "1.0";
        }

        private static void Build(string path, bool development = true)
        {
            PlayerSettings.resizableWindow = true;    // The window can be dragged bigger or maximised.
            PlayerSettings.allowFullscreenSwitch = true;   // Alt+Enter (the game also has F11 and Settings > Screen).
            var options = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Bloom Beyond] {(development ? "Dev build" : "Release build")} {report.summary.result}: {path} ({report.summary.totalErrors} errors, {report.summary.totalTime})");
        }
    }
}
