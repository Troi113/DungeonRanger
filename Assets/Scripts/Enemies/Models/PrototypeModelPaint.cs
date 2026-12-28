using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation helper for primitive-built mob models. Enemy tints (sleep, hit flash) write
/// _BaseColor through property blocks, which would wipe a plain coloured material, so each colour
/// lives in a 1x1 texture with a white base colour instead. Materials are cached per colour.
/// </summary>
public static class PrototypeModelPaint
{
    private static readonly Dictionary<(Color, Color), Material> Cache = new();

    public static Material Get(Color color, float smoothness = 0.15f) => Get(color, Color.black, smoothness);

    public static Material Get(Color color, Color emission, float smoothness = 0.15f)
    {
        if (Cache.TryGetValue((color, emission), out var material) && material != null) return material;
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Paint", wrapMode = TextureWrapMode.Clamp };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        material = PrototypeBootstrap.CreateMaterial("Mob Paint", Color.white);
        material.SetTexture("_BaseMap", texture);
        material.mainTexture = texture;
        material.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        Cache[(color, emission)] = material;
        return material;
    }

    /// <summary>A collider-free primitive under `parent` with the given paint.</summary>
    public static Transform Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material,
        Quaternion? rotation = null)
    {
        var part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation ?? Quaternion.identity;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var collider = part.GetComponent<Collider>();
        if (Application.isPlaying) Object.Destroy(collider);
        else Object.DestroyImmediate(collider);
        return part.transform;
    }
}
