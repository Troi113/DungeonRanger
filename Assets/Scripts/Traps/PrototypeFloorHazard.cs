using UnityEngine;

/// <summary>
/// Something a creature leaves on the floor for a while (a web, one of Tengu's darts): catches the
/// first hero who steps in it, then it is gone. Not part of the generated floor, so not saved.
/// </summary>
public abstract class PrototypeFloorHazard : MonoBehaviour
{
    [SerializeField] private float lifetime = 18f;
    [SerializeField, Range(0.2f, 1f)] private float widthInTiles = 0.6f;

    protected abstract void BuildLook(Transform root);
    protected abstract void Catch(PrototypePlayerStats hero, PrototypeStatusEffects statuses);
    protected virtual void WhileLying() { }

    protected static T Place<T>(Transform floor, Vector2Int cell, string label) where T : PrototypeFloorHazard
    {
        var thing = new GameObject(label);
        thing.transform.SetParent(floor, false);
        thing.transform.position = PrototypeLevelGenerator.GridToWorld(cell, 0f);
        var hazard = thing.AddComponent<T>();
        var width = PrototypeLevelGenerator.TileSize * hazard.widthInTiles;
        var area = thing.AddComponent<BoxCollider>();
        area.isTrigger = true;
        area.center = Vector3.up;
        area.size = new Vector3(width, 2f, width);
        hazard.BuildLook(thing.transform);
        return hazard;
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) { Destroy(gameObject); return; }
        WhileLying();
    }

    private void OnTriggerEnter(Collider other)
    {
        var hero = other.GetComponentInParent<PrototypePlayerStats>();
        if (hero == null || hero.IsDead) return;
        Catch(hero, hero.GetComponent<PrototypeStatusEffects>());
        Destroy(gameObject);
    }
}
