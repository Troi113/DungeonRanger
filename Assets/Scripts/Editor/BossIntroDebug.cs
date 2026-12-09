using UnityEditor;
using UnityEngine;

/// <summary>Editor testing only: jumps a running game to floor 5 (saved), or straight into Goo's room.</summary>
public static class BossIntroDebug
{
    [MenuItem("DungeonRanger/Debug/Jump To Goo (Play Mode)")]
    private static void JumpToGoo()
    {
        var run = Object.FindAnyObjectByType<PrototypeDungeonRun>();
        if (run == null) { Debug.LogWarning("Start a run in Play mode first."); return; }
        run.DebugJumpToGoo();
    }

    [MenuItem("DungeonRanger/Debug/Jump To Floor 5 (Play Mode)")]
    private static void JumpToFloor5()
    {
        var run = Object.FindAnyObjectByType<PrototypeDungeonRun>();
        if (run == null) { Debug.LogWarning("Start a run in Play mode first."); return; }
        run.DebugJumpToFloor5();
    }

    [MenuItem("DungeonRanger/Debug/Jump To Floor 5 (Play Mode)", true)]
    private static bool CanJumpFloor() => Application.isPlaying;

    [MenuItem("DungeonRanger/Debug/Preview Victory Screen (Play Mode)")]
    private static void PreviewVictory()
    {
        // Records a test run on the leaderboard (clear it afterwards if needed).
        PrototypeLeaderboard.Record(1234, 5, 300f, true);
        PrototypeVictoryScreen.Show();
    }

    [MenuItem("DungeonRanger/Debug/Preview Victory Screen (Play Mode)", true)]
    private static bool CanPreviewVictory() => Application.isPlaying;

    [MenuItem("DungeonRanger/Debug/Jump To Goo (Play Mode)", true)]
    private static bool CanJump() => Application.isPlaying;
}
