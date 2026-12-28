using System;
using UnityEngine;

/// <summary>An old grave. Something of worth lies in it, and so does whoever it belongs to.</summary>
public sealed class PrototypeTomb : PrototypeInteractable
{
    private static PrototypeCreatureRig shape;

    private Transform lid;
    private Action<PrototypeTomb> onOpened;

    public PrototypeInventoryItem Loot { get; private set; }
    public bool IsOpened { get; private set; }

    public override bool RequiresFacing => false;
    public override string InteractionPrompt => "Space: Disturb the grave";
    public override bool CanInteract(PrototypePlayerMovement player) => base.CanInteract(player) && !IsOpened;

    public override void Interact(PrototypePlayerMovement player)
    {
        if (!CanInteract(player)) return;
        RestoreOpened();
        onOpened?.Invoke(this);
    }

    public void RestoreOpened()
    {
        IsOpened = true;
        lid.localPosition += new Vector3(0.75f, -0.32f, 0.1f);
        lid.localRotation = Quaternion.Euler(0f, 14f, -24f);
    }

    public static PrototypeTomb Create(Transform floor, Vector2Int cell, PrototypeInventoryItem loot, Action<PrototypeTomb> opened)
    {
        var grave = new GameObject("Tomb");
        grave.transform.SetParent(floor, false);
        grave.transform.position = PrototypeLevelGenerator.GridToWorld(cell, 0f);
        var tomb = grave.AddComponent<PrototypeTomb>();
        tomb.Loot = loot;
        tomb.onOpened = opened;
        if (shape == null || !shape.IsUsable) shape = Shape();
        tomb.lid = shape.Instantiate(grave.transform).Find("Lid");
        return tomb;
    }

    private static PrototypeCreatureRig Shape()
    {
        var rig = new PrototypeCreatureRig();
        var stone = PrototypeModelPaint.Get(new Color(0.46f, 0.48f, 0.5f), 0.1f);
        var dark = PrototypeModelPaint.Get(new Color(0.24f, 0.25f, 0.28f), 0.1f);
        var body = rig.Shape(PrototypeCreatureRig.Root, stone);
        body.Block(new Vector3(0f, 0.3f, -0.2f), new Vector3(1.7f, 0.6f, 2.5f), Quaternion.identity, 0.08f);
        rig.Shape(PrototypeCreatureRig.Root, dark).Block(new Vector3(0f, 0.56f, -0.2f), new Vector3(1.4f, 0.12f, 2.2f), Quaternion.identity, 0.04f);
        // The headstone, with a rounded top and a carved cross.
        body.Block(new Vector3(0f, 1f, 1.25f), new Vector3(1.4f, 2f, 0.32f), Quaternion.Euler(-3f, 0f, 2f), 0.1f);
        body.Ball(new Vector3(0f, 1.95f, 1.2f), new Vector3(1.4f, 1f, 0.32f), Quaternion.Euler(-3f, 0f, 2f));
        var carving = rig.Shape(PrototypeCreatureRig.Root, dark);
        carving.Block(new Vector3(0f, 1.55f, 1.05f), new Vector3(0.12f, 0.8f, 0.1f), Quaternion.identity, 0.03f);
        carving.Block(new Vector3(0f, 1.7f, 1.05f), new Vector3(0.5f, 0.12f, 0.1f), Quaternion.identity, 0.03f);
        var lid = rig.Joint("Lid", new Vector3(0f, 0.7f, -0.2f));
        rig.Shape(lid, stone).Block(Vector3.zero, new Vector3(1.85f, 0.24f, 2.6f), Quaternion.identity, 0.09f);
        rig.Finish("Tomb");
        return rig;
    }
}
