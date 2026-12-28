using UnityEditor;
using UnityEngine;

/// <summary>Editor testing only: jumps a running game to a floor, or to its boss or merchant.</summary>
public static class BossIntroDebug
{
    private static PrototypeDungeonRun Run()
    {
        var run = Object.FindAnyObjectByType<PrototypeDungeonRun>();
        if (run == null) Debug.LogWarning("Start a run in Play mode first.");
        return run;
    }

    private static void Jump(int floor)
    {
        var run = Run();
        if (run != null) run.DebugJumpToFloor(floor);
    }

    [MenuItem("DungeonRanger/Debug/Next Floor (Play Mode)")]
    private static void NextFloor() { var run = Run(); if (run != null) run.DebugJumpToFloor(run.Floor + 1); }

    [MenuItem("DungeonRanger/Debug/Go To Boss Or Shop On This Floor (Play Mode)")]
    private static void PointOfInterest() { var run = Run(); if (run != null) run.DebugJumpToPointOfInterest(); }

    [MenuItem("DungeonRanger/Debug/Jump To Floor 5 (Play Mode)")] private static void Floor5() => Jump(5);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 6 (Play Mode)")] private static void Floor6() => Jump(6);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 10 (Play Mode)")] private static void Floor10() => Jump(10);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 11 (Play Mode)")] private static void Floor11() => Jump(11);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 15 (Play Mode)")] private static void Floor15() => Jump(15);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 16 (Play Mode)")] private static void Floor16() => Jump(16);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 20 (Play Mode)")] private static void Floor20() => Jump(20);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 21 (Play Mode)")] private static void Floor21() => Jump(21);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 25 (Play Mode)")] private static void Floor25() => Jump(25);
    [MenuItem("DungeonRanger/Debug/Jump To Floor 26 (Play Mode)")] private static void Floor26() => Jump(26);

    [MenuItem("DungeonRanger/Debug/Preview Victory Screen (Play Mode)")]
    private static void PreviewVictory()
    {
        // Records a test run on the leaderboard (clear it afterwards if needed).
        PrototypeLeaderboard.Record(1234, 5, 300f, true);
        PrototypeVictoryScreen.Show();
    }

    [MenuItem("DungeonRanger/Debug/Preview Victory Screen (Play Mode)", true)]
    private static bool CanPreviewVictory() => Application.isPlaying;
}
