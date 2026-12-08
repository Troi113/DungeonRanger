using UnityEngine;

/// <summary>Marks an enemy brought by a summoning trap (not part of the generated floor), so saves can recreate it.</summary>
public sealed class PrototypeSummoned : MonoBehaviour
{
    public string MobId;
}
