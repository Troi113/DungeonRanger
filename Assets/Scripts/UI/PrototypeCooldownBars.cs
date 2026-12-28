using UnityEngine;

/// <summary>
/// Presentation only: small reload bars under the ranger's feet while the bow (blue) or the wand
/// (orange) is cooling down. Each bar empties as its weapon becomes ready and is hidden when ready.
/// Drawn by PrototypeGameUI inside its scaled OnGUI.
/// </summary>
public static class PrototypeCooldownBars
{
    private const float Width = 70f;
    private const float Height = 7f;
    private const float Gap = 3f;
    private static readonly Color BowColor = new(0.45f, 0.75f, 1f);
    private static readonly Color WandColor = new(1f, 0.6f, 0.2f);

    private static GameObject cachedHero;
    private static PrototypeCombat combat;
    private static PrototypeWandUser wands;

    public static void Draw(GameObject hero)
    {
        var camera = Camera.main;
        if (hero == null || camera == null) return;
        if (hero != cachedHero)
        {
            cachedHero = hero;
            combat = hero.GetComponent<PrototypeCombat>();
            wands = hero.GetComponent<PrototypeWandUser>();
        }
        var bow = combat != null ? combat.BowCooldownFraction : 0f;
        var wand = wands != null ? wands.CooldownFraction : 0f;
        if (bow <= 0f && wand <= 0f) return;

        var screen = camera.WorldToScreenPoint(hero.transform.position + Vector3.down * 0.9f);
        if (screen.z <= 0f) return;
        var guiScale = Screen.height > 0 ? PrototypeUITheme.Height / Screen.height : 1f;
        var x = screen.x * guiScale - Width * 0.5f;
        var y = (Screen.height - screen.y) * guiScale + 6f;
        if (bow > 0f) { PrototypeUITheme.DrawBar(new Rect(x, y, Width, Height), bow, BowColor); y += Height + Gap; }
        if (wand > 0f) PrototypeUITheme.DrawBar(new Rect(x, y, Width, Height), wand, WandColor);
    }
}
