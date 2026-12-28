using UnityEngine;

/// <summary>Reveals the floor and its hidden traps.</summary>
public sealed class PrototypeMagicMappingScroll : PrototypeInstantScroll
{
    public override string Id => "scroll_magic_mapping";
    public override string Name => "Scroll of Magic Mapping";
    public override string Description => "Reveals the floor layout and hidden traps, but not enemy positions.";

    public override bool Read(PrototypeScrolls reader, out string message)
    {
        var fog = Object.FindAnyObjectByType<PrototypeFogOfWar>();
        if (fog == null) { message = "There is no dungeon map to reveal."; return false; }
        fog.RevealEntireMap();
        message = "The map and hidden traps are revealed.";
        return true;
    }
}
