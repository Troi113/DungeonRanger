using UnityEngine;

/// <summary>The one-time mastery choice, shown in place of the talents (O) once the prison's boss is dead.</summary>
public static class PrototypeSubclassPanel
{
    public static PrototypeSubclass OptionAt(PrototypeHero hero, int index) => index == 0 ? hero.Info.First : hero.Info.Second;

    /// <summary>Returns the option clicked, or -1.</summary>
    public static int Draw(PrototypeHero hero, int cursor)
    {
        const float width = 560f;
        const float height = 330f;
        var x = (PrototypeUITheme.Width - width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));
        PrototypeUITheme.Label(new Rect(x, y + 20f, width, 36f), "Choose your mastery", 24, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
        var clicked = -1;
        for (var i = 0; i < 2; i++)
        {
            var option = OptionAt(hero, i);
            var row = new Rect(x + 24f, y + 74f + i * 98f, width - 48f, 88f);
            PrototypeUITheme.DrawSlot(row, false, i == cursor);
            PrototypeUITheme.Label(new Rect(row.x + 18f, row.y + 10f, row.width - 36f, 28f), option.ToString(), 19, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
            PrototypeUITheme.Label(new Rect(row.x + 18f, row.y + 40f, row.width - 36f, 42f), PrototypeHeroClasses.Describe(option), 14, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) clicked = i;
        }
        PrototypeUITheme.Label(new Rect(x + 24f, y + height - 48f, width - 48f, 28f), "W / S: choose    J: confirm (cannot be changed)    O / Esc: later", 13,
            PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
        return clicked;
    }
}
