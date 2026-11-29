using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A magic sheep from the Wand of Flock (after Pixel Dungeon's WandOfFlock.Sheep; original
/// code and look). It cannot be hurt, blocks its cell (enemies path around it and the ranger
/// cannot walk through it), and fades away with a puff of wool after its lifespan. Space next to
/// it gets a "Baa!".
/// </summary>
public sealed class PrototypeSheep : PrototypeInteractable
{
    private static readonly string[] Quotes = { "Baa!", "Baa?", "Baa.", "Baa..." };
    private static readonly HashSet<Vector2Int> Occupied = new();
    private static Material wool;
    private static Material face;

    private Vector2Int cell;
    private float fadeAt;

    /// <summary>True if a sheep stands on the cell (enemies treat it as blocked).</summary>
    public static bool IsOccupied(Vector2Int gridCell) => Occupied.Count > 0 && Occupied.Contains(gridCell);

    public override bool RequiresFacing => false;
    public override string InteractionPrompt => "Space: Pet the sheep";

    public static void Spawn(Transform parent, Vector2Int gridCell, float lifespan)
    {
        if (Occupied.Contains(gridCell)) return;
        var root = new GameObject("Magic_Sheep");
        root.transform.SetParent(parent, false);
        root.transform.position = PrototypeLevelGenerator.GridToWorld(gridCell, 0f);
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        var body = root.AddComponent<BoxCollider>();
        body.center = new Vector3(0f, 1f, 0f);
        body.size = new Vector3(2.2f, 2f, 2.6f);
        var sheep = root.AddComponent<PrototypeSheep>();
        sheep.cell = gridCell;
        sheep.fadeAt = Time.time + lifespan;
        Occupied.Add(gridCell);
        BuildLook(root.transform);
        PrototypeGameFeel.Sparks(root.transform.position + Vector3.up, Color.white, 10);
    }

    public override void Interact(PrototypePlayerMovement player) =>
        PrototypeFloatingText.Say(transform.position + Vector3.up * 2.6f, Quotes[Random.Range(0, Quotes.Length)], Color.white);

    private void Update()
    {
        if (Time.time < fadeAt) return;
        PrototypeGameFeel.Sparks(transform.position + Vector3.up, Color.white, 14);
        Destroy(gameObject);
    }

    private void OnEnable()
    {
        // Back on its floor (after leaving it): the cell is blocked again.
        if (fadeAt > 0f) Occupied.Add(cell);
    }

    private void OnDisable() => Occupied.Remove(cell);

    /// <summary>A fluffy ball of wool spheres, a dark face with ears, and four stubby legs.</summary>
    private static void BuildLook(Transform root)
    {
        wool ??= PrototypeBootstrap.CreateMaterial("Sheep Wool", new Color(0.95f, 0.94f, 0.9f));
        face ??= PrototypeBootstrap.CreateMaterial("Sheep Face", new Color(0.16f, 0.13f, 0.12f));
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), new Vector3(1.8f, 1.4f, 2.2f), wool);
        foreach (var puff in new[] { new Vector3(0.5f, 1.8f, 0.4f), new Vector3(-0.5f, 1.75f, -0.3f), new Vector3(0f, 1.85f, -0.7f), new Vector3(0.1f, 1.8f, 0.8f) })
            Part(root, PrimitiveType.Sphere, puff, Vector3.one * 0.8f, wool);
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.45f, 1.25f), new Vector3(0.7f, 0.75f, 0.8f), face);
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.8f, 1.15f), new Vector3(0.6f, 0.4f, 0.5f), wool);
        foreach (var side in new[] { -1f, 1f })
        {
            Part(root, PrimitiveType.Sphere, new Vector3(side * 0.42f, 1.55f, 1.15f), new Vector3(0.35f, 0.12f, 0.2f), face);
            foreach (var z in new[] { -0.6f, 0.6f })
                Part(root, PrimitiveType.Cylinder, new Vector3(side * 0.5f, 0.3f, z), new Vector3(0.22f, 0.3f, 0.22f), face);
        }
    }

    private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(part.GetComponent<Collider>());
    }
}
