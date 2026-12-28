using UnityEngine;

/// <summary>
/// One playing piece of music: a track and, if it has one, a second layer of the same length that
/// runs in step with it and can be raised and lowered on top. The music player fades between two decks.
/// </summary>
public sealed class PrototypeMusicDeck
{
    private const double StartDelay = 0.1; // both layers are booked for the same moment
    private const float AllowedDrift = 0.03f;

    private readonly AudioSource track;
    private readonly AudioSource layer;

    public PrototypeMusicDeck(GameObject host)
    {
        track = NewSource(host);
        layer = NewSource(host);
    }

    public bool IsPlaying => track.isPlaying;

    public bool IsPlayingClip(AudioClip clip) => track.isPlaying && track.clip == clip;

    /// <summary>Songs are big, so they load in the background (an import setting); start them once IsReady.</summary>
    public static void Load(AudioClip clip, AudioClip layerClip)
    {
        clip.LoadAudioData();
        if (layerClip != null) layerClip.LoadAudioData();
    }

    public static bool IsReady(AudioClip clip, AudioClip layerClip) =>
        clip.loadState != AudioDataLoadState.Loading && (layerClip == null || layerClip.loadState != AudioDataLoadState.Loading);

    public void Play(AudioClip clip, AudioClip layerClip, bool loop)
    {
        var start = AudioSettings.dspTime + StartDelay;
        Begin(track, clip, loop, start);
        if (layerClip != null) Begin(layer, layerClip, loop, start);
        else Clear(layer);
    }

    public void Stop()
    {
        Clear(track);
        Clear(layer);
    }

    /// <summary>`layerAmount` 0..1 brings the layer in, while the track sinks to `trackUnderLayer` of its volume.</summary>
    public void SetVolume(float volume, float layerAmount, float trackUnderLayer)
    {
        var hasLayer = layer.clip != null;
        track.volume = hasLayer ? volume * Mathf.Lerp(1f, trackUnderLayer, layerAmount) : volume;
        layer.volume = hasLayer ? volume * layerAmount : 0f;
    }

    /// <summary>Puts a layer that slipped out of step back, but only while nobody can hear it.</summary>
    public void KeepInStep()
    {
        if (layer.clip == null || layer.volume > 0f || !track.isPlaying || !layer.isPlaying) return;
        if (Mathf.Abs(track.time - layer.time) <= AllowedDrift) return;
        layer.time = Mathf.Min(track.time, layer.clip.length - AllowedDrift);
    }

    private static AudioSource NewSource(GameObject host)
    {
        var source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private static void Begin(AudioSource source, AudioClip clip, bool loop, double start)
    {
        if (source.clip != clip) Clear(source);
        source.Stop();
        source.clip = clip;
        source.loop = loop;
        source.volume = 0f;
        source.PlayScheduled(start);
    }

    private static void Clear(AudioSource source)
    {
        source.Stop();
        if (source.clip != null) source.clip.UnloadAudioData(); // or every song heard so far stays in memory
        source.clip = null;
    }
}
