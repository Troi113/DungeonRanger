using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Editor showcase (presentation only, nothing playable): builds sample rooms in edit
/// mode so they show in the Scene view and Hierarchy of the Showcase scene:
///   2 Characters: the Ranger, a Rat, an Albino Rat and Goo.
///   3 Items: every item with its in-game model (weapons, armor, scrolls, potions, food, key),
///     plus the locked chest and the Amulet of Glory.
///   4 Traps: every trap type, armed, plus an inactive (spent) trap.
///   5 Wands: the four wands, standing upright, each with its own look.
///   6 Rings: the six rings: one shared model, each in its own gem colour (in a run the colours are shuffled).
///   7 Bosses: Tengu, DM-300, the King of Dwarves and Yog-Dzewa, at their in-game size.
///   8 Merchant and Quest Givers.
///   9 Floors: one room per floor with the creatures that live there (PrototypeShowcaseFloors).
/// Rooms use the game's own floor and wall dressing and models. Everything is rebuilt whenever
/// the scene opens or scripts recompile, and is never saved into the scene (HideFlags.DontSave),
/// so the scene file only holds this component. Nothing is built in Play mode.
/// </summary>
[ExecuteAlways]
public sealed class PrototypeShowcase : MonoBehaviour
{
    // Rooms sit side by side along X, two cells apart, on the game's grid.
    private static readonly RectInt CharactersRoom = new(4, 10, 6, 5);
    private static readonly RectInt ItemsRoom = new(12, 10, 7, 4);
    private static readonly RectInt TrapsRoom = new(21, 10, 7, 7);
    private static readonly RectInt WandsRoom = new(30, 10, 5, 3);
    private static readonly RectInt RingsRoom = new(37, 10, 6, 3);
    private static readonly RectInt BossesRoom = new(45, 10, 12, 4);
    private static readonly RectInt NpcsRoom = new(59, 10, 9, 3);
    private static readonly string[] NpcModels = { "merchant", "ghost", "wandmaker", "blacksmith" };
    private static readonly string[] NpcNames = { "Merchant", "Sad Ghost", "Old Wandmaker", "Troll Blacksmith" };
    private static readonly Quaternion LabelTilt = Quaternion.Euler(50f, 0f, 0f);

    /// <summary>World point in the middle of the rooms (used to aim the scene camera).</summary>
    public static Vector3 Center
    {
        get
        {
            var min = PrototypeLevelGenerator.GridToWorld(new Vector2Int(CharactersRoom.xMin, CharactersRoom.yMin), 0f);
            var max = PrototypeLevelGenerator.GridToWorld(new Vector2Int(BossesRoom.xMax - 1, TrapsRoom.yMax - 1), 0f);
            return (min + max) * 0.5f;
        }
    }

    /// <summary>Destroy that also works outside Play mode.</summary>
    public static void RemoveObject(Object target)
    {
        if (target == null) return;
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }

    private void OnEnable()
    {
        if (Application.isPlaying) return;
#if UNITY_EDITOR
        // Build on the first editor update after the scene loads or scripts recompile
        // (delayCall can be dropped when that happens while the editor is in the background).
        UnityEditor.EditorApplication.update -= RebuildOnce;
        UnityEditor.EditorApplication.update += RebuildOnce;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= RebuildOnce;
#endif
        Clear();
    }

    /// <summary>Removes the built rooms (every child of this object is generated).</summary>
    private void Clear()
    {
#if UNITY_EDITOR
        // Do not leave the Inspector showing an object that is about to be destroyed.
        var selected = UnityEditor.Selection.activeTransform;
        if (selected != null && selected != transform && selected.IsChildOf(transform)) UnityEditor.Selection.activeObject = gameObject;
#endif
        for (var i = transform.childCount - 1; i >= 0; i--) RemoveObject(transform.GetChild(i).gameObject);
    }

#if UNITY_EDITOR
    private void RebuildOnce()
    {
        UnityEditor.EditorApplication.update -= RebuildOnce;
        Rebuild();
    }
#endif

