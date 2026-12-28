using UnityEngine;

/// <summary>Presentation only: the Mage's arcane bolt, the Rogue's throwing knife and the Warrior's slam ring.</summary>
public static class PrototypeClassMissiles
{
    private static readonly Color Arcane = new(0.68f, 0.45f, 1f);
    private static readonly Color Dust = new(1f, 0.7f, 0.35f);

    // Both are built under `shot`, whose +Z is the flight direction.

    public static void BuildArcaneBolt(Transform shot)
    {
        PrototypeModelPaint.Part(shot, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.42f, 0.42f, 0.75f), PrototypeModelPaint.Get(Arcane, Arcane * 2f, 0.5f));
        var light = shot.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Arcane;
        light.intensity = 1.8f;
        light.range = 5f;
        light.shadows = LightShadows.None;
    }

    public static void BuildKnife(Transform shot)
    {
        var spin = new GameObject("Spin").transform;
        spin.SetParent(shot, false);
        PrototypeItemVisuals.Create("knife", spin, 1.1f, true);
        spin.gameObject.AddComponent<Spinner>();
    }

    /// <summary>A flat ring that races out to the slam's edge.</summary>
    public static void SlamRing(Vector3 center, float radius)
    {
        var ring = new GameObject("Slam_Ring").AddComponent<Ring>();
        ring.transform.position = new Vector3(center.x, 0.12f, center.z);
        ring.Radius = radius;
        for (var i = 0; i < 18; i++)
            PrototypeModelPaint.Part(ring.transform, PrimitiveType.Cube, Quaternion.Euler(0f, i * 20f, 0f) * Vector3.forward, new Vector3(0.24f, 0.06f, 0.05f),
                PrototypeModelPaint.Get(Dust, Dust * 1.4f, 0.3f), Quaternion.Euler(0f, i * 20f, 0f));
        PrototypeGameFeel.Sparks(center, Dust, 24);
    }

    private sealed class Spinner : MonoBehaviour
    {
        private void Update() => transform.Rotate(1100f * Time.deltaTime, 0f, 0f, Space.Self);
    }

    private sealed class Ring : MonoBehaviour
    {
        private const float Seconds = 0.25f;
        public float Radius;
        private float age;

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Seconds) { Destroy(gameObject); return; }
            var size = Radius * Mathf.Sqrt(age / Seconds);
            transform.localScale = new Vector3(size, 1f, size);
        }
    }
}
