using UnityEngine;

/// <summary>
/// Presentation only: full-screen effects when a trap catches the ranger. A coloured vignette
/// (dark-to-colour edges) plus a light tint over the whole screen, fading out, each trap with
/// its own colour and rhythm, plus a camera shake for the ones that hurt:
///   Toxic gas: sickly green edges that slowly breathe.   Paralytic gas: a long yellow haze.
///   Fire: an orange flash and shake.                      Poison dart: a quick purple sting.
///   Alarm: three red pulses.                              Lightning: a white flash that flickers, big shake.
///   Gripping: dark edges that squeeze in, shake.          Summoning: a purple pulse.
/// Drawn on top of the HUD on unscaled time. Shakes follow the Screen Shake setting.
/// </summary>
public sealed class PrototypeScreenEffects : MonoBehaviour
{
    private struct Look
    {
        public Color Color;
        public float Edges;     // vignette strength at the start (0..1)
        public float Tint;      // whole-screen tint at the start (0..1)
        public float Seconds;
        public int Pulses;      // 0: one fade; n: n pulses over the duration
        public bool Flicker;
        public bool Squeeze;    // the vignette closes in, then lets go
        public bool Breathe;    // slow wobble while it fades
        public float Shake;
    }

    [Tooltip("Scales every effect's tint and edges, so they stay out of the way.")]
    [SerializeField, Range(0f, 1f)] private float opacity = 0.5f;

    private static PrototypeScreenEffects instance;
    private static Texture2D vignette;
    private static Texture2D white;
    private Look look;
    private float startTime = -100f;

    public static void Trap(PrototypeTrapType type)
    {
        var effect = For(type);
        if (instance == null)
        {
            var host = new GameObject("ScreenEffects");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<PrototypeScreenEffects>();
        }
        instance.look = effect;
        instance.startTime = Time.unscaledTime;
        if (effect.Shake > 0f) PrototypeGameFeel.Shake(effect.Shake, 0.3f);
    }

    private static Look For(PrototypeTrapType type) => type switch
    {
        PrototypeTrapType.ToxicGas => new Look { Color = new Color(0.35f, 0.85f, 0.2f), Edges = 0.8f, Tint = 0.12f, Seconds = 1.8f, Breathe = true },
        PrototypeTrapType.ParalyticGas => new Look { Color = new Color(1f, 0.88f, 0.3f), Edges = 0.7f, Tint = 0.2f, Seconds = 2.2f, Breathe = true },
        PrototypeTrapType.Fire => new Look { Color = new Color(1f, 0.42f, 0.08f), Edges = 0.9f, Tint = 0.3f, Seconds = 0.8f, Shake = 0.35f },
        PrototypeTrapType.PoisonDart => new Look { Color = new Color(0.62f, 0.25f, 0.85f), Edges = 0.65f, Tint = 0.1f, Seconds = 0.6f, Shake = 0.15f },
        PrototypeTrapType.Alarm => new Look { Color = new Color(1f, 0.12f, 0.08f), Edges = 0.85f, Tint = 0.08f, Seconds = 1.3f, Pulses = 3 },
        PrototypeTrapType.Lightning => new Look { Color = new Color(0.88f, 0.94f, 1f), Edges = 0.5f, Tint = 0.75f, Seconds = 0.55f, Flicker = true, Shake = 0.55f },
        PrototypeTrapType.Gripping => new Look { Color = new Color(0.3f, 0.17f, 0.08f), Edges = 1f, Tint = 0.05f, Seconds = 0.9f, Squeeze = true, Shake = 0.3f },
        _ => new Look { Color = new Color(0.55f, 0.2f, 0.9f), Edges = 0.75f, Tint = 0.12f, Seconds = 1.3f, Pulses = 2 }
    };

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var age = Time.unscaledTime - startTime;
        if (age >= look.Seconds || look.Seconds <= 0f) return;
        var progress = age / look.Seconds;

        var strength = 1f - progress;
        if (look.Pulses > 0) strength = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * look.Pulses)) * (1f - progress * 0.5f);
        if (look.Breathe) strength *= 0.8f + 0.2f * Mathf.Sin(age * 9f);
        if (look.Flicker && age < 0.25f && (int)(age * 30f) % 2 == 1) strength *= 0.3f;

        EnsureTextures();
        var previousDepth = GUI.depth;
        var previousColor = GUI.color;
        GUI.depth = -1000; // over the HUD
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);

        var tint = look.Color;
        tint.a = look.Tint * (look.Flicker ? strength * strength : strength) * opacity;
        GUI.color = tint;
        GUI.DrawTexture(screen, white);

        var edges = look.Color;
        edges.a = look.Edges * strength * opacity;
        GUI.color = edges;
        // Squeeze: draw the vignette smaller (thicker edges) early on, then let it open.
        var squeeze = look.Squeeze ? Mathf.Sin(Mathf.Min(1f, progress * 2f) * Mathf.PI) * 0.18f : 0f;
        var inset = new Rect(screen.width * squeeze, screen.height * squeeze, screen.width * (1f - 2f * squeeze), screen.height * (1f - 2f * squeeze));
        if (squeeze > 0f)
        {
            // The band outside the shrunken vignette is solid colour.
            GUI.DrawTexture(new Rect(0f, 0f, screen.width, inset.y), white);
            GUI.DrawTexture(new Rect(0f, inset.yMax, screen.width, screen.height - inset.yMax), white);
            GUI.DrawTexture(new Rect(0f, inset.y, inset.x, inset.height), white);
            GUI.DrawTexture(new Rect(inset.xMax, inset.y, screen.width - inset.xMax, inset.height), white);
        }
        GUI.DrawTexture(squeeze > 0f ? inset : screen, vignette);

        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }

    /// <summary>White texture, and a white vignette: clear in the middle, opaque at the corners.</summary>
    private static void EnsureTextures()
    {
        if (white == null)
        {
            white = new Texture2D(1, 1) { name = "Screen Effect White" };
            white.SetPixel(0, 0, Color.white);
            white.Apply();
        }
        if (vignette != null) return;
        const int size = 128;
        vignette = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Screen Effect Vignette", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var dx = (x + 0.5f) / size * 2f - 1f;
            var dy = (y + 0.5f) / size * 2f - 1f;
            var distance = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
            var alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.95f, distance));
            pixels[x + y * size] = new Color(1f, 1f, 1f, alpha);
        }
        vignette.SetPixels(pixels);
        vignette.Apply();
    }
}
