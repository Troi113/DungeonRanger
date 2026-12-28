using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Picks the PrototypeEnemy subclass for a creature. A new boss only needs a line here.</summary>
public static class PrototypeEnemyFactory
{
    private static readonly Dictionary<string, Type> Bosses = new()
    {
        [PrototypeMobs.Goo.Id] = typeof(PrototypeGooBoss),
        [PrototypeRegionMobs.Turnkey.Id] = typeof(PrototypeTurnkeyBoss),
        [PrototypeRegionMobs.OldRumble.Id] = typeof(PrototypeOldRumbleBoss),
        [PrototypeRegionMobs.BrassMagistrate.Id] = typeof(PrototypeBrassMagistrateBoss),
        [PrototypeRegionMobs.Unlit.Id] = typeof(PrototypeUnlitBoss)
    };

    public static PrototypeEnemy AddTo(GameObject body, PrototypeMobs.MobData data) =>
        (PrototypeEnemy)body.AddComponent(TypeOf(data));

    private static Type TypeOf(PrototypeMobs.MobData data)
    {
        if (Bosses.TryGetValue(data.Id, out var boss)) return boss;
        if (data.RangedCells > 0f) return typeof(PrototypeRangedEnemy);
        if (data.Aggressive) return typeof(PrototypeAggressiveEnemy);
        return data.Trait switch
        {
            PrototypeMobs.MobTrait.StealsGold => typeof(PrototypeThiefEnemy),
            PrototypeMobs.MobTrait.DrainsLife => typeof(PrototypeLifeDrinkerEnemy),
            _ => typeof(PrototypeEnemy)
        };
    }
}
