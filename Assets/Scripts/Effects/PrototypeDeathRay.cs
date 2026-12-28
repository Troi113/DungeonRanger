using UnityEngine;

/// <summary>Presentation only: the Evil Eye's stare. A thin line that shows where it will burn, then the beam itself.</summary>
public sealed class PrototypeDeathRay : MonoBehaviour
{
    [SerializeField] private float beamWidth = 1.1f;
    [SerializeField] private float aimWidth = 0.12f;
    [SerializeField] private float beamSeconds = 0.35f;

    private LineRenderer line;
    private Color color;
    private float width;
    private float seconds;
    private float age;
    private bool fades;

    public static void Aim(Transform floor, Vector3 from, Vector3 to, Color color, float seconds)
    {
        var ray = Create(floor, from, to, color);
        ray.width = ray.aimWidth;
        ray.seconds = seconds;
        ray.Draw();
    }

    public static void Fire(Transform floor, Vector3 from, Vector3 to, Color color)
    {
        var ray = Create(floor, from, to, color);
        ray.width = ray.beamWidth;
        ray.seconds = ray.beamSeconds;
        ray.fades = true;
        var light = ray.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 12f;
        light.intensity = 3f;
        ray.Draw();
        PrototypeGameFeel.Sparks(to, color, 20);
    }

    private static PrototypeDeathRay Create(Transform floor, Vector3 from, Vector3 to, Color color)
    {
        var ray = new GameObject("Death_Ray").AddComponent<PrototypeDeathRay>();
        ray.transform.SetParent(floor, false);
        ray.transform.position = (from + to) * 0.5f;
        ray.color = color;
        ray.line = ray.gameObject.AddComponent<LineRenderer>();
        ray.line.sharedMaterial = PrototypeWandBolt.Additive("death ray", Color.white);
        ray.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ray.line.numCapVertices = 6;
        ray.line.positionCount = 2;
        ray.line.SetPosition(0, from);
        ray.line.SetPosition(1, to);
        return ray;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds) Destroy(gameObject);
        else Draw();
    }

    private void Draw()
    {
        var progress = seconds > 0f ? age / seconds : 1f;
        line.widthMultiplier = fades ? width * (1f - progress) : width * (0.4f + progress);
        var tint = color;
        tint.a = fades ? 1f - progress * 0.5f : 0.35f + 0.5f * progress;
        line.startColor = line.endColor = tint;
    }
}
