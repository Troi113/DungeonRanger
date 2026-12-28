using UnityEngine;

/// <summary>
/// Presentation only: shows or hides an enemy that joined the floor after its fog of war was set
/// up (a summoned creature) by asking the floor's fog whether its cell is in view, a few times a
/// second. Enemies present when the floor was built are handled by the fog itself.
/// </summary>
[RequireComponent(typeof(PrototypeEnemy))]
public sealed class PrototypeFogVisibility : MonoBehaviour
{
    [SerializeField] private float interval = 0.1f;

    private PrototypeEnemy enemy;
    private PrototypeFogOfWar fog;
    private float next;

    private void Awake()
    {
        enemy = GetComponent<PrototypeEnemy>();
        fog = GetComponentInParent<PrototypeFogOfWar>();
    }

    private void Update()
    {
        if (fog == null || !enemy.IsAlive || Time.time < next) return;
        next = Time.time + interval;
        enemy.SetVisible(fog.IsCellVisible(PrototypeLevelGenerator.WorldToGrid(transform.position)));
    }
}
