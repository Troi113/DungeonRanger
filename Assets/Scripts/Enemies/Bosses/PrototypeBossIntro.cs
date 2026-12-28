using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Presentation only: a comic-book boss introduction in two beats (in the spirit of Borderlands 2's
/// boss intros; original art and text). When Goo's fight starts the game freezes and:
///   1. Cute: the camera floats in on Goo's front. Pastel wash, sparkles, Goo bounces with big shiny
///      eyes and blushing cheeks (no text).
///   2. A record-scratch beat (everything freezes and drains grey), then a hard cut: red flash, the camera slams in low and
///      looks up, Goo stretches tall with slit eyes and a fanged maw, and a slanted ink banner drops
///      the huge outlined name and a subtitle, holding while the camera pushes in.
/// Then everything slides away and play resumes. Space, Enter or Esc skips after a moment.
/// While it plays PrototypeGameUI.IsGamePaused is true (time stopped, HUD hidden), and the boss
/// music waits for the scary beat.
/// </summary>
public sealed class PrototypeBossIntro : MonoBehaviour
{
    [Header("Timing (seconds, unscaled)")]
    [SerializeField] private float swoopSeconds = 0.6f;
    [SerializeField] private float cuteSeconds = 2.4f;
    [SerializeField] private float scratchSeconds = 0.4f;
    [SerializeField] private float scaryHoldSeconds = 2.8f;
    [SerializeField] private float outroSeconds = 0.5f;
    [SerializeField] private float skipAfterSeconds = 0.7f;
    [Header("Camera (in Goo heights from its centre)")]
    [SerializeField] private float cuteDistance = 2.1f;
    [SerializeField] private float scaryDistance = 1.6f;
    [Header("Look")]
    [SerializeField] private float bannerAngle = -7f;
    [SerializeField] private Color nameColor = new(0.72f, 1f, 0.3f);
    [SerializeField] private Color bannerColor = new(0.05f, 0.06f, 0.04f, 0.94f);
    [SerializeField] private Color accentColor = new(0.45f, 0.85f, 0.15f);
    [SerializeField] private Color pastel = new(1f, 0.72f, 0.86f);

    public static bool IsPlaying { get; private set; }
    /// <summary>True until the scary beat: the boss music waits for it.</summary>
    public static bool HoldBossMusic => IsPlaying && current != null && !current.scaryStarted;

    private static PrototypeBossIntro current;

    private Transform boss;
    private PrototypeGooFace face;
    private string bossName;
    private string mobId;
    private string subtitle;
    private Action finished;
    private float started;
    private bool scaryStarted;
    private float outroAt = -1f;
    private Vector3 cutePosition, cuteLook, scaryPosition, scaryLook, center;
    private readonly Vector4[] splats = new Vector4[14];
    private readonly Vector4[] sparkles = new Vector4[22];

    // Only Goo has a cute side; the other bosses go straight from the swoop to the scary beat.
    private float ScaryAt => face != null ? swoopSeconds + cuteSeconds + scratchSeconds : swoopSeconds;

    /// <summary>Starts the intro on `boss`; `onFinished` runs when play resumes.</summary>
    public static void Play(Transform boss, string name, string subtitle, Action onFinished)
    {
        if (IsPlaying || boss == null) { onFinished?.Invoke(); return; }
        var host = new GameObject("Boss_Intro").AddComponent<PrototypeBossIntro>();
        host.boss = boss;
        host.bossName = name.ToUpperInvariant();
        host.subtitle = subtitle;
        host.finished = onFinished;
        host.Begin();
    }

    private void Begin()
    {
        current = this;
        IsPlaying = true;
        Time.timeScale = 0f;
        started = Time.unscaledTime;
        face = boss.GetComponent<PrototypeGooFace>();
        face?.SetIntroFace(PrototypeGooFace.IntroFace.Cute);

        // Frame Goo from its front (its face is on +Z).
        var enemy = boss.GetComponent<PrototypeEnemy>();
        mobId = enemy != null ? enemy.MobId : "goo";
        var bounds = enemy != null ? enemy.VisualBounds : new Bounds(boss.position, Vector3.one * 3f);
        center = bounds.center;
        var height = Mathf.Max(1f, bounds.size.y);
        var forward = boss.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.back;
        forward.Normalize();
        cutePosition = center + forward * height * cuteDistance + Vector3.up * height * 0.95f;
        cuteLook = center + Vector3.up * height * 0.1f;
        scaryPosition = center + forward * height * scaryDistance + Vector3.up * height * 0.1f;
        scaryPosition.y = Mathf.Max(scaryPosition.y, bounds.min.y + 0.35f);
        scaryLook = center + Vector3.up * height * 0.35f;

        // Fixed layouts (seeded, so every intro looks the same).
        var random = new System.Random(5150);
        for (var i = 0; i < splats.Length; i++)
            splats[i] = new Vector4((float)random.NextDouble(), (float)random.NextDouble(), 30f + (float)random.NextDouble() * 110f, (float)random.NextDouble());
        for (var i = 0; i < sparkles.Length; i++)
            sparkles[i] = new Vector4((float)random.NextDouble(), (float)random.NextDouble(), 10f + (float)random.NextDouble() * 26f, (float)random.NextDouble() * 6.28f);

        PrototypeCameraFollow.FocusPosition = cutePosition;
        PrototypeCameraFollow.FocusLook = cuteLook;
        PrototypeCameraFollow.FocusBlend = 0f;
    }

    private void Update()
    {
        if (boss == null) { End(); return; }
        var now = Time.unscaledTime;
        var t = now - started;

        var keyboard = Keyboard.current;
        if (outroAt < 0f && t > skipAfterSeconds && keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            outroAt = now;
        if (outroAt < 0f && t >= ScaryAt + scaryHoldSeconds) outroAt = now;

        if (!scaryStarted && t >= ScaryAt && outroAt < 0f) StartScary();

        float blend;
        if (!scaryStarted)
        {
            // Cute: ease in, then a slow sideways drift; Goo bounces happily.
            blend = Ease(Mathf.Clamp01(t / swoopSeconds));
            var drift = Mathf.Clamp01((t - swoopSeconds) / cuteSeconds);
            PrototypeCameraFollow.FocusPosition = cutePosition + Vector3.Cross(Vector3.up, cutePosition - center).normalized * drift * 0.8f;
            PrototypeCameraFollow.FocusLook = cuteLook;
            var scratching = t >= swoopSeconds + cuteSeconds;
            var bounce = scratching ? 0f : Mathf.Abs(Mathf.Sin(t * 5.5f));
            face?.SetIntroScale(1f + 0.08f * (1f - bounce), 0.9f + 0.14f * bounce);
        }
        else
        {
            // Scary: hard cut in low, then a slow push toward Goo; it looms and shudders.
            blend = 1f;
            var hold = Mathf.Clamp01((t - ScaryAt) / scaryHoldSeconds);
            PrototypeCameraFollow.FocusPosition = Vector3.Lerp(scaryPosition, center, 0.12f * hold);
            PrototypeCameraFollow.FocusLook = scaryLook;
            var shudder = Mathf.Sin(t * 47f) * 0.02f;
            face?.SetIntroScale(0.92f + shudder, 1.22f - shudder);
        }

        if (outroAt >= 0f)
        {
            var o = Mathf.Clamp01((now - outroAt) / outroSeconds);
            blend *= 1f - Ease(o);
            if (o >= 1f) { End(); return; }
        }
        PrototypeCameraFollow.FocusBlend = blend;
    }

    private void StartScary()
    {
        scaryStarted = true;
        face?.SetIntroFace(PrototypeGooFace.IntroFace.Scary);
        PrototypeCameraFollow.AddShake(0.5f, 0.4f);
        PrototypeCombatSounds.MeleeHit();
        PrototypeCombatSounds.EnemyAttack(mobId);
    }

    private void End()
    {
        IsPlaying = false;
        if (current == this) current = null;
        PrototypeCameraFollow.FocusBlend = 0f;
        if (face != null)
        {
            face.SetIntroFace(PrototypeGooFace.IntroFace.Normal);
            face.SetIntroScale(1f, 1f);
        }
        Time.timeScale = PrototypeGameUI.IsGamePaused ? 0f : 1f;
        var callback = finished;
        finished = null;
        Destroy(gameObject);
        callback?.Invoke();
    }

    private void OnDestroy()
    {
        if (current != this) return;
        // Scene unloaded mid-intro: never leave the game frozen.
        current = null;
        IsPlaying = false;
        PrototypeCameraFollow.FocusBlend = 0f;
    }

    private static float Ease(float x) => 1f - Mathf.Pow(1f - x, 3f);

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.9f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    private void OnGUI()
    {
        if (!IsPlaying) return;
        GUI.depth = -100;
        PrototypeUITheme.BeginScaledGui();
        var w = PrototypeUITheme.Width;
        var h = PrototypeUITheme.Height;
        var now = Time.unscaledTime;
        var t = now - started;
        var outro = outroAt < 0f ? 0f : Mathf.Clamp01((now - outroAt) / outroSeconds);
        var gone = Ease(outro);

        if (!scaryStarted && face != null) DrawCute(w, h, t, gone);
        else if (!scaryStarted) PrototypeUITheme.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.35f * Mathf.Clamp01(t / swoopSeconds) * (1f - gone)));
        else DrawScary(w, h, t - ScaryAt, now, gone);

        // Letterbox bars over everything.
        var bars = Ease(Mathf.Clamp01(t / 0.35f)) * (1f - gone);
        var barHeight = h * (scaryStarted ? 0.13f : 0.08f) * bars;
        PrototypeUITheme.Fill(new Rect(0f, 0f, w, barHeight), Color.black);
        PrototypeUITheme.Fill(new Rect(0f, h - barHeight, w, barHeight), Color.black);
        if (t > skipAfterSeconds && outroAt < 0f && barHeight > 20f)
            PrototypeUITheme.Label(new Rect(0f, h - barHeight + 4f, w - 24f, barHeight - 8f), "Space: skip", 14,
                new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight);
    }

    private void DrawCute(float w, float h, float t, float gone)
    {
        var scratchAt = swoopSeconds + cuteSeconds;
        var scratching = t >= scratchAt;
        var fadeIn = Mathf.Clamp01(t / swoopSeconds) * (1f - gone);

        // Soft pastel wash and a dreamy glow in the middle (drained grey during the scratch).
        var wash = scratching ? new Color(0.5f, 0.5f, 0.5f, 0.35f) : new Color(pastel.r, pastel.g, pastel.b, 0.22f * fadeIn);
        PrototypeUITheme.Fill(new Rect(0f, 0f, w, h), wash);
        if (!scratching)
        {
            // Dreamy pink glow over the middle.
            PrototypeUITheme.DrawGlow(new Rect(w * 0.15f, h * 0.05f, w * 0.7f, h * 0.9f), new Color(1f, 0.85f, 0.95f, 0.35f * fadeIn));
            // Twinkling sparkles drifting upward.
            for (var i = 0; i < sparkles.Length; i++)
            {
                var s = sparkles[i];
                var y = Mathf.Repeat(s.y - t * 0.06f * (0.5f + s.x), 1f);
                var twinkle = 0.5f + 0.5f * Mathf.Sin(t * 6f + s.w);
                var size = s.z * (0.6f + 0.4f * twinkle);
                var color = i % 3 == 0 ? new Color(1f, 1f, 1f, 0.9f * twinkle * fadeIn) : new Color(pastel.r, pastel.g, pastel.b, 0.85f * twinkle * fadeIn);
                PrototypeUITheme.DrawGlow(new Rect(w * s.x - size * 0.5f, h * y - size * 0.5f, size, size), color);
            }
        }

    }

    private void DrawScary(float w, float h, float since, float now, float gone)
    {
        // Red flash on the cut, then a dark blood-red wash and vignette.
        var flash = Mathf.Clamp01(1f - since / 0.22f);
        PrototypeUITheme.Fill(new Rect(0f, 0f, w, h), new Color(0.35f, 0.02f, 0.02f, (0.28f + 0.5f * flash) * (1f - gone)));
        PrototypeUITheme.DrawVignette(new Rect(0f, 0f, w, h), 1f - gone);
        if (flash > 0.6f) PrototypeUITheme.Fill(new Rect(0f, 0f, w, h), new Color(1f, 0.9f, 0.8f, (flash - 0.6f) * 1.5f));

        var pivot = new Vector2(w * 0.5f, h * 0.62f);
        var saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(bannerAngle, pivot);

        // Ink banner: sweeps in from the left, ragged brush ends.
        var sweep = Ease(Mathf.Clamp01((since - 0.1f) / 0.22f));
        var bannerWidth = (w + 400f) * sweep;
        var bannerY = pivot.y - 96f;
        var bannerX = -200f - (w + 400f) * gone;
        var ink = new Color(bannerColor.r, bannerColor.g, bannerColor.b, bannerColor.a * (1f - gone));
        PrototypeUITheme.Fill(new Rect(bannerX, bannerY, bannerWidth, 192f), ink);
        for (var i = 0; i < 9; i++)
        {
            var y = bannerY - 10f + i * 24f;
            var ragged = 30f + Mathf.Abs(Mathf.Sin(i * 2.3f)) * 70f;
            PrototypeUITheme.Fill(new Rect(bannerX + bannerWidth - 6f, y, ragged * sweep, 14f), ink);
        }
        var stripe = new Color(accentColor.r, accentColor.g, accentColor.b, 0.9f * (1f - gone));
        PrototypeUITheme.Fill(new Rect(bannerX, bannerY + 8f, bannerWidth, 5f), stripe);
        PrototypeUITheme.Fill(new Rect(bannerX, bannerY + 179f, bannerWidth, 5f), stripe);

        // Slime splats behind the name.
        for (var i = 0; i < splats.Length; i++)
        {
            var s = splats[i];
            var pop = EaseOutBack(Mathf.Clamp01((since - 0.18f - s.w * 0.25f) / 0.25f)) * (1f - gone);
            if (pop <= 0f) continue;
            var size = s.z * pop;
            var c = new Vector2(w * (0.12f + s.x * 0.76f), bannerY + 20f + s.y * 150f);
            PrototypeUITheme.DrawGlow(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f));
        }

        // The name slams in from the left with an overshoot, the subtitle slides in from the right.
        var nameIn = EaseOutBack(Mathf.Clamp01((since - 0.15f) / 0.35f));
        var shake = Mathf.Clamp01(1f - (since - 0.3f) / 0.25f) * 10f;
        var nameRect = new Rect(Mathf.Lerp(-w, 0f, nameIn) - w * gone + Mathf.Sin(now * 80f) * shake, bannerY - 34f, w, 170f);
        // Long names shrink to fit the screen.
        var nameSize = Mathf.Min(150, Mathf.RoundToInt(w * 1.45f / Mathf.Max(1, bossName.Length)));
        OutlinedLabel(nameRect, bossName, nameSize, nameColor, nameSize / 21f, 1f - gone);

        var subIn = EaseOutBack(Mathf.Clamp01((since - 0.4f) / 0.35f));
        var subRect = new Rect(Mathf.Lerp(w, 0f, subIn) + w * gone, bannerY + 128f, w, 50f);
        OutlinedLabel(subRect, subtitle, 30, PrototypeUITheme.Parchment, 3f, 1f - gone);

        // A small "BOSS" tag on the banner.
        var tagIn = Mathf.Clamp01((since - 0.3f) / 0.2f) * (1f - gone);
        var tag = new Rect(w * 0.5f - 300f + 8f * (1f - tagIn), bannerY - 52f, 120f, 40f);
        PrototypeUITheme.Fill(tag, new Color(0.75f, 0.1f, 0.06f, 0.95f * tagIn));
        PrototypeUITheme.Label(tag, "BOSS", 24, new Color(1f, 0.95f, 0.85f, tagIn), TextAnchor.MiddleCenter, true);

        GUI.matrix = saved;
    }

    /// <summary>Big text with a thick black outline (16 offset copies under the fill) and a hard drop shadow.</summary>
    private static void OutlinedLabel(Rect rect, string text, int size, Color fill, float outline, float alpha)
    {
        if (alpha <= 0f) return;
        var black = new Color(0f, 0f, 0f, alpha);
        for (var i = 0; i < 16; i++)
        {
            var a = i * Mathf.PI * 2f / 16f;
            PrototypeUITheme.Label(new Rect(rect.x + Mathf.Cos(a) * outline, rect.y + Mathf.Sin(a) * outline, rect.width, rect.height), text, size, black, TextAnchor.MiddleCenter, true);
        }
        PrototypeUITheme.Label(new Rect(rect.x + outline * 1.4f, rect.y + outline * 1.8f, rect.width, rect.height), text, size, black, TextAnchor.MiddleCenter, true);
        PrototypeUITheme.Label(rect, text, size, new Color(fill.r, fill.g, fill.b, alpha), TextAnchor.MiddleCenter, true);
    }
}
