using UnityEngine;

/// <summary>Moves the hero to another safe cell of the floor.</summary>
public sealed class PrototypeTeleportationScroll : PrototypeInstantScroll
{
    public override string Id => "scroll_teleportation";
    public override string Name => "Scroll of Teleportation";
    public override string Description => "Teleports you to another safe cell on this floor.";

    public override bool Read(PrototypeScrolls reader, out string message)
    {
        var fog = Object.FindAnyObjectByType<PrototypeFogOfWar>();
        var moved = fog != null && fog.TryTeleportPlayer(reader.Random);
        message = moved ? "You teleport to another part of this floor." : "No safe teleport destination.";
        return moved;
    }
}