    private void Rebuild()
    {
        if (this == null || !isActiveAndEnabled || Application.isPlaying) return;
        Clear();

        BuildCharacters(Room(CharactersRoom, "2 Room - Characters", 101));
        BuildItems(Room(ItemsRoom, "3 Room - Items", 202));
        BuildTraps(Room(TrapsRoom, "4 Room - Traps", 303));
        BuildWands(Room(WandsRoom, "5 Room - Wands", 404));
        BuildRings(Room(RingsRoom, "6 Room - Rings", 505));
        BuildBosses(Room(BossesRoom, "7 Room - Bosses", 606));
        BuildNpcs(Room(NpcsRoom, "8 Room - Merchant and Quest Givers", 707));
        PrototypeShowcaseFloors.Build(transform);

        foreach (var child in GetComponentsInChildren<Transform>(true))
            if (child != transform) child.gameObject.hideFlags = HideFlags.DontSave;
    }

    // ---- Rooms ----

    /// <summary>A walled room with the game's floor tiles and wall dressing.</summary>
    private Transform Room(RectInt cells, string title, int seed) => Room(transform, cells, title, seed);

    internal static Transform Room(Transform parent, RectInt cells, string title, int seed)
    {
        var room = new GameObject(title).transform;
        room.SetParent(parent, false);
        // Floor, walls and their dressing sit in one child, so the room's contents stay easy to find.
        var structure = new GameObject("Floor and Walls").transform;
        structure.SetParent(room, false);
        var stone = PrototypeDungeonDressing.StoneMaterial;
        var tile = PrototypeLevelGenerator.TileSize;
        Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        var wallIndex = 0;
        for (var x = cells.xMin; x < cells.xMax; x++)
        for (var y = cells.yMin; y < cells.yMax; y++)
        {
            var cell = new Vector2Int(x, y);
            Cube($"Floor_{x}_{y}", structure, PrototypeLevelGenerator.GridToWorld(cell, -0.1f), new Vector3(tile, 0.2f, tile), stone);
            foreach (var direction in directions)
            {
                if (cells.Contains(cell + direction)) continue;
                var center = PrototypeLevelGenerator.GridToWorld(cell, PrototypeLevelGenerator.WallHeight * 0.5f)
                             + new Vector3(direction.x, 0f, direction.y) * (tile * 0.5f);
                var size = direction.x != 0
                    ? new Vector3(PrototypeLevelGenerator.WallThickness, PrototypeLevelGenerator.WallHeight, tile)
                    : new Vector3(tile, PrototypeLevelGenerator.WallHeight, PrototypeLevelGenerator.WallThickness);
                Cube($"Wall_{wallIndex++}", structure, center, size, stone);
            }
        }
        PrototypeDungeonDressing.Apply(structure, seed);

        // Room title on the floor in front of the room.
        var front = PrototypeLevelGenerator.GridToWorld(new Vector2Int(cells.xMin, cells.yMin), 0f);
        var width = (cells.width - 1) * tile;
        Label(room, title.Substring(title.IndexOf('-') + 2), new Vector3(front.x + width * 0.5f, 0.2f, front.z - tile * 0.9f), 0.9f,
            new Color(1f, 0.85f, 0.45f));
        return room;
    }

    private void BuildCharacters(Transform room)
    {
        var hero = new GameObject("Hero (Ranger)");
        hero.transform.SetParent(room, false);
        hero.transform.position = Cell(CharactersRoom, 1, 3, 1f);
        hero.transform.rotation = Quaternion.LookRotation(Vector3.back);
        hero.AddComponent<CharacterController>();
        hero.AddComponent<PrototypeHeroModel>().BuildModel();
        Label(room, "Ranger (Hero)", Cell(CharactersRoom, 1, 3, 5.6f), 0.4f, Color.white);

        Mob(room, PrototypeMobs.Rat, Cell(CharactersRoom, 1, 1, 0f));
        Mob(room, PrototypeMobs.AlbinoRat, Cell(CharactersRoom, 2, 1, 0f));

        // Between cells, clear of the walls (it is over two cells wide).
        Goo(room, Cell(CharactersRoom, 3, 2, 0f) + new Vector3(1f, 0f, 1f) * (PrototypeLevelGenerator.TileSize * 0.5f));
    }

    /// <summary>Goo with its slime; its body is a sphere with a face instead of a creature model.</summary>
    internal static void Goo(Transform room, Vector3 floorPoint)
    {
        var data = PrototypeMobs.Goo;
        var goo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        goo.name = "Goo (Boss)";
        goo.transform.SetParent(room, false);
        goo.transform.position = floorPoint + Vector3.up * (data.Scale.y * 0.5f);
        goo.transform.localScale = data.Scale;
        // Its face is on +Z; turn it toward the camera.
        goo.transform.rotation = Quaternion.LookRotation(Vector3.back);
        RemoveObject(goo.GetComponent<Collider>());
        goo.GetComponent<Renderer>().sharedMaterial = PrototypeBootstrap.CreateMaterial("Goo Body", data.Color);
        goo.AddComponent<PrototypeGooFace>().BuildLook();
        GooFxSample(room, goo.transform.position, data.Scale.y);
        Label(room, "Goo", goo.transform.position + Vector3.up * (data.Scale.y * 0.5f + 2f), 0.5f, Color.white);
    }

