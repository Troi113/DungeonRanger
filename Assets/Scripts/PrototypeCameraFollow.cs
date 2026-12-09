using UnityEngine;

/// <summary>
/// Simple fixed-angle camera for the movement test.
/// </summary>
public sealed class PrototypeCameraFollow : MonoBehaviour
{
    public Transform Target { get; set; }
    public Vector3 Offset { get; set; } = new(0f, 9f, -8f);

    /// <summary>Cutscene framing (boss intro): blend 0 follows the target, 1 sits at FocusPosition looking at FocusLook.</summary>
    public static float FocusBlend { get; set; }
    public static Vector3 FocusPosition { get; set; }
    public static Vector3 FocusLook { get; set; }

    private static float shakeStrength;
    private static float shakeUntil;
    private static float shakeLength = 0.1f;

    /// <summary>Shakes the camera; stronger shakes override weaker ones. Uses unscaled time. Off when Settings say so.</summary>
    public static void AddShake(float strength, float seconds)
    {
        if (!PrototypeSettings.ScreenShake) return;
        var remaining = Mathf.Max(0f, shakeUntil - Time.unscaledTime);
        if (strength < shakeStrength && remaining > 0f) return;
        shakeStrength = strength;
        shakeLength = Mathf.Max(0.01f, seconds);
        shakeUntil = Time.unscaledTime + seconds;
    }

    private void LateUpdate()
    {
        if (Target == null)
        {
            return;
        }

        var position = Target.position + Offset;
        var look = Target.position + Vector3.up * 0.5f;
        if (FocusBlend > 0f)
        {
            position = Vector3.Lerp(position, FocusPosition, FocusBlend);
            look = Vector3.Lerp(look, FocusLook, FocusBlend);
        }
        transform.position = position;
        transform.LookAt(look);

        var remaining = shakeUntil - Time.unscaledTime;
        if (remaining <= 0f) return;
        var strength = shakeStrength * (remaining / shakeLength);
        var time = Time.unscaledTime * 60f;
        transform.position += transform.right * (Mathf.PerlinNoise(time, 0.3f) - 0.5f) * 2f * strength
                            + transform.up * (Mathf.PerlinNoise(0.7f, time) - 0.5f) * 2f * strength;
    }
}
