using System;
using UnityEngine;

/// <summary>
/// A chest that is really a mimic (Pixel Dungeon's mimic idea). It looks like any other chest,
/// but it has no lock: trying to open it wakes the mimic, which springs out hunting. The item
/// it was holding drops when the mimic dies. The spring itself is handled by the dungeon run.
/// </summary>
public sealed class PrototypeMimicChest : PrototypeInteractable
{
    private Action<PrototypeMimicChest> spring;
    private bool sprung;

    public PrototypeInventoryItem Loot { get; private set; }

    public override string InteractionPrompt => "Space: Open the chest";

    public override bool CanInteract(PrototypePlayerMovement player) => !sprung && player != null;

    public void Initialize(Renderer placeholder, PrototypeInventoryItem loot, Action<PrototypeMimicChest> onSpring)
    {
        Loot = loot;
        spring = onSpring;
        PrototypeChestModel.Build(transform, placeholder);
    }

    public override void Interact(PrototypePlayerMovement player)
    {
        if (sprung || player == null) return;
        sprung = true;
        spring?.Invoke(this);
    }
}