    /// <summary>Goo's slime puddles and a caustic glob in mid-flight, as they look in the fight.</summary>
    private static void GooFxSample(Transform room, Vector3 gooCenter, float gooHeight)
    {
        var floor = new Vector3(gooCenter.x, 0.04f, gooCenter.z);
        Vector3[] spots = { new(-2.6f, 0f, -2.8f), new(0.4f, 0f, -3.6f), new(2.8f, 0f, -2.2f) };
        for (var i = 0; i < spots.Length; i++)
        {
            var puddle = new GameObject("Goo_Slime (sample)");
            puddle.transform.SetParent(room, false);
            puddle.transform.position = floor + spots[i];
            puddle.transform.rotation = Quaternion.Euler(0f, i * 97f, 0f);
            puddle.transform.localScale = new Vector3(4.4f - i * 0.6f, 0.09f, 4.4f - i * 0.6f);
            puddle.AddComponent<MeshFilter>().sharedMesh = PrototypeGooFx.PuddleMesh(i);
            puddle.AddComponent<MeshRenderer>().sharedMaterial = PrototypeGooFx.Slime;
            var rim = new GameObject("Rim");
            rim.transform.SetParent(puddle.transform, false);
            rim.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            rim.transform.localScale = new Vector3(1.07f, 0.5f, 1.07f);
            rim.AddComponent<MeshFilter>().sharedMesh = PrototypeGooFx.PuddleMesh(i);
            rim.AddComponent<MeshRenderer>().sharedMaterial = PrototypeGooFx.SlimeRim;
        }
        var glob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glob.name = "Caustic_Glob (sample)";
        glob.transform.SetParent(room, false);
        RemoveObject(glob.GetComponent<Collider>());
        glob.transform.position = gooCenter + new Vector3(-3.5f, -gooHeight * 0.5f + 1.3f, -1.5f);
        glob.transform.localScale = Vector3.one * 1.4f;
        glob.GetComponent<Renderer>().sharedMaterial = PrototypeGooFx.Caustic;
        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Caustic_Core";
        core.transform.SetParent(glob.transform, false);
        RemoveObject(core.GetComponent<Collider>());
        core.transform.localScale = Vector3.one * 0.55f;
        core.GetComponent<Renderer>().sharedMaterial = PrototypeGooFx.CausticCore;
    }

    /// <summary>The bosses below the sewers side by side, each named with the region it guards (Goo is with the characters).</summary>
    private void BuildBosses(Transform room)
    {
        var column = 1;
        foreach (var region in PrototypeRegions.All)
        {
            if (region.Boss.Id == PrototypeMobs.Goo.Id) continue;
            Mob(room, region.Boss, Cell(BossesRoom, column, 1, 0f), 0.6f, $"{region.Boss.Name}\n{region.Name}");
            column += 3;
        }
    }

    private static void BuildNpcs(Transform room)
    {
        for (var i = 0; i < NpcModels.Length; i++)
        {
            var point = Cell(NpcsRoom, 1 + i * 2, 1, 0f);
            var npc = new GameObject(NpcNames[i]).transform;
            npc.SetParent(room, false);
            npc.SetPositionAndRotation(point, Quaternion.LookRotation(Vector3.back));
            PrototypeRegionMobModels.Create(NpcModels[i], npc, 0f);
            Label(room, NpcNames[i], point + Vector3.up * 5f, 0.4f, Color.white);
        }
    }

    /// <summary>A creature facing the camera, with its name floating just above its model.</summary>
    internal static void Mob(Transform room, PrototypeMobs.MobData data, Vector3 floorPoint, float labelSize = 0.4f, string label = null)
    {
        var mob = new GameObject(data.Name);
        mob.transform.SetParent(room, false);
        mob.transform.position = floorPoint + Vector3.up * (data.Scale.y * 0.5f);
        mob.transform.rotation = Quaternion.LookRotation(Vector3.back);
        var model = PrototypeMobModels.Create(data.ModelName, mob.transform, data.Scale.z * PrototypeDungeonRun.ModelLengthScale, -data.Scale.y * 0.5f);
        var top = 0f;
        if (model != null)
            foreach (var part in model.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, part.bounds.max.y);
        Label(room, label ?? data.Name, new Vector3(floorPoint.x, Mathf.Max(3.2f, top + 1.2f), floorPoint.z), labelSize, Color.white);
    }

