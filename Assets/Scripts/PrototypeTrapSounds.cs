using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: one sound per trap type, played when the trap goes off. Every sound is
/// synthesized once in code (original work, no audio assets), seeded so it is always the same:
///   Toxic gas: a long rising hiss.        Paralytic gas: a lower, wobbling hiss.
///   Fire: a whoosh with crackles.         Poison dart: a click and a falling whistle.
///   Alarm: a two-tone siren.              Lightning: a sharp crack and a low rumble.
///   Gripping: a heavy metal clank.        Summoning: an eerie rising chord.
/// Played through PrototypeSfx (same volume as other effects).
/// </summary>
public static class PrototypeTrapSounds
{
    private const int SampleRate = 44100;
    private const float Volume = 0.7f;
    private static readonly Dictionary<PrototypeTrapType, AudioClip> Clips = new();

    public static void Play(PrototypeTrapType type)
    {
        if (!Clips.TryGetValue(type, out var clip) || clip == null) Clips[type] = clip = Build(type);
        PrototypeSfx.Play(clip, Volume);
    }

    private static AudioClip Build(PrototypeTrapType type)
    {
        var random = new System.Random(9100 + (int)type);
        float Noise() => (float)random.NextDouble() * 2f - 1f;
        float seconds;
        System.Func<float, float> sample;
        // A one-pole low-pass state, shared by the noise-based sounds.
        var low = 0f;
        float LowPass(float x, float amount) => low += (x - low) * amount;
        switch (type)
        {
            case PrototypeTrapType.ToxicGas:
                seconds = 1.1f;
                sample = t => (Noise() - LowPass(Noise(), 0.15f)) * Swell(t, 0.25f, 1.1f) * 0.8f;
                break;
            case PrototypeTrapType.ParalyticGas:
                seconds = 1.2f;
                sample = t => LowPass(Noise(), 0.12f + 0.06f * Mathf.Sin(t * 30f)) * Swell(t, 0.2f, 1.2f) * 2.2f;
                break;
            case PrototypeTrapType.Fire:
                seconds = 0.9f;
                sample = t =>
                {
                    var whoosh = LowPass(Noise(), Mathf.Lerp(0.02f, 0.25f, Mathf.Clamp01(t / 0.3f))) * Swell(t, 0.12f, 0.9f) * 3f;
                    var crackle = random.NextDouble() < 0.0015 ? Noise() * 0.9f : 0f;
                    return whoosh + crackle;
                };
                break;
            case PrototypeTrapType.PoisonDart:
                seconds = 0.35f;
                sample = t =>
                {
                    var click = t < 0.012f ? Noise() * (1f - t / 0.012f) : 0f;
                    var pitch = Mathf.Lerp(2600f, 900f, t / 0.35f);
                    var whistle = t > 0.02f ? Mathf.Sin(2f * Mathf.PI * pitch * t) * Mathf.Exp(-(t - 0.02f) / 0.12f) * 0.5f : 0f;
                    return click + whistle;
                };
                break;
            case PrototypeTrapType.Alarm:
                seconds = 1.3f;
                sample = t =>
                {
                    var high = (int)(t / 0.16f) % 2 == 0;
                    var tone = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (high ? 950f : 720f) * t)) * 0.25f;
                    return tone * Swell(t, 0.01f, 1.3f);
                };
                break;
            case PrototypeTrapType.Lightning:
                seconds = 1.2f;
                sample = t =>
                {
                    var crack = Noise() * Mathf.Exp(-t / 0.04f);
                    var rumble = LowPass(Noise(), 0.01f) * Mathf.Exp(-t / 0.45f) * 6f;
                    return crack + rumble;
                };
                break;
            case PrototypeTrapType.Gripping:
                seconds = 0.8f;
                sample = t =>
                {
                    var snap = t < 0.01f ? Noise() : 0f;
                    var clank = (Mathf.Sin(2f * Mathf.PI * 330f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 857f * t) +
                                 0.5f * Mathf.Sin(2f * Mathf.PI * 1390f * t)) * Mathf.Exp(-t / 0.18f) * 0.4f;
                    return snap + clank;
                };
                break;
            default: // Summoning
                seconds = 1.3f;
                sample = t =>
                {
                    var rise = 1f + 0.5f * t;
                    var vibrato = 1f + 0.01f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                    var chord = 0f;
                    foreach (var f in new[] { 220f, 277f, 330f, 415f })
                        chord += Mathf.Sin(2f * Mathf.PI * f * rise * vibrato * t);
                    return chord * 0.15f * Swell(t, 0.3f, 1.3f);
                };
                break;
        }

        var length = (int)(SampleRate * seconds);
        var data = new float[length];
        var peak = 0.0001f;
        for (var i = 0; i < length; i++)
        {
            data[i] = sample((float)i / SampleRate);
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }
        for (var i = 0; i < length; i++) data[i] = data[i] / peak * 0.9f;
        var clip = AudioClip.Create($"Trap {type}", length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Fades in over `attack` seconds and out toward `length`.</summary>
    private static float Swell(float t, float attack, float length) =>
        Mathf.Clamp01(t / attack) * Mathf.Clamp01((length - t) / (length * 0.5f));
}
