using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: a few props along the room walls that give each region below the sewers its
/// own look: barred cages, crystals and boulders, columns and banners, or burning braziers. Seeded,
/// without colliders, and set close to the walls so they never look walkable.
/// </summary>
public static class PrototypeRegionDecor
{
    private const float PropChance = 0.16f;
    private const float WallInset = 1.45f;
    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    public static void Create(Transform floorRoot, PrototypeLevelGenerator.Layout layout, int seed, PrototypeRegions.Decor decor)
    {
        if (decor == PrototypeRegions.Decor.Sewer) return;
        var root = new GameObject("Region_Decor").transform;
        root.SetParent(floorRoot, false);
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        var keepClear = new HashSet<Vector2Int>();
        foreach (var stand in new[] { layout.PlayerSpawn, layout.ExitSpawn })
        {
            var cell = PrototypeLevelGenerator.WorldToGrid(stand);
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++) keepClear.Add(cell + new Vector2Int(dx, dy));
        }
        foreach (var door in floorRoot.GetComponentsInChildren<PrototypeDoor>(true)) { keepClear.Add(door.Cell); keepClear.Add(door.Cell + door.Direction); }

        var random = new System.Random(seed + 7272);
        foreach (var room in layout.RoomBounds)
        {
            if (layout.HasShop && room.Equals(layout.ShopRoom)) continue;
            for (var x = room.xMin; x < room.xMax; x++)
            for (var y = room.yMin; y < room.yMax; y++)
            {
                var cell = new Vector2Int(x, y);
                foreach (var direction in Directions)
                {
                    if (walkable.Contains(cell + direction)) continue;
                    var roll = random.NextDouble();
                    if (roll >= PropChance || keepClear.Contains(cell)) break;
                    var outward = new Vector3(direction.x, 0f, direction.y);
                    var prop = new GameObject($"Prop_{decor}").transform;
                    prop.SetParent(root, false);
                    prop.position = PrototypeLevelGenerator.GridToWorld(cell, 0f) + outward * WallInset;
                    // Local +Z faces into the room.
                    prop.rotation = Quaternion.LookRotation(-outward);
                    Build(prop, decor, random);
                    break;
                }
            }
        }
    }

    private static void Build(Transform prop, PrototypeRegions.Decor decor, System.Random random)
    {
        var variant = random.Next(3);
        switch (decor)
        {
            case PrototypeRegions.Decor.Prison:
                if (variant == 0) Chains(prop, random);
                else Cage(prop);
                break;
            case PrototypeRegions.Decor.Cave:
                if (variant == 0) Crystals(prop, random);
                else Boulders(prop, random);
                break;
            case PrototypeRegions.Decor.City:
                if (variant == 0) Banner(prop);
                else Column(prop, variant == 2);
                break;
            case PrototypeRegions.Decor.Hall:
                if (variant == 0) Brazier(prop);
                else Spikes(prop, random);
                break;
        }
    }

    private static void Cage(Transform prop)
    {
        var iron = PrototypeModelPaint.Get(new Color(0.2f, 0.22f, 0.27f), 0.45f);
        for (var i = 0; i < 7; i++)
            PrototypeModelPaint.Part(prop, PrimitiveType.Cylinder, new Vector3(-1.5f + i * 0.5f, 1.15f, 0.2f), new Vector3(0.11f, 1.15f, 0.11f), iron);
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 2.25f, 0.2f), new Vector3(3.3f, 0.16f, 0.18f), iron);
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.2f), new Vector3(3.3f, 0.12f, 0.16f), iron);
        // Old straw behind the bars.
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0.3f, 0.08f, -0.15f), new Vector3(2.4f, 0.12f, 0.5f), PrototypeModelPaint.Get(new Color(0.55f, 0.45f, 0.24f)));
    }

    private static void Chains(Transform prop, System.Random random)
    {
        var iron = PrototypeModelPaint.Get(new Color(0.32f, 0.33f, 0.38f), 0.5f);
        for (var c = -1; c <= 1; c += 2)
        {
            var links = 4 + random.Next(3);
            for (var i = 0; i < links; i++)
                PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(c * 0.6f, 2.2f - i * 0.26f, -0.1f), new Vector3(0.16f, 0.24f, 0.07f), iron, Quaternion.Euler(0f, i * 90f, 0f));
        }
    }

    private static void Boulders(Transform prop, System.Random random)
    {
        var stone = PrototypeModelPaint.Get(new Color(0.36f, 0.29f, 0.24f));
        for (var i = 0; i < 3; i++)
        {
            var size = 0.6f + (float)random.NextDouble() * 0.7f;
            PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(-0.9f + i * 0.85f, size * 0.35f, (float)random.NextDouble() * 0.3f), Vector3.one * size, stone,
                Quaternion.Euler(random.Next(40), random.Next(90), random.Next(40)));
        }
    }

    private static void Crystals(Transform prop, System.Random random)
    {
        var color = random.Next(2) == 0 ? new Color(0.3f, 0.75f, 1f) : new Color(0.75f, 0.4f, 1f);
        var glow = PrototypeModelPaint.Get(color, color * 1.2f, 0.7f);
        for (var i = 0; i < 5; i++)
            PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(-0.7f + i * 0.35f, 0.5f, 0f), new Vector3(0.26f, 0.8f + (float)random.NextDouble() * 1.1f, 0.26f), glow,
                Quaternion.Euler(random.Next(-14, 15), 45f, (i - 2) * -13f));
        AddLight(prop, new Vector3(0f, 1f, 0.7f), color, 1.6f, 6f);
    }

    private static void Column(Transform prop, bool broken)
    {
        var stone = PrototypeModelPaint.Get(new Color(0.66f, 0.6f, 0.46f), 0.25f);
        var height = broken ? 1.1f : 2.7f;
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(1.15f, 0.28f, 1.15f), stone);
        PrototypeModelPaint.Part(prop, PrimitiveType.Cylinder, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.8f, height * 0.5f, 0.8f), stone);
        if (broken) PrototypeModelPaint.Part(prop, PrimitiveType.Cylinder, new Vector3(1.1f, 0.36f, 0.35f), new Vector3(0.75f, 0.55f, 0.75f), stone, Quaternion.Euler(0f, 25f, 90f));
        else PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, height, 0f), new Vector3(1.15f, 0.28f, 1.15f), stone);
    }

    private static void Banner(Transform prop)
    {
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 2.35f, -0.1f), new Vector3(1.6f, 0.1f, 0.12f), PrototypeModelPaint.Get(new Color(0.8f, 0.6f, 0.25f), 0.5f));
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 1.45f, -0.1f), new Vector3(1.3f, 1.75f, 0.05f), PrototypeModelPaint.Get(new Color(0.42f, 0.09f, 0.12f)));
        PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(0f, 1.6f, -0.06f), new Vector3(0.5f, 0.5f, 0.05f), PrototypeModelPaint.Get(new Color(0.85f, 0.65f, 0.28f), 0.4f), Quaternion.Euler(0f, 0f, 45f));
    }

    private static void Spikes(Transform prop, System.Random random)
    {
        var rock = PrototypeModelPaint.Get(new Color(0.12f, 0.08f, 0.1f), 0.5f);
        for (var i = 0; i < 4; i++)
            PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3(-0.9f + i * 0.6f, 0.6f, 0f), new Vector3(0.4f, 1.2f + (float)random.NextDouble() * 1.2f, 0.4f), rock,
                Quaternion.Euler(random.Next(-12, 13), 45f, random.Next(-14, 15)));
    }

    private static void Brazier(Transform prop)
    {
        var iron = PrototypeModelPaint.Get(new Color(0.16f, 0.14f, 0.16f), 0.4f);
        var fire = new Color(1f, 0.36f, 0.08f);
        PrototypeModelPaint.Part(prop, PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), new Vector3(0.25f, 0.55f, 0.25f), iron);
        PrototypeModelPaint.Part(prop, PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 0f), new Vector3(1.05f, 0.16f, 1.05f), iron);
        for (var i = 0; i < 3; i++)
            PrototypeModelPaint.Part(prop, PrimitiveType.Cube, new Vector3((i - 1) * 0.24f, 1.5f, 0f), new Vector3(0.3f, 0.6f, 0.3f), PrototypeModelPaint.Get(fire, fire * 1.8f, 0.4f), Quaternion.Euler(8f * i, 45f, (i - 1) * -14f));
        AddLight(prop, new Vector3(0f, 1.9f, 0.5f), fire, 2.2f, 8f);
    }

    private static void AddLight(Transform prop, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject("Prop_Light").AddComponent<Light>();
        light.transform.SetParent(prop, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }
}