    private void BuildItems(Transform room)
    {
        var ids = new System.Collections.Generic.List<string> { "knife", "sword", "axe", "spear", "cloth_armor", "leather_armor", "mail_armor" };
        for (var i = 0; i < PrototypeScrolls.Count; i++) ids.Add(PrototypeScrolls.GetId(i));
        ids.AddRange(new[]
        {
            PrototypePotions.Healing, PrototypePotions.Strength, PrototypePotions.Experience,
            PrototypePotions.Invisibility, PrototypePotions.LiquidFlame,
            "food", PrototypeItemCatalog.Berry, PrototypeKeys.RegularId, PrototypeKeys.SilverId, PrototypeKeys.GoldId
        });

        var index = 0;
        foreach (var id in ids)
        {
            var point = Cell(ItemsRoom, index % ItemsRoom.width, ItemsRoom.height - 1 - index / ItemsRoom.width, 0f);
            index++;
            var holder = new GameObject($"Item_{id}").transform;
            holder.SetParent(room, false);
            holder.position = point;
            PrototypeItemCatalog.Describe(id, out var name, out var color);
            if (PrototypeScrolls.IsScroll(id) || PrototypePotions.IsPotion(id)) name = Pretty(id);
            if (PrototypeItemVisuals.CreateOnFloor(id, holder) == null)
            {
                // No model (the Berry): a small colored block, like the game's fallback pickup.
                var block = Cube($"Model_{id}", holder, point + Vector3.up * 0.3f, Vector3.one * 0.6f,
                    PrototypeBootstrap.CreateMaterial($"Showcase {id}", color));
                RemoveObject(block.GetComponent<Collider>());
            }
            Label(room, name, point + new Vector3(0f, 2.4f, -0.6f), 0.28f, Color.white);
        }

        var chest = new GameObject("Locked Chest").transform;
        chest.SetParent(room, false);
        chest.position = Cell(ItemsRoom, index % ItemsRoom.width, ItemsRoom.height - 1 - index / ItemsRoom.width, 0f);
        chest.rotation = Quaternion.LookRotation(Vector3.back);
        PrototypeChestModel.Build(chest, null);
        Label(room, "Locked Chest", chest.position + new Vector3(0f, 2.6f, -0.6f), 0.28f, Color.white);
        index++;

        var gold = new GameObject("Gold Chest").transform;
        gold.SetParent(room, false);
        gold.position = Cell(ItemsRoom, index % ItemsRoom.width, ItemsRoom.height - 1 - index / ItemsRoom.width, 0f);
        gold.rotation = Quaternion.LookRotation(Vector3.back);
        PrototypeChestModel.Build(gold, null, new Color(1f, 0.78f, 0.3f));
        Label(room, "Gold Chest", gold.position + new Vector3(0f, 2.6f, -0.6f), 0.28f, new Color(1f, 0.85f, 0.4f));
        index++;

        var amuletPoint = Cell(ItemsRoom, index % ItemsRoom.width, ItemsRoom.height - 1 - index / ItemsRoom.width, 0f);
        PrototypeVictoryAmulet.Create(room, amuletPoint, null);
        Label(room, "Amulet of Glory", amuletPoint + new Vector3(0f, 2.4f, -0.6f), 0.28f, Color.white);
    }

    private void BuildTraps(Transform room)
    {
        var types = (PrototypeTrapType[])System.Enum.GetValues(typeof(PrototypeTrapType));
        for (var i = 0; i <= types.Length; i++)
        {
            var spent = i == types.Length;
            var type = spent ? PrototypeTrapType.Fire : types[i];
            var color = PrototypeLevelGenerator.TrapColor(type);
            // Like PrototypeTrap: armed runes glow in the trap color; a spent trap goes dark and unlit.
            var runeColor = spent ? color * 0.3f : color;
            runeColor.a = 1f;
            var material = PrototypeBootstrap.CreateMaterial(spent ? "Showcase Spent Trap" : $"Showcase {type} Trap", runeColor);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", spent ? Color.black : color * 0.6f);

            var name = spent ? "Inactive Trap (spent)" : Regex.Replace(type.ToString(), "(?<=[a-z])(?=[A-Z])", " ");
            var point = Cell(TrapsRoom, 1 + i % 3 * 2, TrapsRoom.height - 2 - i / 3 * 2, 0f);
            var trap = new GameObject($"Trap_{name}").transform;
            trap.SetParent(room, false);
            trap.position = point;
            var visual = new GameObject("Trap_Visual").transform;
            visual.SetParent(trap, false);
            PrototypeTrapModel.Build(visual, material, PrototypeLevelGenerator.TrapWidth * 0.9f / 2.1f);
            Label(room, name, point + new Vector3(0f, 1.2f, -2.4f), 0.32f, spent ? new Color(0.7f, 0.7f, 0.7f) : Color.Lerp(color, Color.white, 0.5f));
        }
    }

