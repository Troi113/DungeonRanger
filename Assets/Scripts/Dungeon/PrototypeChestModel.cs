using System.Collections;
using UnityEngine;

/// <summary>
/// Presentation only: the KayKit Dungeon Pack chest (CC0, Kay Lousberg; Resources/KayKit/
/// Dungeon/chest) placed over the chest's placeholder cube, fitted to its footprint and facing
/// the same way. Opening swings the lid back on its rear hinge; a restored open chest starts
/// with the lid already open. Returns null when the model is missing, so the cube stays.
/// </summary>
public sealed class PrototypeChestModel : MonoBehaviour
{
    private const string Path = "KayKit/Dungeon/chest";
    private const string TexturePath = "KayKit/Dungeon/dungeon_texture";

    [SerializeField] private float openAngle = 110f;
    [SerializeField] private float openSeconds = 0.6f;

    private Transform lid;
    private Vector3 hinge;      // in the chest root's local space
    private Vector3 hingeAxis;  // local
    private Quaternion lidRotation;
    private Vector3 lidPosition;

    /// <summary>Builds the model under `chest`, sized to the cube's width, and hides the cube.</summary>
    public static PrototypeChestModel Build(Transform chest, Renderer placeholder) => Build(chest, placeholder, Color.white);

    /// <summary>Same, with the texture tinted (gold chests).</summary>
    public static PrototypeChestModel Build(Transform chest, Renderer placeholder, Color tint)
    {
        var prefab = PrototypeKayKit.Prefab(Path);
        if (prefab == null) return null;
        var material = PrototypeKayKit.TextureMaterial(TexturePath, tint);
        var model = PrototypeKayKit.Spawn(prefab, chest, material).transform;
        model.name = "Chest_Model";
        var bounds = PrototypeKayKit.LocalBounds(Path, prefab);
        var width = placeholder != null ? placeholder.bounds.size.x : 1.8f;
        var scale = bounds.size.x > 0.001f ? width / bounds.size.x : 1f;
        model.localScale = Vector3.one * scale;
        model.localRotation = Quaternion.identity;
        model.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
        if (placeholder != null) placeholder.enabled = false;

        var result = model.gameObject.AddComponent<PrototypeChestModel>();
        foreach (var child in model.GetComponentsInChildren<Transform>(true))
            if (child.name.ToLowerInvariant().Contains("lid")) { result.lid = child; break; }
        if (result.lid != null)
        {
            // Hinge along the lid's back top edge (the back is away from the chest's front, -Z).
            var lidRenderer = result.lid.GetComponent<Renderer>();
            var world = lidRenderer != null ? lidRenderer.bounds : new Bounds(result.lid.position, Vector3.zero);
            result.hinge = chest.InverseTransformPoint(world.center - chest.forward * world.extents.z + Vector3.up * world.extents.y * 0.5f);
            result.hingeAxis = Vector3.right;
            result.lidRotation = result.lid.localRotation;
            result.lidPosition = result.lid.localPosition;
        }
        return result;
    }

    public void Open(bool instant)
    {
        if (lid == null) return;
        if (instant) SetOpen(1f);
        else StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        for (var t = 0f; t < openSeconds; t += Time.deltaTime)
        {
            // Eased out with a small overshoot settle.
            var s = t / openSeconds;
            SetOpen(1f - Mathf.Pow(1f - s, 3f) + Mathf.Sin(s * Mathf.PI) * 0.06f);
            yield return null;
        }
        SetOpen(1f);
    }

    /// <summary>The lid (null when the model has none).</summary>
    public Transform Lid => lid;

    /// <summary>Poses the lid: 0 shut, 1 fully open (the mimic's chomp drives this).</summary>
    public void SetOpen(float amount)
    {
        if (lid == null) return;
        lid.localRotation = lidRotation;
        lid.localPosition = lidPosition;
        var chest = transform.parent;
        var pivot = chest.TransformPoint(hinge);
        var axis = chest.TransformDirection(hingeAxis);
        // Positive rotation about +X lifts the front edge up and back.
        lid.RotateAround(pivot, axis, -openAngle * amount);
    }
}
