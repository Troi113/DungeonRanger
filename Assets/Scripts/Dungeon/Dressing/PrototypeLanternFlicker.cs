using UnityEngine;

/// <summary>
/// Presentation only: the hero's lantern breathes and gutters a little, like a real flame, so
/// the shadows around the ranger never sit still.
/// </summary>
[RequireComponent(typeof(Light))]
public sealed class PrototypeLanternFlicker : MonoBehaviour
{
    [SerializeField] private float flicker = 0.14f;
    [SerializeField] private float speed = 2.4f;
    [SerializeField] private float gutterSpeed = 11f;
    [SerializeField] private float gutter = 0.05f;

    private Light lantern;
    private float baseIntensity;
    private float seed;

    private void Awake()
    {
        lantern = GetComponent<Light>();
        baseIntensity = lantern.intensity;
        seed = Random.value * 100f;
    }

    private void Update()
    {
        var time = Time.time;
        var slow = Mathf.PerlinNoise(seed, time * speed) * 2f - 1f;
        var fast = Mathf.PerlinNoise(seed + 37f, time * gutterSpeed) * 2f - 1f;
        lantern.intensity = baseIntensity * (1f + slow * flicker + fast * gutter);
    }
}
