using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation-only IMGUI helpers. Frames, buttons, slots, bars, the health orb, banners and
/// HUD glyphs come from the generated "Ranger's Iron" pack (Assets/Resources/UI/RangerPack,
/// made by Tools/make_ui_pack.py: blackened iron, antique-gold trim, ember accents). Small item
/// and status icons still come from the Free Medieval Fantasy UI Pack (Kibyra).
/// Textures load once and are cached.
/// </summary>
public static class PrototypeUITheme
{
    private const string PackRoot = "FreeMedievalFantasyUIPack/";
    private const string RangerPackRoot = "UI/RangerPack/";
    /// <summary>The Ranger pack is authored at 2x; this draws it at GUI size.</summary>
    private const float PackScale = 0.5f;

    public static readonly Color Parchment = new(0.97f, 0.9f, 0.72f);
    public static readonly Color Gold = new(1f, 0.82f, 0.38f);
    public static readonly Color Muted = new(0.75f, 0.68f, 0.55f);
    public static readonly Color Danger = new(1f, 0.42f, 0.32f);
    public static readonly Color Warning = new(1f, 0.68f, 0.3f);
    public static readonly Color Ember = new(1f, 0.55f, 0.22f);
    public static readonly Color Arcane = new(0.45f, 0.75f, 1f);
    private static readonly Color Shadow = new(0f, 0f, 0f, 0.85f);
    private static readonly Color HoverTint = new(1f, 0.93f, 0.78f);

    private static readonly Dictionary<string, Texture2D> Cache = new();
    private static readonly Dictionary<int, GUIStyle> Styles = new();
    private static readonly GUIContent SharedContent = new();

    // Ranger pack 9-slice borders, in texture pixels.
    private const int PanelBorder = 40;
    private const int PlateBorder = 20;
    private const int ButtonBorder = 20;
    private const int SlotBorder = 28;
    private const int BarBorder = 12;
    private const int KeyCapBorder = 12;
    private const int BannerBorder = 48;

    // ---------------- Texture lookup ----------------

    /// <summary>set 1-3 = "UI Icons", "UI Icons 2", "UI Icons 3"; index is the 1-based, row-major sheet position.</summary>
    public static Texture2D Icon(int set, int index)
    {
        var folder = set == 1 ? "UI Icons" : $"UI Icons {set}";
        return Load($"{PackRoot}{folder}/icon{index}");
    }

    public static Texture2D MenuButton(int index) => Load($"{PackRoot}UI Main Menu Icons/mainmenuicon{index}");

    private static Texture2D Load(string path, FilterMode filterMode = FilterMode.Point)
    {
        if (Cache.TryGetValue(path, out var texture) && texture != null) return texture;
        texture = Resources.Load<Texture2D>(path);
        if (texture == null) Debug.LogWarning($"UI theme texture missing: Resources/{path}");
        else if (QualitySettings.activeColorSpace == ColorSpace.Linear && !SamplesUiAsSrgb) texture = ToLinearCopy(texture, filterMode);
        Cache[path] = texture;
        return texture;
    }

    /// <summary>
    /// WebGL 2 already sRGB-decodes UI textures, so the linear copy below would darken them twice
    /// (the browser build drew the menu wallpaper and buttons far too dark).
    /// </summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    private const bool SamplesUiAsSrgb = true;
#else
    private const bool SamplesUiAsSrgb = false;
#endif

