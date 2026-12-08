using UnityEngine;

/// <summary>
/// Presentation only: short UI sound effects. `MenuOpen` plays a quick hand clap whenever a
/// menu opens (inventory, pause, talents, item actions, title-screen panels). The clap is
/// synthesized once in code (original, no audio asset): three tight band-passed noise bursts
/// followed by a short decaying tail, like real claps. Plays on unscaled time, so it works
/// while the game is paused; volume follows Settings (AudioListener.volume).
/// </summary>
public sealed class PrototypeSfx : MonoBehaviour
{
    private const int SampleRate = 44100;

    [SerializeField, Range(0f, 1f)] private float clapVolume = 0.5f;

    private static PrototypeSfx instance;
    private AudioSource source;
    private AudioClip clap;

    public static void MenuOpen()
    {
        var sfx = Instance();
        // Slight pitch variation so repeated opens do not sound identical.
        sfx.source.pitch = Random.Range(0.94f, 1.08f);
        sfx.source.PlayOneShot(sfx.clap, sfx.clapVolume);
    }

    /// <summary>Plays any effect clip (trap sounds and the like) without position, at a slight random pitch.</summary>
    public static void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        var sfx = Instance();
        sfx.source.pitch = Random.Range(0.96f, 1.04f);
        sfx.source.PlayOneShot(clip, volume);
    }

    private static PrototypeSfx Instance()
    {
        if (instance != null) return instance;
        var host = new GameObject("Sfx");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<PrototypeSfx>();
        instance.source = host.AddComponent<AudioSource>();
        instance.source.playOnAwake = false;
        instance.source.spatialBlend = 0f;
        instance.source.ignoreListenerPause = true;
        instance.clap = BuildClap();
        return instance;
    }

    private static AudioClip BuildClap()
    {
        var length = (int)(SampleRate * 0.2f);
        var data = new float[length];
        var random = new System.Random(4321);
        // Band-pass (biquad) around 1.4 kHz gives the clap its papery "smack".
        const float frequency = 1400f;
        const float q = 0.9f;
        var w = 2f * Mathf.PI * frequency / SampleRate;
        var alpha = Mathf.Sin(w) / (2f * q);
        var a0 = 1f + alpha;
        float b0 = alpha / a0, b2 = -alpha / a0, a1 = -2f * Mathf.Cos(w) / a0, a2 = (1f - alpha) / a0;
        float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
        var peak = 0.0001f;
        for (var i = 0; i < length; i++)
        {
            var t = (float)i / SampleRate;
            // Three quick bursts (hands meeting) 9 ms apart, then the main tail.
            var envelope = 0f;
            for (var b = 0; b < 3; b++)
            {
                var start = b * 0.009f;
                if (t >= start) envelope += Mathf.Exp(-(t - start) / 0.003f) * 0.8f;
            }
            if (t >= 0.027f) envelope += Mathf.Exp(-(t - 0.027f) / 0.035f);
            var x = ((float)random.NextDouble() * 2f - 1f) * envelope;
            var y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            data[i] = y;
            peak = Mathf.Max(peak, Mathf.Abs(y));
        }
        for (var i = 0; i < length; i++) data[i] = data[i] / peak * 0.9f;
        var clip = AudioClip.Create("Menu Clap", length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
