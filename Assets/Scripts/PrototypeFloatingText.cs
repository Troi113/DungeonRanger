using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: small numbers that pop up over the ranger or an enemy when health
/// changes ("-1" in red for damage, "+1" in green for healing), rise and fade out. Gameplay
/// code calls Damage / Heal with a world position; PrototypeGameUI draws them each OnGUI.
/// </summary>
public static class PrototypeFloatingText
{
    private const float Lifetime = 0.9f;
    private const float Rise = 1.6f;      // world units over the lifetime
    private const int MaxEntries = 40;
    private static readonly Color DamageColor = new(1f, 0.32f, 0.25f);
    private static readonly Color HealColor = new(0.45f, 1f, 0.45f);

    private struct Entry
    {
        public Vector3 World;
        public string Text;
        public Color Color;
        public float Start;
        public float Drift;
        public float Lifetime;
        public int Size;
    }

    private static readonly List<Entry> Entries = new();

    public static void Damage(Vector3 world, int amount) { if (amount > 0) Add(world, "-" + amount, DamageColor); }

    public static void Heal(Vector3 world, int amount) { if (amount > 0) Add(world, "+" + amount, HealColor); }

    /// <summary>Any short floating text (a sheep's "Baa!").</summary>
    public static void Say(Vector3 world, string text, Color color) => Add(world, text, color);

    /// <summary>A big, slower text that rises straight up (level up).</summary>
    public static void Announce(Vector3 world, string text, Color color, int size, float lifetime)
    {
        if (Entries.Count >= MaxEntries) Entries.RemoveAt(0);
        Entries.Add(new Entry { World = world, Text = text, Color = color, Start = Time.unscaledTime, Lifetime = lifetime, Size = size });
    }

    private static void Add(Vector3 world, string text, Color color)
    {
        if (Entries.Count >= MaxEntries) Entries.RemoveAt(0);
        // A little sideways spread so numbers in quick succession do not stack exactly.
        Entries.Add(new Entry { World = world, Text = text, Color = color, Start = Time.unscaledTime, Drift = Random.Range(-0.35f, 0.35f),
            Lifetime = Lifetime, Size = 20 });
    }

    /// <summary>Draws the live numbers; call inside OnGUI after PrototypeUITheme.BeginScaledGui.</summary>
    public static void Draw()
    {
        // Settings: battle text can be turned off (entries still expire and stay capped).
        if (!PrototypeSettings.BattleText) return;
        var camera = Camera.main;
        if (camera == null || Entries.Count == 0) return;
        var guiScale = Screen.height > 0 ? PrototypeUITheme.Height / Screen.height : 1f;
        var now = Time.unscaledTime;
        for (var i = Entries.Count - 1; i >= 0; i--)
        {
            var entry = Entries[i];
            var age = (now - entry.Start) / entry.Lifetime;
            if (age >= 1f) { Entries.RemoveAt(i); continue; }
            var rise = 1f - (1f - age) * (1f - age);
            var world = entry.World + Vector3.up * (Rise * rise) + camera.transform.right * entry.Drift;
            var screen = camera.WorldToScreenPoint(world);
            if (screen.z <= 0f) continue;
            var x = screen.x * guiScale;
            var y = (Screen.height - screen.y) * guiScale;
            // Pops slightly larger at first, then fades over the second half.
            var size = Mathf.RoundToInt(Mathf.Lerp(entry.Size * 1.3f, entry.Size, Mathf.Clamp01(age * 3f)));
            var color = entry.Color;
            color.a = age < 0.5f ? 1f : 1f - (age - 0.5f) * 2f;
            var shadow = new Color(0f, 0f, 0f, color.a * 0.8f);
            var rect = new Rect(x - 160f, y - 30f, 320f, 60f);
            PrototypeUITheme.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), entry.Text, size, shadow, TextAnchor.MiddleCenter, true);
            PrototypeUITheme.Label(rect, entry.Text, size, color, TextAnchor.MiddleCenter, true);
        }
    }

    public static void Clear() => Entries.Clear();
}
