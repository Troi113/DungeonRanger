using UnityEngine;

/// <summary>The one place that knows which colliders stop movement, shots and sight.</summary>
public static class PrototypeSolids
{
    /// <summary>A wall or a closed door.</summary>
    public static bool IsWall(Collider collider) => collider.name.StartsWith("Wall_") || collider.name == "Door_Panel";

    /// <summary>True when a wall or closed door lies within `distance` along `direction` (normalized).</summary>
    public static bool Blocks(Vector3 from, Vector3 direction, float distance)
    {
        foreach (var hit in Physics.RaycastAll(from, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (IsWall(hit.collider)) return true;
        return false;
    }
}
