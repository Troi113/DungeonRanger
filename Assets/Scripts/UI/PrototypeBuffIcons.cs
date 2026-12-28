using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: a distinct little pixel icon for every buff and debuff on the HUD tags
/// (and the Hungry / Famished hunger debuffs), drawn in code from 12x12 patterns on a dark
/// badge with a colored rim (red rim = debuff, blue rim = buff). Made once and cached; pixels
/// are linearized for IMGUI in the Linear color space like PrototypeUITheme's textures.
/// </summary>
public static class PrototypeBuffIcons
{
    public enum Kind { Burning, Poisoned, Toxic, Paralyzed, Gripped, Bleeding, Oozed, Slowed, Invisible, Barkskin, Crippled, Healing, Hungry, Famished, Followup, Blinded, Weakened, Charmed }

    private const int Size = 16;
    private static readonly Dictionary<Kind, Texture2D> Cache = new();

    public static Kind Of(PrototypeStatusEffectType type) => type switch
    {
        PrototypeStatusEffectType.Burning => Kind.Burning,
        PrototypeStatusEffectType.Poisoned => Kind.Poisoned,
        PrototypeStatusEffectType.Toxic => Kind.Toxic,
        PrototypeStatusEffectType.Paralyzed => Kind.Paralyzed,
        PrototypeStatusEffectType.Gripped => Kind.Gripped,
        PrototypeStatusEffectType.Bleeding => Kind.Bleeding,
        PrototypeStatusEffectType.Oozed => Kind.Oozed,
        PrototypeStatusEffectType.Slowed => Kind.Slowed,
        PrototypeStatusEffectType.Invisible => Kind.Invisible,
        PrototypeStatusEffectType.Barkskin => Kind.Barkskin,
        PrototypeStatusEffectType.Crippled => Kind.Crippled,
        PrototypeStatusEffectType.FollowupStrike => Kind.Followup,
        PrototypeStatusEffectType.Blinded => Kind.Blinded,
        PrototypeStatusEffectType.Weakened => Kind.Weakened,
        PrototypeStatusEffectType.Charmed => Kind.Charmed,
        _ => Kind.Healing
    };

    public static bool IsBuff(Kind kind) => kind is Kind.Invisible or Kind.Barkskin or Kind.Healing or Kind.Followup;

