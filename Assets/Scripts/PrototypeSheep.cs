using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A magic sheep from the Wand of Flock (after Pixel Dungeon's WandOfFlock.Sheep; original
/// code and look). It cannot be hurt, blocks its cell (enemies path around it, and its body
/// nearly fills the cell, so the ranger cannot squeeze past it in a corridor), and fades away
/// with a puff of wool after its lifespan. Space next to it gets a "Baa!".
/// Looks: a big, woolly body built from clumps of fluffy cubes in two wool shades, a dark face
/// with a snout, droopy ears, eyes and a woolly cap, four dark legs and a little tail.
/// </summary>
public sealed class PrototypeSheep : PrototypeInteractable
{
    private static readonly string[] Quotes = { "Baa!", "Baa?", "Baa.", "Baa..." };
    private static readonly HashSet<Vector2Int> Occupied = new();
    // Fills most of a 4-unit cell: a corridor is 3.75 wide between its walls.
    private static readonly Vector3 BodySize = new(3.6f, 2.6f, 3.6f);
    private static Material wool;
    private static Material woolShade;
    private static Material face;
    private static Material eyeWhite;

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
        // Turned a quarter at a time, so the square body always lines up with the walls.
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 4) * 90f, 0f);
        var body = root.AddComponent<BoxCollider>();
        body.center = new Vector3(0f, BodySize.y * 0.5f, 0f);
        body.size = BodySize;
        var sheep = root.AddComponent<PrototypeSheep>();
        sheep.cell = gridCell;
        sheep.fadeAt = Time.time + lifespan;
        Occupied.Add(gridCell);
        BuildLook(root.transform);
        PrototypeGameFeel.Sparks(root.transform.position + Vector3.up, Color.white, 10);
    }

    public override void Interact(PrototypePlayerMovement player) =>
        PrototypeFloatingText.Say(transform.position + Vector3.up * 3.2f, Quotes[Random.Range(0, Quotes.Length)], Color.white);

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

    /// <summary>A woolly body of fluffy cubes, a dark face with snout, ears and eyes, four legs and a tail (facing +Z).</summary>
    private static void BuildLook(Transform root)
    {
        if (wool == null) wool = PrototypeBootstrap.CreateMaterial("Sheep Wool", new Color(0.96f, 0.95f, 0.9f));
        if (woolShade == null) woolShade = PrototypeBootstrap.CreateMaterial("Sheep Wool Shade", new Color(0.86f, 0.83f, 0.76f));
        if (face == null) face = PrototypeBootstrap.CreateMaterial("Sheep Face", new Color(0.15f, 0.12f, 0.11f));
        if (eyeWhite == null) eyeWhite = PrototypeBootstrap.CreateMaterial("Sheep Eye", new Color(0.95f, 0.95f, 0.92f));

        // Legs first, so the fleece sits on them.
        foreach (var x in new[] { -0.8f, 0.8f })
        foreach (var z in new[] { -0.95f, 0.95f })
            Part(root, PrimitiveType.Cube, new Vector3(x, 0.4f, z), new Vector3(0.38f, 0.8f, 0.38f), face);

        // Fleece: a solid core and clumps of tilted cubes all over it, like curly wool.
        Part(root, PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(2.5f, 1.4f, 2.9f), wool);
        var random = new System.Random(7);
        for (var i = 0; i < 26; i++)
        {
            // A point on the surface of the body's ellipsoid, a bit more on top than below.
            var theta = (float)random.NextDouble() * Mathf.PI * 2f;
            var height = Mathf.Lerp(-0.5f, 1f, (float)random.NextDouble());
            var ring = Mathf.Sqrt(1f - height * height);
            var position = new Vector3(Mathf.Cos(theta) * ring * 1.35f, 1.5f + height * 0.85f, Mathf.Sin(theta) * ring * 1.55f);
            var size = Mathf.Lerp(0.65f, 1.05f, (float)random.NextDouble());
            var clump = Part(root, PrimitiveType.Cube, position, Vector3.one * size, i % 3 == 0 ? woolShade : wool);
            clump.localRotation = Quaternion.Euler(random.Next(-25, 25), random.Next(0, 90), random.Next(-25, 25));
        }

        // Head: a dark face with a snout, a woolly cap, droopy ears and eyes.
        var head = new GameObject("Head").transform;
        head.SetParent(root, false);
        head.localPosition = new Vector3(0f, 1.7f, 1.75f);
        Part(head, PrimitiveType.Cube, Vector3.zero, new Vector3(0.85f, 0.9f, 0.9f), face);
        Part(head, PrimitiveType.Cube, new Vector3(0f, -0.2f, 0.5f), new Vector3(0.6f, 0.5f, 0.4f), face);
        foreach (var cap in new[] { new Vector3(0f, 0.5f, -0.05f), new Vector3(0.25f, 0.45f, 0.15f), new Vector3(-0.25f, 0.47f, 0.1f) })
            Part(head, PrimitiveType.Cube, cap, Vector3.one * 0.45f, wool).localRotation = Quaternion.Euler(0f, 30f, 15f);
        foreach (var side in new[] { -1f, 1f })
        {
            var ear = Part(head, PrimitiveType.Cube, new Vector3(side * 0.58f, 0.15f, -0.05f), new Vector3(0.45f, 0.14f, 0.28f), face);
            ear.localRotation = Quaternion.Euler(0f, 0f, side * -30f);
            Part(head, PrimitiveType.Cube, new Vector3(side * 0.24f, 0.12f, 0.43f), new Vector3(0.2f, 0.2f, 0.06f), eyeWhite);
            Part(head, PrimitiveType.Cube, new Vector3(side * 0.24f, 0.1f, 0.47f), new Vector3(0.1f, 0.12f, 0.04f), face);
        }

        // A little tuft of a tail.
        Part(root, PrimitiveType.Cube, new Vector3(0f, 1.9f, -1.75f), Vector3.one * 0.45f, woolShade).localRotation = Quaternion.Euler(20f, 45f, 0f);
    }

    private static Transform Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }
}
