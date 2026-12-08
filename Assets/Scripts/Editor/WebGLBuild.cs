using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu command that builds the Web (WebGL) player of the menu and dungeon scenes to Builds/WebGL/DungeonRanger.
/// Compression is turned off so the build runs on any static web server without special headers.
/// The result is written to Builds/webgl-build-report.txt. Editor-only.
/// </summary>
public static class WebGLBuild
{
    private const string Folder = "Builds/WebGL/DungeonRanger";
    private const string Report = "Builds/webgl-build-report.txt";
    private static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/DungeonGameplay.unity" };

    [MenuItem("DungeonRanger/Build WebGL Player")]
    public static void Build()
    {
        Directory.CreateDirectory("Builds");
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        UsePCQualityOnWeb();
        var options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = Folder,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        var lines = $"result: {summary.result}\nerrors: {summary.totalErrors}\nwarnings: {summary.totalWarnings}\n" +
                    $"size: {summary.totalSize / (1024 * 1024)} MB\ntime: {summary.totalTime}\nscenes: {string.Join(", ", Scenes)}\n";
        foreach (var step in report.steps)
            foreach (var message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    lines += $"ERROR: {message.content}\n";
        File.WriteAllText(Report, lines);
        Debug.Log($"WebGL build {summary.result}: {Folder}");
    }

    /// <summary>
    /// The web player defaults to the "Mobile" quality level, whose renderer leaves the dungeon black in the browser.
    /// Point it at the "PC" level the Windows build uses.
    /// </summary>
    private static void UsePCQualityOnWeb()
    {
        var names = QualitySettings.names;
        var pc = System.Array.IndexOf(names, "PC");
        if (pc < 0) return;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var defaults = settings.FindProperty("m_PerPlatformDefaultQuality");
        for (var i = 0; i < defaults.arraySize; i++)
        {
            var entry = defaults.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("first").stringValue != "WebGL") continue;
            entry.FindPropertyRelative("second").intValue = pc;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
