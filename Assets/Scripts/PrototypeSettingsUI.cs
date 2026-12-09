using UnityEngine;

/// <summary>
/// Presentation only: settings controls shared by the title screen and the pause menu.
/// Changes are ignored outside Play mode (the Showcase draws the title screen in edit mode).
/// </summary>
public static class PrototypeSettingsUI
{
    /// <summary>"Sound  80%" (all music and effects) and a slider under it; uses 56 pixels of height from `y`.</summary>
    public static void SoundSlider(float x, float y, float width)
    {
        PrototypeUITheme.Label(new Rect(x, y, width, 26f), $"Sound  {Mathf.RoundToInt(PrototypeSettings.Volume * 100f)}%", 16,
            PrototypeUITheme.Parchment, TextAnchor.MiddleLeft, true);
        var volume = GUI.HorizontalSlider(new Rect(x, y + 34f, width, 20f), PrototypeSettings.Volume, 0f, 1f);
        if (Application.isPlaying && !Mathf.Approximately(volume, PrototypeSettings.Volume)) PrototypeSettings.SetVolume(volume);
    }

    public static void ScreenShakeButton(Rect rect)
    {
        if (PrototypeUITheme.Button(rect, PrototypeSettings.ScreenShake ? "Screen Shake: On" : "Screen Shake: Off") && Application.isPlaying)
            PrototypeSettings.SetScreenShake(!PrototypeSettings.ScreenShake);
    }

    /// <summary>Cycles graphics quality Low -> Medium -> High.</summary>
    public static void GraphicsButton(Rect rect)
    {
        if (PrototypeUITheme.Button(rect, $"Graphics: {PrototypeSettings.GraphicsName(PrototypeSettings.Graphics)}") && Application.isPlaying)
            PrototypeSettings.SetGraphics((PrototypeGraphicsQuality)(((int)PrototypeSettings.Graphics + 1) % 3));
    }

    /// <summary>Shows or hides the floating numbers and words over the battlefield.</summary>
    public static void BattleTextButton(Rect rect)
    {
        if (PrototypeUITheme.Button(rect, PrototypeSettings.BattleText ? "Battle Text: On" : "Battle Text: Off") && Application.isPlaying)
            PrototypeSettings.SetBattleText(!PrototypeSettings.BattleText);
    }
}
