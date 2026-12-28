using System;
using UnityEngine;

/// <summary>
/// Presentation only: the title screen's How to Play panel. The controls on the left, short
/// notes on how the game works on the right.
/// </summary>
public static class PrototypeHowToPlay
{
    private static readonly (string key, string action)[] Controls =
    {
        ("W A S D", "Move. You face the way you walk."),
        ("J", "Your class attack: bow, slam, bolt or knives."),
        ("K", "Punch, or strike with your melee weapon."),
        ("L", "Zap your equipped wand straight ahead."),
        ("I", "Open the inventory. WASD to pick, J to choose."),
        ("O", "Open the talents. W/S to pick, J to spend."),
        ("Shift", "Tumble a short way forward."),
        ("Space", "Pick up, open, buy, talk, or take the stairs."),
        ("Hold Space", "Stand still to search for traps and doors."),
        ("Esc", "Back out of a menu, or pause the game.")
    };

    private static readonly string[] Notes =
    {
        "Descend 25 floors through five regions, each ruled by a boss, and claim the Amulet on floor 26.",
        "Walk over gold to collect it. Merchants trade on floors 6, 11, 16 and 21. After the second boss, press O to choose a mastery.",
        "Most enemies sleep. Get close or open their door and they may wake.",
        "Gray keys open chests, silver keys open locked treasure rooms, gold keys open gold chests. Keys only work on the floor you found them.",
        "Potions, scrolls and rings are unknown until used. Wear a ring for a while to learn what it does.",
        "Wands recharge over time. Level up to earn talent points.",
        "Hidden traps and doors are everywhere. Search often."
    };

    public static void Draw(Action back)
    {
        const float width = 880f;
        const float height = 560f;
        var panel = new Rect((PrototypeUITheme.Width - width) * 0.5f, (PrototypeUITheme.Height - height) * 0.5f, width, height);
        PrototypeUITheme.DrawPanel(panel);
        PrototypeUITheme.DrawIcon(new Rect(panel.x + 26f, panel.y + 24f, 36f, 36f), PrototypeUITheme.Bow);
        PrototypeUITheme.Label(new Rect(panel.x, panel.y + 22f, panel.width, 40f), "How to Play", 24, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);

        // Controls.
        var x = panel.x + 40f;
        var y = panel.y + 80f;
        PrototypeUITheme.Label(new Rect(x, y, 400f, 26f), "Controls", 17, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        y += 32f;
        foreach (var (key, action) in Controls)
        {
            PrototypeUITheme.Label(new Rect(x, y, 104f, 34f), key, 15, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
            PrototypeUITheme.Label(new Rect(x + 108f, y, 310f, 34f), action, 13, PrototypeUITheme.Parchment, TextAnchor.MiddleLeft, false, true);
            y += 36f;
        }

        // How it works.
        x = panel.x + 470f;
        y = panel.y + 80f;
        PrototypeUITheme.Label(new Rect(x, y, 370f, 26f), "How it works", 17, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        y += 32f;
        foreach (var note in Notes)
        {
            var lines = note.Length > 100 ? 3 : note.Length > 50 ? 2 : 1;
            PrototypeUITheme.Label(new Rect(x, y, 370f, lines * 18f + 6f), note, 13, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);
            y += lines * 18f + 14f;
        }

        if (PrototypeUITheme.Button(new Rect(panel.x + panel.width * 0.5f - 150f, panel.yMax - 70f, 300f, 46f), "Back")) back();
    }
}
