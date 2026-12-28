using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: the remains of those who came down into the sewers and never got out.
/// Skeletons slumped against walls or sprawled on the floor, bone piles and lone skulls, some
/// with a rusted sword, a dented helmet or a rotting sack beside them. Built from primitive
/// meshes, placed with a seeded random on room cells along the walls, and merged into one mesh
/// per material per floor (no colliders). Original work (generated in code).
/// </summary>
public static class PrototypeDungeonRemains
{
    private const float FloorChance = 1f;
    private const int MinRemains = 3;
    private const int MaxRemains = 6;
    private const float WallFace = 0.32f;
    private const float Limb = 0.17f;
    // Remains are modelled at a large human size and shrunk to match the ranger's proportions.
    private const float BodyScale = 0.6f;

    private enum Pose { Seated, Sprawled, Pile, Skull }

    private static Mesh capsule, sphere, cube;
    private static Material boneMaterial, darkMaterial, rustMaterial, clothMaterial;

    private static readonly List<CombineInstance> Bones = new();
    private static readonly List<CombineInstance> Dark = new();
    private static readonly List<CombineInstance> Rust = new();
    private static readonly List<CombineInstance> Cloth = new();
    private static Matrix4x4 frame;

    /// <summary>Places the remains and returns spots where old blood should pool.</summary>
    public static List<Vector3> Create(Transform floorRoot, PrototypeLevelGenerator.Layout layout, int seed)
    {
        var blood = new List<Vector3>();
        var random = new System.Random(seed + 7373);
        if (random.NextDouble() > FloorChance || !LoadMeshes()) return blood;
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        var avoid = new HashSet<Vector2Int>
        {
            PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn),
            PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn)
        };
        // Keep items, traps, chests and doors clear (a one-off scan while the floor is built).
        foreach (var item in floorRoot.GetComponentsInChildren<PrototypeItemPickup>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(item.transform.position));
        foreach (var trap in floorRoot.GetComponentsInChildren<PrototypeTrap>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(trap.transform.position));
        foreach (var thing in floorRoot.GetComponentsInChildren<PrototypeInteractable>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(thing.transform.position));
        foreach (var door in floorRoot.GetComponentsInChildren<PrototypeDoor>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(door.transform.position));

        // Room cells that touch a wall, in a seeded shuffle.
        var candidates = new List<(Vector2Int cell, Vector2Int wall)>();
        foreach (var room in layout.RoomBounds)
            for (var x = room.xMin; x < room.xMax; x++)
            for (var y = room.yMin; y < room.yMax; y++)
            {
                var cell = new Vector2Int(x, y);
                if (!walkable.Contains(cell) || avoid.Contains(cell)) continue;
                foreach (var direction in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up })
                    if (!walkable.Contains(cell + direction)) { candidates.Add((cell, direction)); break; }
            }
        for (var i = candidates.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        Bones.Clear(); Dark.Clear(); Rust.Clear(); Cloth.Clear();
        var used = new HashSet<Vector2Int>();
        var target = MinRemains + random.Next(MaxRemains - MinRemains + 1);
        var tile = PrototypeLevelGenerator.TileSize;
        foreach (var (cell, wall) in candidates)
        {
            if (used.Count >= target) break;
            if (used.Contains(cell) || used.Contains(cell + Vector2Int.right) || used.Contains(cell + Vector2Int.left)
                || used.Contains(cell + Vector2Int.up) || used.Contains(cell + Vector2Int.down)) continue;
            var center = PrototypeLevelGenerator.GridToWorld(cell, 0f);
            used.Add(cell);

            var toWall = new Vector3(wall.x, 0f, wall.y);
            var forward = -toWall; // facing into the room
            var wallPoint = center + toWall * (tile * 0.5f - WallFace);
            var jitter = ((float)random.NextDouble() - 0.5f) * 30f;
            var pose = (Pose)Pick(random, 0.35f, 0.3f, 0.2f);
            switch (pose)
            {
                case Pose.Seated:
                    SetFrame(wallPoint + (forward * 1f + Side(forward) * Lerp(random, -0.8f, 0.8f)) * BodyScale, forward, jitter * 0.5f);
                    Seated(random);
                    break;
                case Pose.Sprawled:
                    SetFrame(center + Offset(random, 0.4f) * BodyScale, forward, 90f + jitter + (random.Next(2) == 0 ? 180f : 0f));
                    Sprawled(random);
                    break;
                case Pose.Pile:
                    SetFrame(wallPoint + forward * (1.3f * BodyScale), forward, jitter * 3f);
                    Pile(random);
                    break;
                default:
                    SetFrame(center + Offset(random, 0.8f) * BodyScale, forward, jitter * 6f);
                    Skull(new Vector3(0f, 0.42f, 0f), Quaternion.Euler(-10f, (float)random.NextDouble() * 360f, 20f), 1f);
                    Bone(new Vector3(-0.9f, 0.1f, 0.5f), new Vector3(0.4f, 0.1f, 1.3f), Limb);
                    break;
            }
            if (pose != Pose.Skull) Props(random);
            if (pose != Pose.Pile && random.NextDouble() < 0.55) blood.Add(frame.MultiplyPoint3x4(new Vector3(0f, 0f, 0.4f)));
        }

        Build(floorRoot, "Remains_Bones", Bones, boneMaterial);
        Build(floorRoot, "Remains_Shadows", Dark, darkMaterial);
        Build(floorRoot, "Remains_Rust", Rust, rustMaterial);
        Build(floorRoot, "Remains_Cloth", Cloth, clothMaterial);
        return blood;
    }

    /// <summary>Slumped against the wall (behind, -Z): legs out, head lolling, a hand on the floor.</summary>
    private static void Seated(System.Random random)
    {
        var lean = Lerp(random, -0.25f, 0.25f);
        var pelvis = new Vector3(0f, 0.45f, 0f);
        var neck = new Vector3(lean, 2.5f, -0.75f);
        Pelvis(pelvis, Quaternion.Euler(-30f, 0f, 0f));
        Spine(pelvis, neck);
        Skull(neck + new Vector3(lean * 1.5f + 0.15f, 0.55f, 0.25f), Quaternion.Euler(25f, Lerp(random, -35f, 35f), Lerp(random, -30f, 30f)), 1f);
        // One knee up, one leg flat.
        var kneeUp = random.Next(2) == 0 ? 1f : -1f;
        Leg(new Vector3(0.35f * kneeUp, 0.45f, 0.1f), new Vector3(0.5f * kneeUp, 1.35f, 1.2f), new Vector3(0.55f * kneeUp, 0.15f, 2.2f));
        Leg(new Vector3(-0.35f * kneeUp, 0.4f, 0.1f), new Vector3(-0.55f * kneeUp, 0.2f, 1.4f), new Vector3(-0.75f * kneeUp, 0.15f, 2.6f));
        Arm(new Vector3(0.65f, 2.15f, -0.65f), new Vector3(0.95f, 1.1f, -0.35f), new Vector3(1.25f, 0.15f, 0.35f));
        Arm(new Vector3(-0.65f, 2.15f, -0.65f), new Vector3(-0.7f, 1.2f, 0.1f), new Vector3(0.1f, 0.85f, 0.6f)); // hand in the lap
    }

    /// <summary>Lying on its back along local X, limbs splayed.</summary>
    private static void Sprawled(System.Random random)
    {
        var pelvis = new Vector3(1f, 0.2f, 0f);
        var neck = new Vector3(-1.2f, 0.22f, 0f);
        Pelvis(pelvis, Quaternion.Euler(0f, 0f, 90f));
        Spine(pelvis, neck, true);
        Skull(new Vector3(-1.85f, 0.42f, Lerp(random, -0.2f, 0.2f)), Quaternion.Euler(0f, 0f, 80f) * Quaternion.Euler(0f, Lerp(random, -50f, 50f), 0f), 1f);
        Leg(pelvis + new Vector3(0.1f, 0f, 0.35f), new Vector3(2.1f, 0.12f, 0.8f), new Vector3(3.2f, 0.12f, 0.75f));
        Leg(pelvis + new Vector3(0.1f, 0f, -0.35f), new Vector3(2.1f, 0.12f, -0.5f + Lerp(random, -0.4f, 0.2f)), new Vector3(3.1f, 0.12f, -1.1f));
        Arm(new Vector3(-1f, 0.15f, 0.65f), new Vector3(-0.6f, 0.12f, 1.6f), new Vector3(-1.3f, 0.12f, 2.3f)); // reaching out
        Arm(new Vector3(-1f, 0.15f, -0.65f), new Vector3(-0.1f, 0.12f, -1f), new Vector3(0.7f, 0.12f, -0.9f));
    }

    /// <summary>A heap of loose bones with a skull on top.</summary>
    private static void Pile(System.Random random)
    {
        for (var i = 0; i < 9; i++)
        {
            var a = new Vector3(Lerp(random, -1f, 1f), Lerp(random, 0.08f, 0.45f), Lerp(random, -0.7f, 0.7f));
            var dir = Quaternion.Euler(Lerp(random, -15f, 15f), (float)random.NextDouble() * 360f, 0f) * Vector3.forward;
            Bone(a - dir * 0.7f, a + dir * 0.7f, Limb * Lerp(random, 0.8f, 1.1f));
        }
        Ribs(new Vector3(0.6f, 0.25f, 0.2f), new Vector3(-0.5f, 0.35f, -0.2f), Vector3.up, 0.8f);
        Skull(new Vector3(Lerp(random, -0.3f, 0.3f), 0.85f, 0f), Quaternion.Euler(-15f, Lerp(random, -60f, 60f), Lerp(random, -20f, 20f)), 1f);
    }

    /// <summary>Things they carried: a rusted sword, a dented helmet, a rotting sack.</summary>
    private static void Props(System.Random random)
    {
        var roll = random.NextDouble();
        if (roll < 0.35)
        {
            // Sword lying flat beside them.
            var turn = Quaternion.Euler(0f, Lerp(random, -40f, 40f), 0f);
            var at = new Vector3(Lerp(random, 1.4f, 1.9f) * (random.Next(2) == 0 ? 1f : -1f), 0.06f, 1.2f);
            Add(Rust, cube, at, turn, new Vector3(0.24f, 0.06f, 2.3f));
            Add(Rust, cube, at + turn * new Vector3(0f, 0.04f, -1.15f), turn, new Vector3(0.8f, 0.1f, 0.14f));
            Add(Cloth, capsule, at + turn * new Vector3(0f, 0.06f, -1.55f), turn * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.14f, 0.35f, 0.14f));
        }
        else if (roll < 0.6)
        {
            // Helmet rolled away, half sunk in grime.
            var at = new Vector3(Lerp(random, -1.6f, 1.6f), 0.05f, Lerp(random, 1.5f, 2.2f));
            Add(Rust, sphere, at, Quaternion.Euler(Lerp(random, -30f, 30f), 0f, Lerp(random, 60f, 110f)), new Vector3(1.05f, 0.95f, 1.05f));
        }
        else if (roll < 0.8)
        {
            var at = new Vector3(Lerp(random, -1.6f, 1.6f), 0.3f, Lerp(random, 0.2f, 1f));
            Add(Cloth, sphere, at, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 10f), new Vector3(1.1f, 0.65f, 0.9f));
            Add(Cloth, sphere, at + new Vector3(0.1f, 0.35f, 0f), Quaternion.identity, new Vector3(0.35f, 0.3f, 0.35f));
        }
    }

    private static void Skull(Vector3 at, Quaternion turn, float size)
    {
        Add(Bones, sphere, at, turn, new Vector3(0.78f, 0.72f, 0.85f) * size);
        Add(Bones, cube, at + turn * new Vector3(0f, -0.34f, 0.18f) * size, turn, new Vector3(0.5f, 0.2f, 0.42f) * size); // jaw
        foreach (var side in new[] { -1f, 1f })
            Add(Dark, sphere, at + turn * new Vector3(0.17f * side, 0.02f, 0.36f) * size, turn, new Vector3(0.2f, 0.22f, 0.12f) * size);
        Add(Dark, sphere, at + turn * new Vector3(0f, -0.15f, 0.41f) * size, turn, new Vector3(0.09f, 0.11f, 0.06f) * size); // nose
    }

    private static void Pelvis(Vector3 at, Quaternion turn) =>
        Add(Bones, sphere, at, turn, new Vector3(0.95f, 0.35f, 0.6f));

    private static void Spine(Vector3 pelvis, Vector3 neck, bool lying = false)
    {
        Bone(pelvis, neck, Limb * 1.2f);
        var up = lying ? Vector3.up : Vector3.forward;
        var chestBottom = Vector3.Lerp(pelvis, neck, 0.35f);
        Ribs(chestBottom, neck, up, 1f);
        // Collarbones.
        var right = Vector3.Cross(up, (neck - pelvis).normalized).normalized;
        Bone(neck - right * 0.65f, neck + right * 0.65f, Limb * 0.8f);
    }

    /// <summary>Rib pairs curving from the spine toward `front` and back in.</summary>
    private static void Ribs(Vector3 from, Vector3 to, Vector3 front, float width)
    {
        var along = (to - from).normalized;
        var right = Vector3.Cross(front, along).normalized;
        front = Vector3.Cross(along, right).normalized;
        for (var i = 0; i < 4; i++)
        {
            var root = Vector3.Lerp(from, to, 0.1f + i * 0.24f);
            var span = width * (0.5f + 0.12f * i);
            foreach (var side in new[] { -1f, 1f })
            {
                var mid = root + right * (side * span) + front * 0.25f - along * 0.12f;
                var tip = root + right * (side * span * 0.35f) + front * 0.6f - along * 0.2f;
                Bone(root, mid, Limb * 0.55f);
                Bone(mid, tip, Limb * 0.55f);
            }
        }
    }

    private static void Leg(Vector3 hip, Vector3 knee, Vector3 foot)
    {
        Bone(hip, knee, Limb);
        Bone(knee, foot, Limb * 0.9f);
        Add(Bones, sphere, foot + new Vector3(0f, -0.05f, 0f), Quaternion.LookRotation(foot - knee == Vector3.zero ? Vector3.forward : Flat(foot - knee)),
            new Vector3(0.3f, 0.14f, 0.5f));
    }

    private static void Arm(Vector3 shoulder, Vector3 elbow, Vector3 hand)
    {
        Bone(shoulder, elbow, Limb * 0.85f);
        Bone(elbow, hand, Limb * 0.75f);
        Add(Bones, sphere, hand, Quaternion.identity, new Vector3(0.28f, 0.12f, 0.28f));
    }

    private static void Bone(Vector3 a, Vector3 b, float thickness)
    {
        var length = Vector3.Distance(a, b);
        if (length < 0.01f) return;
        var turn = Quaternion.FromToRotation(Vector3.up, (b - a) / length);
        // Unity's capsule is 2 tall and 1 wide.
        Add(Bones, capsule, (a + b) * 0.5f, turn, new Vector3(thickness, (length + thickness) * 0.5f, thickness));
    }

    private static void Add(List<CombineInstance> list, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale) =>
        list.Add(new CombineInstance { mesh = mesh, transform = frame * Matrix4x4.TRS(position, rotation, scale) });

    private static void SetFrame(Vector3 origin, Vector3 forward, float extraYaw) =>
        frame = Matrix4x4.TRS(new Vector3(origin.x, 0f, origin.z), Quaternion.LookRotation(forward) * Quaternion.Euler(0f, extraYaw, 0f), Vector3.one * BodyScale);

    private static void Build(Transform floorRoot, string name, List<CombineInstance> parts, Material material)
    {
        if (parts.Count == 0) return;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        var obj = new GameObject(name);
        obj.transform.SetParent(floorRoot, false);
        obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        parts.Clear();
    }

    private static bool LoadMeshes()
    {
        if (capsule != null) return true;
        capsule = PrimitiveMesh(PrimitiveType.Capsule);
        sphere = PrimitiveMesh(PrimitiveType.Sphere);
        cube = PrimitiveMesh(PrimitiveType.Cube);
        boneMaterial = Material("Old Bone", new Color(0.72f, 0.68f, 0.56f), 0.12f, 0f);
        darkMaterial = Material("Bone Shadow", new Color(0.04f, 0.035f, 0.03f), 0f, 0f);
        rustMaterial = Material("Rusted Iron", new Color(0.33f, 0.2f, 0.12f), 0.2f, 0.4f);
        clothMaterial = Material("Rotting Cloth", new Color(0.2f, 0.18f, 0.13f), 0.05f, 0f);
        return capsule != null;
    }

    private static Mesh PrimitiveMesh(PrimitiveType type)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(temp);
        return mesh;
    }

    private static Material Material(string name, Color color, float smoothness, float metallic)
    {
        var material = PrototypeBootstrap.CreateMaterial(name, color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }

    private static int Pick(System.Random random, params float[] chances)
    {
        var roll = (float)random.NextDouble();
        for (var i = 0; i < chances.Length; i++)
        {
            if (roll < chances[i]) return i;
            roll -= chances[i];
        }
        return chances.Length;
    }

    private static Vector3 Side(Vector3 forward) => Vector3.Cross(Vector3.up, forward);
    private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z == 0f && v.x == 0f ? 1f : v.z);
    private static Vector3 Offset(System.Random random, float range) =>
        new(Lerp(random, -range, range), 0f, Lerp(random, -range, range));
    private static float Lerp(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
}
