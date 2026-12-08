using UnityEngine;

/// <summary>
/// Presentation only: looping hiss for toxic and paralytic gas, and crackle for electricity,
/// whose loudness follows how much of that blob is on the floor: loud while a cloud is thick,
/// fading as it thins, silent once it is gone. Loudest at the trap volume (half the music's).
/// Sits on the same object as PrototypeBlobs.
/// </summary>
[RequireComponent(typeof(PrototypeBlobs))]
public sealed class PrototypeBlobSounds : MonoBehaviour
{
    [Tooltip("Blob amount (summed over the floor) at which a loop is at full volume.")]
    [SerializeField] private float fullGasAmount = 200f;
    [SerializeField] private float fullElectricityAmount = 30f;
    [SerializeField] private float fadeSpeed = 1.5f;

    private PrototypeBlobs blobs;
    private AudioSource[] sources;
    private static readonly PrototypeBlobs.Kind[] Kinds = { PrototypeBlobs.Kind.ToxicGas, PrototypeBlobs.Kind.ParalyticGas, PrototypeBlobs.Kind.Electricity };
    private static readonly PrototypeTrapSounds.Loop[] LoopFor = { PrototypeTrapSounds.Loop.ToxicGas, PrototypeTrapSounds.Loop.ParalyticGas, PrototypeTrapSounds.Loop.Electricity };

    private void Awake()
    {
        blobs = GetComponent<PrototypeBlobs>();
        sources = new AudioSource[Kinds.Length];
        for (var i = 0; i < Kinds.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            sources[i] = source;
        }
    }

    private void Update()
    {
        for (var i = 0; i < Kinds.Length; i++)
        {
            var full = Kinds[i] == PrototypeBlobs.Kind.Electricity ? fullElectricityAmount : fullGasAmount;
            var target = PrototypeTrapSounds.TrapVolume * Mathf.Sqrt(Mathf.Clamp01(blobs.Volume(Kinds[i]) / full));
            var source = sources[i];
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.unscaledDeltaTime);
            if (source.volume > 0.001f && !source.isPlaying)
            {
                if (source.clip == null) source.clip = PrototypeTrapSounds.LoopClip(LoopFor[i]);
                source.Play();
            }
            else if (source.volume <= 0.001f && source.isPlaying) source.Stop();
        }
    }

    // Floors that are switched off go quiet with them (AudioSources stop on disable).
}
