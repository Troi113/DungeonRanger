using UnityEngine;

/// <summary>
/// Presentation only: the "put your name on the leaderboard" row shared by the game-over and victory
/// screens. Prefilled with the last name used; Enter or the Save button writes it to the last run's
/// leaderboard entry. Runs that missed the top 10 just say so.
/// </summary>
public static class PrototypeNameEntry
{
    private const string ControlName = "LeaderboardName";
    private static PrototypeLeaderboard.Entry editing;
    private static string text;
    private static bool saved;

    /// <summary>True while the name box has keyboard focus (so game hotkeys like R stay quiet).</summary>
    public static bool IsTyping { get; private set; }

    /// <summary>Draws the row inside `rect` (about 76 high).</summary>
    public static void Draw(Rect rect)
    {
        var run = PrototypeLeaderboard.LastRun;
        if (run == null) { IsTyping = false; return; }
        if (!PrototypeLeaderboard.LastRunOnBoard)
        {
            IsTyping = false;
            PrototypeUITheme.Label(new Rect(rect.x, rect.y + 20f, rect.width, 28f), "This run did not make the top 10.", 15, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
            return;
        }
        if (editing != run)
        {
            editing = run;
            text = run.Name ?? "";
            saved = false;
        }

        if (saved)
        {
            IsTyping = false;
            PrototypeUITheme.Label(new Rect(rect.x, rect.y, rect.width, 28f), "On the leaderboard as", 14, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
            PrototypeUITheme.Label(new Rect(rect.x, rect.y + 28f, rect.width, 36f), run.DisplayName, 22, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
            return;
        }

        PrototypeUITheme.Label(new Rect(rect.x, rect.y, rect.width, 24f), "Enter your name for the leaderboard", 14, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter);
        var submit = Event.current.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == ControlName &&
                     (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
        var buttonWidth = 100f;
        var field = new Rect(rect.x, rect.y + 28f, rect.width - buttonWidth - 8f, 42f);
        text = PrototypeUITheme.TextField(field, text, 18, ControlName, PrototypeLeaderboard.MaxNameLength);
        IsTyping = GUI.GetNameOfFocusedControl() == ControlName;
        if (PrototypeUITheme.Button(new Rect(field.xMax + 8f, field.y, buttonWidth, 42f), "Save") || submit)
        {
            if (Application.isPlaying) PrototypeLeaderboard.NameLastRun(text);
            saved = true;
            IsTyping = false;
            GUI.FocusControl(null);
            if (submit) Event.current.Use();
        }
    }
}