    public static Texture2D Get(Kind kind)
    {
        if (Cache.TryGetValue(kind, out var texture)) return texture;
        Glyph(kind, out var pattern, out var main, out var light);
        var rim = IsBuff(kind) ? new Color(0.35f, 0.65f, 1f) : new Color(0.85f, 0.2f, 0.15f);
        var back = new Color(0.1f, 0.07f, 0.06f, 0.95f);
        var pixels = new Color[Size * Size];
        for (var y = 0; y < Size; y++)
        for (var x = 0; x < Size; x++)
        {
            var corner = (x == 0 || x == Size - 1) && (y == 0 || y == Size - 1);
            var edge = x == 0 || y == 0 || x == Size - 1 || y == Size - 1;
            var color = corner ? Color.clear : edge ? rim : back;
            // Pattern rows run top to bottom; texture rows bottom to top.
            var px = x - 2;
            var py = Size - 3 - y;
            if (px >= 0 && px < 12 && py >= 0 && py < 12)
            {
                var c = pattern[py][px];
                if (c == '#') color = main;
                else if (c == '+') color = light;
            }
            pixels[y * Size + x] = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false)
        {
            name = $"Buff Icon {kind}",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        Cache[kind] = texture;
        return texture;
    }

    private static void Glyph(Kind kind, out string[] p, out Color main, out Color light)
    {
        switch (kind)
        {
            case Kind.Burning:
                main = new Color(1f, 0.45f, 0.1f); light = new Color(1f, 0.9f, 0.35f);
                p = new[] { ".....#......", ".....##.....", "....###.....", "....####.#..", "...#####.##.", "..########..",
                            "..###++####.", ".###+++####.", ".###++++###.", ".###++++###.", "..###++###..", "...######..." };
                return;
            case Kind.Poisoned:
                main = new Color(0.35f, 0.85f, 0.25f); light = new Color(0.75f, 1f, 0.6f);
                p = new[] { ".....##.....", ".....##.....", "....####....", "....####....", "...######...", "...#+####...",
                            "..##+#####..", "..#+######..", "..#+######..", "..########..", "...######...", "....####...." };
                return;
            case Kind.Toxic:
                main = new Color(0.65f, 0.75f, 0.2f); light = new Color(0.9f, 0.95f, 0.5f);
                p = new[] { "............", "....###.....", "...#++##....", "..#+####.##.", ".###########", "############",
                            "############", ".##########.", "............", "..##..##..#.", ".#..##..##..", "............" };
                return;
            case Kind.Paralyzed:
                main = new Color(1f, 0.85f, 0.2f); light = new Color(1f, 1f, 0.7f);
                p = new[] { "......####..", ".....####...", "....####....", "...####.....", "..########..", ".....+###...",
                            "....+###....", "...+###.....", "..+##.......", "..##........", ".##.........", ".#.........." };
                return;
            case Kind.Gripped:
                main = new Color(0.65f, 0.65f, 0.7f); light = new Color(0.95f, 0.95f, 1f);
                p = new[] { "............", "#.#.#..#.#.#", "############", "#..........#", "#..........#", "#..........#",
                            "#..........#", "#..........#", "############", "#.#.#..#.#.#", "............", "....####...." };
                return;
            case Kind.Bleeding:
                main = new Color(0.8f, 0.05f, 0.05f); light = new Color(1f, 0.45f, 0.4f);
                p = new[] { "..#.........", "..#.........", ".###........", ".###....#...", "..#.....#...", ".......###..",
                            "......#####.", "......#+###.", "......#+###.", "......#####.", ".......###..", "............" };
                return;
            case Kind.Oozed:
                main = new Color(0.3f, 0.45f, 0.12f); light = new Color(0.6f, 0.8f, 0.3f);
                p = new[] { "............", "............", "....####....", "..##+#####..", ".##++######.", ".##########.",
                            "############", "############", "##.#####.###", "#...##....#.", "....#.......", "............" };
                return;
            case Kind.Slowed:
                main = new Color(0.45f, 0.6f, 1f); light = new Color(0.8f, 0.9f, 1f);
                p = new[] { ".##########.", ".#++++++++#.", "..#++++++#..", "...#++++#...", "....#++#....", ".....##.....",
                            ".....##.....", "....#..#....", "...#....#...", "..#..++..#..", ".#.++++++.#.", ".##########." };
                return;
            case Kind.Invisible:
                main = new Color(0.7f, 0.85f, 1f); light = new Color(1f, 1f, 1f);
                p = new[] { "............", "............", "....####....", "..##....##..", ".#...##...#.", "#...#++#...#",
                            "#...#++#...#", ".#...##...#.", "..##....##..", "....####....", "............", "............" };
                return;
            case Kind.Barkskin:
                main = new Color(0.55f, 0.35f, 0.15f); light = new Color(0.8f, 0.6f, 0.3f);
                p = new[] { ".##########.", "############", "##+##+##+###", "##+##+##+###", "##+##+##+###", "############",
                            "###+##+##+##", "###+##+##+##", ".##########.", "..########..", "...######...", ".....##....." };
                return;
            case Kind.Crippled:
                main = new Color(0.9f, 0.88f, 0.8f); light = new Color(0.85f, 0.2f, 0.15f);
                p = new[] { "##..........", "###.........", ".###........", "..###.......", "...##+......", "....+.......",
                            "......+.....", ".....+##....", ".......###..", "........###.", ".........###", "..........##" };
                return;
            case Kind.Healing:
                main = new Color(0.35f, 0.9f, 0.4f); light = new Color(0.8f, 1f, 0.8f);
                p = new[] { "............", "....####....", "....#++#....", "....#++#....", ".####++####.", ".#++++++++#.",
                            ".#++++++++#.", ".####++####.", "....#++#....", "....#++#....", "....####....", "............" };
                return;
            case Kind.Followup: // an arrow crossed with a blade
                main = new Color(1f, 0.7f, 0.25f); light = new Color(1f, 0.95f, 0.7f);
                p = new[] { "##.......+++", "###.....+++.", ".###...+++..", "..###.+++...", "...###++....", "....#+#.....",
                            "....++##....", "...+++.##...", "..+++...##..", ".###.....##.", "###.......#.", "##.........." };
                return;
            case Kind.Blinded: // a struck-out eye
                main = new Color(0.7f, 0.7f, 0.78f); light = new Color(0.9f, 0.25f, 0.2f);
                p = new[] { "+...........", ".+..........", "..+.####....", "..#+....##..", ".#..+#...#..", "#...#+#...#.",
                            "#...##+...#.", ".#...#.+.#..", "..##....+...", "....####.+..", "..........+.", "...........+" };
                return;
            case Kind.Weakened: // a broken sword
                main = new Color(0.7f, 0.72f, 0.78f); light = new Color(0.75f, 0.5f, 0.25f);
                p = new[] { ".........###", "........###.", ".......###..", "........#...", "............", "....#.......",
                            "...###......", "+.###.......", "++##........", ".++.........", "+.++........", "...++......." };
                return;
            case Kind.Charmed: // a heart
                main = new Color(1f, 0.35f, 0.55f); light = new Color(1f, 0.8f, 0.88f);
                p = new[] { "............", "..###..###..", ".##########.", "##++########", "##+#########", "############",
                            ".##########.", "..########..", "...######...", "....####....", ".....##.....", "............" };
                return;
            case Kind.Hungry:
                main = new Color(0.8f, 0.55f, 0.25f); light = new Color(1f, 0.8f, 0.5f);
                p = new[] { "............", "............", "...######...", "..#++++++#..", ".#+++++++++#", ".##########.",
                            ".##########.", ".##########.", ".##########.", "..########..", "............", "............" };
                return;
            default: // Famished
                main = new Color(0.85f, 0.82f, 0.75f); light = new Color(0.25f, 0.05f, 0.1f);
                p = new[] { "...######...", "..########..", ".##########.", ".#++##++###.", ".#++##++###.", ".##########.",
                            "..####+###..", "...######...", "...#.#.#....", "...######...", "............", "............" };
                return;
        }
    }
}