    /// <summary>
    /// IMGUI in a Linear color-space project does not sRGB-decode textures but does encode
    /// its output, which washes the art out. A one-time copy with linearized pixels
    /// (made when first loaded, then cached) draws with the original PNG colors.
    /// </summary>
    private static Texture2D ToLinearCopy(Texture2D source, FilterMode filterMode)
    {
        if (!source.isReadable)
        {
            Debug.LogWarning($"UI theme texture '{source.name}' is not readable; colors may look washed out.");
            return source;
        }
        var pixels = source.GetPixels();
        for (var i = 0; i < pixels.Length; i++) pixels[i] = pixels[i].linear;
        var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false)
        {
            name = source.name + " (UI linear)",
            filterMode = filterMode,
            wrapMode = TextureWrapMode.Clamp
        };
        copy.SetPixels(pixels);
        copy.Apply(false, false);
        return copy;
    }

    public static Texture2D Heart => Icon(3, 1);
    public static Texture2D BrokenHeart => Icon(3, 2);
    public static Texture2D Bread => Icon(3, 41);
    public static Texture2D Castle => Icon(3, 62);
    public static Texture2D Skull => Icon(3, 57);
    public static Texture2D Bag => Icon(3, 33);
    public static Texture2D Star => Icon(3, 25);
    public static Texture2D Crown => Icon(3, 63);
    public static Texture2D Ring => Icon(3, 64);
    public static Texture2D Trophy => Icon(1, 53);
    public static Texture2D Pause => Icon(1, 7);
    public static Texture2D Check => Icon(1, 8);
    public static Texture2D Cross => Icon(1, 2);
    public static Texture2D Bow => Icon(3, 11);
    public static Texture2D Sword => Icon(3, 9);
    public static Texture2D Chainmail => Icon(1, 24);
    public static Texture2D Exclamation => Icon(3, 50);
    /// <summary>A texture from the Ranger pack by file name (e.g. "panel", "glyph_dash").</summary>
    public static Texture2D Pack(string name) => Load(RangerPackRoot + name, FilterMode.Bilinear);
    public static Texture2D Glyph(string name) => Pack("glyph_" + name);

    /// <summary>Generated logo art (Tools/make_logo.py), e.g. "wordmark".</summary>
    public static Texture2D Logo(string name) => Load("UI/Logo/" + name, FilterMode.Bilinear);
    public static Texture2D MainMenuWallpaper => Load("UI/Wallpapers/main_menu_wallpaper", FilterMode.Bilinear);
    public static Texture2D VictoryWallpaper => Load("UI/Wallpapers/victory_wallpaper", FilterMode.Bilinear);

    /// <summary>
    /// Icon for an item: a picture of the same 3D model (or block) the item uses on the map, from
    /// PrototypeItemIcons. The bow (never on the map) and the first frame before an icon is
    /// rendered fall back to the pack's pixel icons.
    /// </summary>
    public static Texture2D ItemIcon(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        if (itemId != "ranger_bow")
        {
            var rendered = PrototypeItemIcons.Get(itemId);
            if (rendered != null) return rendered;
        }
        if (PrototypeScrolls.IsScroll(itemId)) return Icon(3, 32);
        return itemId switch
        {
            "ranger_bow" => Bow,
            _ when PrototypePotions.IsPotion(itemId) => PotionIcon(itemId),
            "food" => Bread,
            "berry" => Icon(3, 48),
            "key" => Icon(3, 29),
            "knife" => Icon(3, 10),
            "sword" => Sword,
            "axe" => Icon(1, 18),
            "spear" => Icon(3, 16),
            "cloth_armor" => Icon(3, 36),
            "leather_armor" => Icon(1, 20),
            "mail_armor" => Chainmail,
            _ => null
        };
    }

    /// <summary>Potion icon by its random color (red/blue/green flask) so the icon never reveals the type.</summary>
    private static Texture2D PotionIcon(string itemId)
    {
        var tint = PrototypePotions.Current != null ? PrototypePotions.Current.TintOf(itemId) : Color.red;
        var icon = tint.r >= tint.g && tint.r >= tint.b ? 17 : tint.b >= tint.g ? 18 : 19;
        return Icon(3, icon);
    }

    /// <summary>Faded placeholder shown in an empty equipment slot.</summary>
    public static Texture2D EquipmentPlaceholder(int column) => column switch
    {
        0 => Sword,
        1 => Chainmail,
        2 => ItemIcon(PrototypeWands.Firebolt),
        _ => Ring
    };

    // ---------------- Drawing ----------------

    /// <summary>Virtual screen size after BeginScaledGui; use instead of Screen.width/height.</summary>
    public static float Width { get; private set; } = 1280f;
    public static float Height { get; private set; } = 720f;

    /// <summary>
    /// Scales all following IMGUI drawing (and mouse input) so layouts designed for a
    /// ~800px-tall screen fit small windows and stay readable on large ones.
    /// </summary>
    public static void BeginScaledGui(float referenceHeight = 800f)
    {
        var scale = Mathf.Clamp(Screen.height / referenceHeight, 0.5f, 2f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        Width = Screen.width / scale;
        Height = Screen.height / scale;
    }

    /// <summary>
    /// IMGUI treats colors as linear in a Linear color-space project, so authored
    /// (sRGB) colors are converted here to show as written.
    /// </summary>
    private static Color Ui(Color color)
    {
        var converted = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        converted.a *= GlobalAlpha;
        return converted;
    }

    /// <summary>Multiplies the opacity of everything drawn through the theme (for fade-ins). Reset to 1 after use.</summary>
    public static float GlobalAlpha { get; set; } = 1f;

    public static void Fill(Rect rect, Color color)
    {
        var old = GUI.color;
        GUI.color = Ui(color);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void DrawWallpaper(Rect rect, Texture2D texture, Color fallback)
    {
        Fill(rect, fallback);
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, GlobalAlpha);
        GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop, false);
        GUI.color = old;
    }

    public static void DrawPanel(Rect rect) => DrawNineSlice(rect, Pack("panel"), PanelBorder, Color.white);

    /// <summary>A see-through panel (e.g. the minimap), `alpha` 0..1.</summary>
    public static void DrawPanel(Rect rect, float alpha) => DrawNineSlice(rect, Pack("panel"), PanelBorder, new Color(1f, 1f, 1f, alpha));

    /// <summary>A slimmer iron plate for HUD strips, tags and prompts.</summary>
    public static void DrawPlate(Rect rect, float alpha = 1f) => DrawNineSlice(rect, Pack("plate"), PlateBorder, new Color(1f, 1f, 1f, alpha));

    public static void DrawSlot(Rect rect, bool equipment, bool selected)
    {
        if (selected) DrawGlow(Expand(rect, 14f), new Color(1f, 0.7f, 0.3f, 0.35f));
        DrawNineSlice(rect, Pack(selected ? "slot_selected" : "slot"), SlotBorder, equipment && !selected ? new Color(0.9f, 0.95f, 1f) : Color.white);
    }

    public static void DrawIcon(Rect rect, Texture2D texture, float alpha = 1f)
    {
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * GlobalAlpha);
        GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
        GUI.color = old;
    }

    /// <summary>Iron-and-gold button. Returns true when clicked.</summary>
    public static bool Button(Rect rect, string label, bool selected = false, bool enabled = true) =>
        StyledButton(rect, label, selected, enabled, false, 16);

    /// <summary>The ember call-to-action button (Start, Continue). Returns true when clicked.</summary>
    public static bool PrimaryButton(Rect rect, string label, int fontSize = 22) =>
        StyledButton(rect, label, false, true, true, fontSize);

    private static bool StyledButton(Rect rect, string label, bool selected, bool enabled, bool primary, int fontSize)
    {
        var mouse = Event.current.mousePosition;
        var hovered = enabled && rect.Contains(mouse);
        var pressed = hovered && IsMouseHeld;
        string texture;
        if (!enabled) texture = "button_disabled";
        else if (pressed) texture = "button_pressed";
        else if (primary) texture = hovered ? "button_primary_hover" : "button_primary";
        else texture = hovered || selected ? "button_hover" : "button";

        if (enabled && (hovered || selected || primary))
        {
            var pulse = primary ? 0.25f + 0.12f * Mathf.Sin(Time.realtimeSinceStartup * 3f) : 0f;
            DrawGlow(Expand(rect, 18f), primary ? new Color(1f, 0.45f, 0.15f, (hovered ? 0.45f : 0.2f) + pulse) : new Color(1f, 0.75f, 0.35f, 0.28f));
        }
        var drawRect = pressed ? new Rect(rect.x, rect.y + 2f, rect.width, rect.height) : rect;
        DrawNineSlice(drawRect, Pack(texture), ButtonBorder, Color.white);
        var color = !enabled ? Muted : selected || hovered ? Gold : Parchment;
        Label(drawRect, label, fontSize, color, TextAnchor.MiddleCenter, true);

        if (hovered && Event.current.type == EventType.Repaint) NoteHover(label);
        if (!enabled || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
        PrototypeUISounds.Click();
        return true;
    }

    /// <summary>True while the left mouse button is down (works with the Input System).</summary>
    private static bool IsMouseHeld => UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;

    private static int lastHoverId;
    private static float lastHoverTime = -1f;

    /// <summary>Plays a soft tick when the mouse moves onto a different button.</summary>
    private static void NoteHover(string label)
    {
        var id = label != null ? label.GetHashCode() : 0;
        var now = Time.realtimeSinceStartup;
        if (id != lastHoverId || now - lastHoverTime > 0.15f) PrototypeUISounds.Hover();
        lastHoverId = id;
        lastHoverTime = now;
    }

    /// <summary>Picture button (for the 64×32 main-menu art). Returns true when clicked.</summary>
    public static bool ImageButton(Rect rect, Texture2D texture)
    {
        var hovered = rect.Contains(Event.current.mousePosition);
        var old = GUI.color;
        GUI.color = hovered ? Ui(HoverTint) : Color.white;
        if (texture != null) GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
        GUI.color = old;
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    /// <summary>Soft additive-looking light behind things (hover, embers, the title).</summary>
    public static void DrawGlow(Rect rect, Color color)
    {
        var texture = Pack("glow");
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = Ui(color);
        GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        GUI.color = old;
    }

    /// <summary>Darkens the screen edges.</summary>
    public static void DrawVignette(Rect rect, float alpha = 1f)
    {
        var texture = Pack("vignette");
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * GlobalAlpha);
        GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        GUI.color = old;
    }

    /// <summary>Gold rule with a center diamond, fading at the ends.</summary>
    public static void DrawDivider(Rect rect, float alpha = 1f) => DrawStretched(rect, Pack("divider"), new Color(1f, 1f, 1f, alpha));

    /// <summary>Pointed crimson title ribbon with the text centered on it.</summary>
    public static void DrawBanner(Rect rect, string title, int size = 18)
    {
        DrawThreeSlice(rect, Pack("banner"), BannerBorder);
        Label(rect, title, size, Gold, TextAnchor.MiddleCenter, true);
    }

    /// <summary>Small key cap with a key name (J, K, Shift...).</summary>
    public static void DrawKeyCap(Rect rect, string key)
    {
        DrawNineSlice(rect, Pack("keycap"), KeyCapBorder, Color.white);
        Label(rect, key, key.Length > 1 ? 9 : 12, Parchment, TextAnchor.MiddleCenter, true);
    }

    /// <summary>
    /// Health orb: a glass globe that drains from the top, inside an iron ring. `fraction` 0..1;
    /// `text` is drawn across the middle.
    /// </summary>
    public static void DrawOrb(Rect rect, float fraction, string text, float lowPulse = 0f)
    {
        if (lowPulse > 0f) DrawGlow(Expand(rect, 16f), new Color(1f, 0.1f, 0.05f, lowPulse));
        DrawStretched(rect, Pack("orb_empty"), Color.white);
        fraction = Mathf.Clamp01(fraction);
        var liquid = Pack("orb_health");
        if (liquid != null && fraction > 0f)
        {
            // The globe sits inside the ring: hole radius 96 of 128 texture pixels (plus a 2px lip).
            const float inner = 98f / 128f;
            var top = rect.y + rect.height * (0.5f + inner * (0.5f - fraction));
            // Clip to the part below the liquid's surface; sample only that part of the texture.
            var visible = Rect.MinMaxRect(rect.x, top, rect.xMax, rect.yMax);
            var uv = new Rect(0f, 0f, 1f, (rect.yMax - top) / rect.height);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, GlobalAlpha);
            GUI.DrawTextureWithTexCoords(visible, liquid, uv, true);
            GUI.color = old;
            // A bright surface line, gently sloshing.
            var slosh = Mathf.Sin(Time.realtimeSinceStartup * 2.2f) * 2f;
            var halfChord = rect.width * 0.5f * inner * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - 2f * fraction, 2f)));
            if (fraction < 0.99f && halfChord > 2f)
                DrawGlow(new Rect(rect.center.x - halfChord, top - 5f + slosh, halfChord * 2f, 10f), new Color(1f, 0.55f, 0.45f, 0.55f));
        }
        DrawStretched(rect, Pack("orb_glass"), Color.white);
        DrawStretched(rect, Pack("orb_frame"), Color.white);
        if (!string.IsNullOrEmpty(text)) Label(rect, text, Mathf.RoundToInt(rect.height * 0.13f), Parchment, TextAnchor.MiddleCenter, true);
    }

    public static Rect Expand(Rect rect, float amount) => new(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);

    private static void DrawStretched(Rect rect, Texture2D texture, Color tint)
    {
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * GlobalAlpha);
        GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        GUI.color = old;
    }

    public static void Label(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        var style = GetStyle(size, anchor, bold, wrap);
        SharedContent.text = text;
        style.normal.textColor = new Color(Shadow.r, Shadow.g, Shadow.b, Shadow.a * GlobalAlpha);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 2f, rect.width, rect.height), SharedContent, style);
        style.normal.textColor = Ui(color);
        GUI.Label(rect, SharedContent, style);
    }

    /// <summary>Iron trough with a tinted, shaded fill.</summary>
    public static void DrawBar(Rect rect, float fraction, Color fill)
    {
        DrawNineSlice(rect, Pack("bar_frame"), BarBorder, Color.white);
        DrawBarFill(rect, fraction, fill);
    }

    /// <summary>Just the shaded fill of a DrawBar trough (for layering, e.g. a damage trail under the health).</summary>
    public static void DrawBarFill(Rect rect, float fraction, Color fill)
    {
        var inset = Mathf.Min(3f, rect.height * 0.25f);
        var inner = new Rect(rect.x + inset, rect.y + inset, rect.width - inset * 2f, rect.height - inset * 2f);
        var width = inner.width * Mathf.Clamp01(fraction);
        if (width <= 0f) return;
        var texture = Pack("bar_fill");
        var old = GUI.color;
        GUI.color = Ui(fill);
        if (texture != null) GUI.DrawTexture(new Rect(inner.x, inner.y, width, inner.height), texture, ScaleMode.StretchToFill, true);
        else GUI.DrawTexture(new Rect(inner.x, inner.y, width, inner.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void DrawOutline(Rect rect, Color color, float thickness)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
        Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
        Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    /// <summary>Ranger Carved, the game's own typeface (generated by Tools/make_font.py).</summary>
    private const string FontRoot = "UI/Fonts/";
    /// <summary>The carved face is condensed, so it is set a touch larger than the old default font.</summary>
    private const float FontSizeScale = 1.1f;
    private static Font regularFont, boldFont;
    public static Font RegularFont => regularFont != null ? regularFont : regularFont = Resources.Load<Font>(FontRoot + "RangerCarved-Regular");
    public static Font BoldFont => boldFont != null ? boldFont : boldFont = Resources.Load<Font>(FontRoot + "RangerCarved-Bold");

    private static GUIStyle fieldStyle;

    /// <summary>A one-line text box on a plate (`controlName` lets callers check focus).</summary>
    public static string TextField(Rect rect, string text, int size, string controlName, int maxLength)
    {
        DrawPlate(rect, 1f);
        if (fieldStyle == null || fieldStyle.fontSize != Mathf.RoundToInt(size * FontSizeScale))
        {
            fieldStyle = new GUIStyle(GetStyle(size, TextAnchor.MiddleCenter, true, false));
            fieldStyle.normal.textColor = fieldStyle.focused.textColor = fieldStyle.hover.textColor = Ui(Parchment);
        }
        GUI.SetNextControlName(controlName);
        var inner = new Rect(rect.x + 10f, rect.y + 2f, rect.width - 20f, rect.height - 4f);
        return GUI.TextField(inner, text ?? "", maxLength, fieldStyle);
    }

    private static GUIStyle GetStyle(int size, TextAnchor anchor, bool bold, bool wrap)
    {
        var key = size * 100 + (int)anchor * 4 + (bold ? 2 : 0) + (wrap ? 1 : 0);
        if (Styles.TryGetValue(key, out var style)) return style;
        var font = bold ? BoldFont : RegularFont;
        style = new GUIStyle
        {
            font = font,
            fontSize = font != null ? Mathf.RoundToInt(size * FontSizeScale) : size,
            alignment = anchor,
            fontStyle = font != null ? FontStyle.Normal : bold ? FontStyle.Bold : FontStyle.Normal,
            wordWrap = wrap,
            clipping = TextClipping.Clip
        };
        Styles[key] = style;
        return style;
    }

    /// <summary>
    /// Draws a frame stretched to any size: corners stay a fixed size (border texture pixels at
    /// PackScale), edges and center stretch.
    /// </summary>
    private static void DrawNineSlice(Rect rect, Texture2D texture, int border, Color tint)
    {
        if (texture == null)
        {
            Fill(rect, new Color(0.08f, 0.07f, 0.06f, 0.95f * tint.a));
            return;
        }

        var old = GUI.color;
        GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * GlobalAlpha);
        var b = Mathf.Min(border * PackScale, rect.width * 0.5f, rect.height * 0.5f);
        var w = (float)texture.width;
        var h = (float)texture.height;
        var bu = border / w;
        var bv = border / h;
        float[] xs = { rect.x, rect.x + b, rect.xMax - b, rect.xMax };
        float[] ys = { rect.y, rect.y + b, rect.yMax - b, rect.yMax };
        float[] us = { 0f, bu, 1f - bu, 1f };
        float[] vs = { 1f, 1f - bv, bv, 0f }; // rows counted from the top; UVs from the bottom
        for (var row = 0; row < 3; row++)
        for (var col = 0; col < 3; col++)
        {
            var dest = Rect.MinMaxRect(xs[col], ys[row], xs[col + 1], ys[row + 1]);
            if (dest.width <= 0f || dest.height <= 0f) continue;
            var uv = Rect.MinMaxRect(us[col], vs[row + 1], us[col + 1], vs[row]);
            GUI.DrawTextureWithTexCoords(dest, texture, uv, true);
        }
        GUI.color = old;
    }

    /// <summary>Horizontal 3-slice (ends fixed, middle stretched) for the title banner.</summary>
    private static void DrawThreeSlice(Rect rect, Texture2D texture, int border)
    {
        if (texture == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, GlobalAlpha);
        var b = Mathf.Min(border * rect.height / texture.height, rect.width * 0.5f);
        var bu = (float)border / texture.width;
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, b, rect.height), texture, new Rect(0f, 0f, bu, 1f), true);
        GUI.DrawTextureWithTexCoords(new Rect(rect.x + b, rect.y, rect.width - b * 2f, rect.height), texture, new Rect(bu, 0f, 1f - bu * 2f, 1f), true);
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - b, rect.y, b, rect.height), texture, new Rect(1f - bu, 0f, bu, 1f), true);
        GUI.color = old;
    }
}
