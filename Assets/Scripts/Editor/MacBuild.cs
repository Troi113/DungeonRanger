using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu command that builds the macOS player (Apple silicon + Intel) of every enabled scene in
/// Build Settings to Builds/Mac/DungeonRanger.app.
/// The result is written to Builds/mac-build-report.txt. Editor-only.
/// </summary>
public static class MacBuild
{
    private const string Folder = "Builds/Mac";
    private const string App = Folder + "/DungeonRanger.app";
    private const string Report = "Builds/mac-build-report.txt";

    [MenuItem("DungeonRanger/Build Mac Player")]
    public static void Build()
    {
        Directory.CreateDirectory("Builds");
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = App,
            target = BuildTarget.StandaloneOSX,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        var lines = $"result: {summary.result}\nerrors: {summary.totalErrors}\nwarnings: {summary.totalWarnings}\n" +
                    $"size: {summary.totalSize / (1024 * 1024)} MB\ntime: {summary.totalTime}\nscenes: {string.Join(", ", scenes)}\n";
        foreach (var step in report.steps)
            foreach (var message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    lines += $"ERROR: {message.content}\n";
        if (summary.result == BuildResult.Succeeded)
        {
            // The burst debug folder is not needed to run the game.
            foreach (var dir in Directory.GetDirectories(Folder, "*_BurstDebugInformation_DoNotShip")) Directory.Delete(dir, true);
        }
        File.WriteAllText(Report, lines);
        Debug.Log($"Mac build {summary.result}: {App}");
    }
}
