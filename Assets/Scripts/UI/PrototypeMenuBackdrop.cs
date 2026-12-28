using UnityEngine;

/// <summary>
/// Presentation only: the living title-screen backdrop. The wallpaper drifts in a slow
/// "Ken Burns" pan and leans toward the mouse (parallax), warm torchlight breathes on both
/// sides, low mist rolls along the floor, embers rise and flicker, and a vignette frames it.
/// Everything is a pure function of time (no per-frame allocations or state); positions come
/// from a fixed seed so the scene is the same every launch.
/// </summary>
public static class PrototypeMenuBackdrop
{
    private const int EmberCount = 46;
    private const float Zoom = 1.08f;
    private const float ParallaxPixels = 14f;
    private static readonly float[] Seeds = BuildSeeds();
    private static Vector2 smoothedMouse = new(0.5f, 0.5f);

    private static float[] BuildSeeds()
    {
        var rng = new System.Random(7741);
        var seeds = new float[EmberCount * 5];
        for (var i = 0; i < seeds.Length; i++) seeds[i] = (float)rng.NextDouble();
        return seeds;
    }

    public static void Draw(Rect screen, Texture2D wallpaper, float time)
    {
        PrototypeUITheme.Fill(screen, new Color(0.03f, 0.03f, 0.035f));
        DrawWallpaper(screen, wallpaper, time);
        DrawTorchlight(screen, time);
        DrawMist(screen, time);
        DrawEmbers(screen, time);
        PrototypeUITheme.DrawVignette(screen, 0.85f);
    }

    private static void DrawWallpaper(Rect screen, Texture2D wallpaper, float time)
    {
        if (wallpaper == null) return;
        // Ease the mouse so the parallax glides.
        var mouse = Event.current != null ? Event.current.mousePosition : screen.center;
        var target = new Vector2(Mathf.Clamp01(mouse.x / Mathf.Max(1f, screen.width)), Mathf.Clamp01(mouse.y / Mathf.Max(1f, screen.height)));
        if (Event.current != null && Event.current.type == EventType.Repaint)
            smoothedMouse = Vector2.Lerp(smoothedMouse, target, 0.06f);

        // Cover the screen (like ScaleAndCrop), zoomed in a little so there is room to drift.
        var aspect = (float)wallpaper.width / wallpaper.height;
        var size = screen.width / screen.height > aspect
            ? new Vector2(screen.width, screen.width / aspect)
            : new Vector2(screen.height * aspect, screen.height);
        var breathe = 1f + 0.015f * Mathf.Sin(time * 0.12f);
        size *= Zoom * breathe;
        var slack = size - screen.size;
        var drift = new Vector2(Mathf.Sin(time * 0.05f), Mathf.Sin(time * 0.037f + 1.3f)) * 0.35f;
        var lean = (smoothedMouse - new Vector2(0.5f, 0.5f)) * -2f * ParallaxPixels;
        var offset = new Vector2(slack.x * (0.5f + drift.x * 0.5f), slack.y * (0.5f + drift.y * 0.5f)) - lean;
        offset.x = Mathf.Clamp(offset.x, 0f, slack.x);
        offset.y = Mathf.Clamp(offset.y, 0f, slack.y);
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, PrototypeUITheme.GlobalAlpha);
        GUI.DrawTexture(new Rect(screen.x - offset.x, screen.y - offset.y, size.x, size.y), wallpaper, ScaleMode.StretchToFill, false);
        GUI.color = old;
    }

    private static void DrawTorchlight(Rect screen, float time)
    {
        // Two torches (left and right of the art) breathing out of step.
        for (var side = 0; side < 2; side++)
        {
            var flicker = 0.18f + 0.07f * Mathf.Sin(time * 7.1f + side * 2f) + 0.05f * Mathf.Sin(time * 13.3f + side);
            var x = side == 0 ? screen.width * 0.06f : screen.width * 0.94f;
            var size = screen.height * 0.75f;
            PrototypeUITheme.DrawGlow(new Rect(x - size * 0.5f, screen.height * 0.42f - size * 0.5f, size, size), new Color(1f, 0.55f, 0.2f, flicker));
        }
    }

    private static void DrawMist(Rect screen, float time)
    {
        for (var i = 0; i < 4; i++)
        {
            var width = screen.width * (0.7f + 0.15f * i);
            var travel = Mathf.Repeat(time * (0.008f + 0.004f * i) + i * 0.27f, 1f);
            var x = Mathf.Lerp(-width, screen.width, travel);
            var y = screen.height * (0.78f + 0.05f * i) - 60f;
            PrototypeUITheme.DrawGlow(new Rect(x, y, width, 150f), new Color(0.55f, 0.75f, 0.7f, 0.07f));
        }
    }

    private static void DrawEmbers(Rect screen, float time)
    {
        for (var i = 0; i < EmberCount; i++)
        {
            var s0 = Seeds[i * 5];
            var s1 = Seeds[i * 5 + 1];
            var s2 = Seeds[i * 5 + 2];
            var s3 = Seeds[i * 5 + 3];
            var s4 = Seeds[i * 5 + 4];
            var speed = 18f + 34f * s1;                           // GUI pixels per second, rising
            var span = screen.height + 80f;
            var rise = Mathf.Repeat(time * speed + s2 * span, span);
            var y = screen.height + 30f - rise;
            var life = rise / span;                               // 0 at the floor, 1 at the top
            var x = screen.width * s0 + Mathf.Sin(time * (0.6f + s3) + s4 * 6.28f) * (20f + 30f * s3);
            var size = 3f + 5f * s4;
            var flicker = 0.6f + 0.4f * Mathf.Sin(time * (5f + 6f * s3) + s0 * 30f);
            var alpha = Mathf.Sin(life * Mathf.PI) * flicker * 0.9f;
            if (alpha <= 0.02f) continue;
            var color = Color.Lerp(new Color(1f, 0.8f, 0.35f), new Color(1f, 0.35f, 0.1f), s1);
            color.a = alpha;
            PrototypeUITheme.DrawGlow(new Rect(x - size * 2f, y - size * 2f, size * 4f, size * 4f), new Color(color.r, color.g * 0.8f, color.b, alpha * 0.35f));
            PrototypeUITheme.DrawGlow(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), color);
        }
    }
}
