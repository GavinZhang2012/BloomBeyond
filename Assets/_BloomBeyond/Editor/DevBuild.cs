using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Makes a Windows development build of every scene in the build list.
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

        public static void BuildWindows()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bbout");
            Build(i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/Windows/BloomBeyond.exe");
        }

        private static void Build(string path)
        {
            var options = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Bloom Beyond] Build {report.summary.result}: {path} ({report.summary.totalErrors} errors, {report.summary.totalTime})");
        }
    }
}
