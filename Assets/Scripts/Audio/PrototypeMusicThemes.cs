/// <summary>
/// Which songs each region plays (file names in Resources/Music): a calm track for exploring, a battle
/// layer of the same length that rises over it, and a boss song. Same order as PrototypeRegions.
/// </summary>
public static class PrototypeMusicThemes
{
    public readonly struct Theme
    {
        public readonly string Calm;
        public readonly string Battle;
        public readonly string Boss;

        public Theme(string calm, string battle, string boss)
        {
            Calm = calm;
            Battle = battle;
            Boss = boss;
        }
    }

    private static readonly Theme[] Themes =
    {
        new("dungeon_calm", "dungeon_battle", "boss_goo_loop"),
        new("prison_calm", "prison_battle", "boss_tengu"),
        new("caves_calm", "caves_battle", "boss_dm300"),
        new("city_calm", "city_battle", "boss_dwarf_king"),
        new("halls_calm", "halls_battle", "boss_yog")
    };

    public static Theme Of(int floor) => Themes[PrototypeRegions.Index(floor)];

    /// <summary>The layer that belongs over a track, or null if it plays alone.</summary>
    public static string BattleLayerOf(string track)
    {
        foreach (var theme in Themes)
            if (theme.Calm == track) return theme.Battle;
        return null;
    }
}
