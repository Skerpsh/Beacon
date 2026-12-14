using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Development players for Windows and Linux, so the dev tools (F1-F6, jumps) work as in the editor.
    /// Output: Builds/&lt;version&gt;/windows-x64 and linux-x64. Bump <see cref="Version"/> for each release.
    /// Command line: Unity -batchmode -projectPath . -executeMethod Beacon.EditorTools.PlayerBuilds.Run -quit
    /// </summary>
    public static class PlayerBuilds
    {
        public const string Version = "0.4.0-dev.2";

        [MenuItem("District 7/Build Development Players")]
        public static void Run()
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ArtLibrary.Icon() }, IconKind.Any);
            AssetDatabase.SaveAssets();

            Build(BuildTarget.StandaloneWindows64, "windows-x64/District7.exe");
            Build(BuildTarget.StandaloneLinux64, "linux-x64/District7.x86_64");
        }

        static void Build(BuildTarget target, string file)
        {
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = Path.Combine("Builds", Version, file),
                target = target,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.Development,
            }).summary;
            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build {summary.result} with {summary.totalErrors} errors");
            Debug.Log($"[Beacon] {target}: {summary.outputPath}, {summary.totalSize / (1024UL * 1024UL)} MB in {summary.totalTime.TotalSeconds:0} s");
        }
    }
}
