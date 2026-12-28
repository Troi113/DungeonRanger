using UnityEngine;

/// <summary>
/// Presentation only: the dark dungeon mood. Dims the sun-like directional light and the
/// ambient light so rooms read as dark stone, and hangs a warm lantern light on the ranger so
/// the area around them (inside the fog of war's view) stays readable. Torches, stairs beacons,
/// drop glows and fire stand out against the dark.
/// </summary>
public sealed class PrototypeDungeonLighting : MonoBehaviour
{
    // Cool, green-grey and dim: a damp, forgotten sewer.
    [SerializeField] private float directionalIntensity = 0.27f;
    [SerializeField] private Color directionalColor = new(0.55f, 0.72f, 0.78f);
    [SerializeField] private Color ambientSky = new(0.05f, 0.065f, 0.07f);
    [SerializeField] private Color ambientEquator = new(0.032f, 0.042f, 0.045f);
    [SerializeField] private Color ambientGround = new(0.015f, 0.018f, 0.018f);
    [SerializeField] private Color lanternColor = new(1f, 0.84f, 0.62f);
    [SerializeField] private float lanternIntensity = 1.8f;
    [SerializeField] private float lanternRange = 18f;
    [SerializeField] private float lanternHeight = 3f;

    public void Apply(Transform player)
    {
        Light sun = null;
        foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (light.type != LightType.Directional) continue;
            sun = light;
            break;
        }
        if (sun != null)
        {
            sun.intensity = directionalIntensity;
            sun.color = directionalColor;
            // Pin it as URP's main light; otherwise a brighter directional light (the inventory's
            // icon stage lights) can take over the whole dungeon's lighting.
            RenderSettings.sun = sun;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor = ambientGround;

        if (player == null) return;
        var lantern = new GameObject("Hero_Lantern").AddComponent<Light>();
        lantern.transform.SetParent(player, false);
        lantern.transform.localPosition = Vector3.up * lanternHeight;
        lantern.type = LightType.Point;
        lantern.color = lanternColor;
        lantern.intensity = lanternIntensity;
        lantern.range = lanternRange;
        lantern.shadows = LightShadows.None;
        lantern.gameObject.AddComponent<PrototypeLanternFlicker>();
        PrototypeDungeonMist.Create(player);
    }
}