    /// <summary>The four wands standing upright in a row on small stone plinths, named.</summary>
    private void BuildWands(Transform room)
    {
        // Plain stone (the dungeon texture is an atlas, which shows as a checker on a plain cube).
        var stone = PrototypeBootstrap.CreateMaterial("Showcase Plinth", new Color(0.3f, 0.34f, 0.31f));
        for (var i = 0; i < PrototypeWands.Count; i++)
        {
            var id = PrototypeWands.GetId(i);
            var point = Cell(WandsRoom, i + (i >= 2 ? 1 : 0), 1, 0f);
            var display = new GameObject(PrototypeWands.NameOf(id)).transform;
            display.SetParent(room, false);
            display.position = point;
            var plinth = Cube("Plinth", display, point + Vector3.up * 0.3f, new Vector3(1.2f, 0.6f, 1.2f), stone);
            RemoveObject(plinth.GetComponent<Collider>());
            var holder = new GameObject("Wand").transform;
            holder.SetParent(display, false);
            holder.position = point + Vector3.up * 0.6f;
            holder.rotation = Quaternion.Euler(0f, 30f, 0f);
            PrototypeItemVisuals.Create(id, holder, 3.2f);
            Label(room, PrototypeWands.NameOf(id), point + new Vector3(0f, 4.6f, -0.6f), 0.32f,
                Color.Lerp(PrototypeWands.ColorOf(id), Color.white, 0.4f));
        }
    }

    /// <summary>The six rings standing on small stone plinths, named with their gem.</summary>
    private void BuildRings(Transform room)
    {
        var stone = PrototypeBootstrap.CreateMaterial("Showcase Plinth", new Color(0.3f, 0.34f, 0.31f));
        for (var i = 0; i < PrototypeRings.Count; i++)
        {
            var id = PrototypeRings.GetId(i);
            var point = Cell(RingsRoom, i, 1, 0f);
            var display = new GameObject(PrototypeRings.NameOf(id)).transform;
            display.SetParent(room, false);
            display.position = point;
            var plinth = Cube("Plinth", display, point + Vector3.up * 0.3f, new Vector3(1.2f, 0.6f, 1.2f), stone);
            RemoveObject(plinth.GetComponent<Collider>());
            var holder = new GameObject("Ring").transform;
            holder.SetParent(display, false);
            holder.position = point + Vector3.up * 0.6f;
            holder.rotation = Quaternion.Euler(0f, 20f, 0f);
            PrototypeItemVisuals.Create(id, holder, 1.8f);
            Label(room, $"{PrototypeRings.NameOf(id)} ({PrototypeRings.GemName(id)})", point + new Vector3(0f, 3.2f, -0.6f), 0.26f,
                Color.Lerp(PrototypeRings.ColorOf(id), Color.white, 0.45f));
        }
    }

    // ---- Helpers ----

    /// <summary>A cell of the room (column from the left, row from the front) at height y.</summary>
    internal static Vector3 Cell(RectInt room, int column, int row, float y) =>
        PrototypeLevelGenerator.GridToWorld(new Vector2Int(room.xMin + column, room.yMin + row), y);

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    /// <summary>A floating name tag, tilted toward the usual camera angle.</summary>
    private static void Label(Transform parent, string text, Vector3 position, float size, Color color)
    {
        var label = new GameObject($"Label_{text}");
        label.transform.SetParent(parent, false);
        label.transform.SetPositionAndRotation(position, LabelTilt);
        var mesh = label.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 64;
        mesh.characterSize = size * 0.15f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
        label.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
    }

    private static string Pretty(string id)
    {
        var words = id.Split('_');
        for (var i = 0; i < words.Length; i++)
            if (words[i].Length > 0) words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
        return string.Join(" ", words);
    }
}
