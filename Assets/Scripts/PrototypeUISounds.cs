using UnityEngine;

/// <summary>
/// Presentation only: soft UI sounds synthesized once in code (no audio assets). `Hover` is a
/// short, muted wooden tick when the mouse moves onto a button; `Click` is a slightly heavier
/// metal-on-wood knock when one is pressed. Played through PrototypeSfx, so volume follows
/// Settings. Silent outside Play mode.
/// </summary>
public static class PrototypeUISounds
{
    private const int SampleRate = 44100;
    private const float HoverVolume = 0.18f;
    private const float ClickVolume = 0.35f;

    private static AudioClip hover;
    private static AudioClip click;

    public static void Hover()
    {
        if (!Application.isPlaying) return;
        if (hover == null) hover = Build("ui_hover", 0.045f, 2400f, 34f, 0.25f, 1);
        PrototypeSfx.Play(hover, HoverVolume);
    }

    public static void Click()
    {
        if (!Application.isPlaying) return;
        if (click == null) click = Build("ui_click", 0.09f, 1250f, 26f, 0.55f, 2);
        PrototypeSfx.Play(click, ClickVolume);
    }

    /// <summary>A resonant knock: a decaying sine plus a little filtered noise, with `hits` quick strikes.</summary>
    private static AudioClip Build(string name, float seconds, float pitch, float decay, float noise, int hits)
    {
        var length = Mathf.CeilToInt(seconds * SampleRate);
        var data = new float[length];
        var rng = new System.Random(name.GetHashCode());
        var smoothed = 0f;
        for (var h = 0; h < hits; h++)
        {
            var start = h * Mathf.RoundToInt(0.012f * SampleRate);
            var amp = h == 0 ? 1f : 0.55f;
            for (var i = start; i < length; i++)
            {
                var t = (i - start) / (float)SampleRate;
                var env = Mathf.Exp(-t * decay * 10f) * amp;
                smoothed += ((float)rng.NextDouble() * 2f - 1f - smoothed) * 0.35f;
                var tone = Mathf.Sin(2f * Mathf.PI * pitch * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * pitch * 2.7f * t) * 0.2f;
                data[i] += (tone + smoothed * noise) * env;
            }
        }
        var peak = 0.0001f;
        foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
        for (var i = 0; i < length; i++) data[i] = data[i] / peak * 0.8f;
        var clip = AudioClip.Create(name, length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
