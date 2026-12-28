using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple title screen for the playable prototype. Runs in edit mode too, so the Showcase
/// scene shows it in the Game view without pressing Play; outside Play mode it can be browsed
/// but starting, deleting and changing settings do nothing.
/// </summary>
[ExecuteAlways]
public sealed class PrototypeMainMenu : MonoBehaviour
{
    /// <summary>Gap between the title panel and the right edge, so the wallpaper art shows on the left.</summary>
    [SerializeField] private float mainPanelRightMargin = 80f;
    [Tooltip("Space kept between the title logo and each side of the title panel.")]
    [SerializeField] private float logoSideMargin = 34f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHandler()
    {
        SceneManager.sceneLoaded -= CreateMenu;
        SceneManager.sceneLoaded += CreateMenu;
    }

    private static void CreateMenu(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainMenu") return;
        Time.timeScale = 1f;
        new GameObject("MainMenuUI").AddComponent<PrototypeMainMenu>();
    }

    private enum MenuView { Main, GamesInProgress, ChooseClass, ConfirmDelete, Leaderboards, Settings, HowToPlay }

    private MenuView view = MenuView.Main;
    private readonly PrototypeSaveData[] savedGames = new PrototypeSaveData[PrototypeSaveSystem.SlotCount];
    private int deleteSlot = -1;
    private int newGameSlot;

    /// <summary>When the current panel opened (it slides and fades in from then).</summary>
    private static float viewOpenedAt = -10f;
    private const float PanelIntroSeconds = 0.45f;

    private static float Now => Time.realtimeSinceStartup;

    /// <summary>Switches panel; opening any panel other than the title screen plays the menu clap.</summary>
    private void Open(MenuView next)
    {
        if (Application.isPlaying && next != view && next != MenuView.Main) PrototypeSfx.MenuOpen();
        if (next != view) viewOpenedAt = Now;
        view = next;
    }

    private void Start() => viewOpenedAt = Now;

    /// <summary>0..1 ease-out progress of the panel intro, `delay` seconds after the panel opened.</summary>
    private static float Intro(float delay = 0f)
    {
        if (!Application.isPlaying) return 1f;
        var t = Mathf.Clamp01((Now - viewOpenedAt - delay) / PanelIntroSeconds);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }

    private void OnGUI()
    {
        PrototypeUITheme.BeginScaledGui();
        var fullScreen = new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height);
        PrototypeMenuBackdrop.Draw(fullScreen, PrototypeUITheme.MainMenuWallpaper, Now);
        if (view != MenuView.Main) PrototypeUITheme.Fill(fullScreen, new Color(0.02f, 0.02f, 0.03f, 0.45f * Intro()));
        PrototypeUITheme.Label(new Rect(16f, PrototypeUITheme.Height - 30f, 300f, 22f), "v" + Application.version, 12, PrototypeUITheme.Muted);
        // Sub-panels fade in; the title panel animates its own parts.
        if (view != MenuView.Main) PrototypeUITheme.GlobalAlpha = Intro();
        switch (view)
        {
            case MenuView.Main: DrawMain(); break;
            case MenuView.GamesInProgress: DrawGamesInProgress(); break;
            case MenuView.ChooseClass: DrawChooseClass(); break;
            case MenuView.ConfirmDelete: DrawConfirmDelete(); break;
            case MenuView.Leaderboards: DrawLeaderboards(); break;
            case MenuView.Settings: DrawSettings(); break;
            case MenuView.HowToPlay: PrototypeHowToPlay.Draw(() => Open(MenuView.Main)); break;
        }
        PrototypeUITheme.GlobalAlpha = 1f;
    }

    private static Rect Panel(float width, float height, string title, Texture2D icon = null)
    {
        // Rises into place as it fades in.
        var rise = (1f - Intro()) * 24f;
        var rect = new Rect((PrototypeUITheme.Width - width) * 0.5f, (PrototypeUITheme.Height - height) * 0.5f + rise, width, height);
        PrototypeUITheme.DrawGlow(PrototypeUITheme.Expand(rect, 60f), new Color(0f, 0f, 0f, 0.55f));
        PrototypeUITheme.DrawPanel(rect);
        var banner = new Rect(rect.center.x - Mathf.Min(170f, width * 0.5f - 20f), rect.y - 14f, Mathf.Min(340f, width - 40f), 48f);
        PrototypeUITheme.DrawBanner(banner, title, 22);
        // `icon` is kept for callers; the banner carries the title now.
        return rect;
    }

    private void DrawMain()
    {
        const float width = 480f;
        const float height = 560f;
        // Right side of the screen (so the art shows); centered when the screen is too narrow.
        var restX = Mathf.Max(PrototypeUITheme.Width - width - mainPanelRightMargin, (PrototypeUITheme.Width - width) * 0.5f);
        var intro = Intro();
        var x = restX + (1f - intro) * 140f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        var panel = new Rect(x, y, width, height);

        PrototypeUITheme.GlobalAlpha = intro;
        PrototypeUITheme.DrawGlow(PrototypeUITheme.Expand(panel, 70f), new Color(0f, 0f, 0f, 0.6f));
        PrototypeUITheme.DrawPanel(panel);

        // Title with a slow gold gleam sweeping behind it.
        var titleRect = new Rect(x, y + 26f, width, 56f);
        var sweep = Mathf.Repeat(Now * 0.25f, 1.6f) - 0.3f;
        PrototypeUITheme.DrawGlow(new Rect(x + width * sweep - 80f, titleRect.y - 10f, 160f, 76f), new Color(1f, 0.8f, 0.4f, 0.22f));
        PrototypeUITheme.DrawGlow(new Rect(x + 40f, titleRect.y - 20f, width - 80f, 96f), new Color(1f, 0.6f, 0.25f, 0.12f + 0.04f * Mathf.Sin(Now * 1.7f)));
        var wordmark = PrototypeUITheme.Logo("wordmark");
        if (wordmark != null)
        {
            // Forged wordmark inside the panel's iron frame, breathing slightly (never past logoSideMargin).
            var logoWidth = (width - logoSideMargin * 2f) * (0.988f + 0.012f * Mathf.Sin(Now * 1.3f));
            var logoHeight = logoWidth * wordmark.height / wordmark.width;
            var oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, intro);
            GUI.DrawTexture(new Rect(titleRect.center.x - logoWidth * 0.5f, titleRect.center.y - logoHeight * 0.5f - 4f, logoWidth, logoHeight), wordmark, ScaleMode.StretchToFill, true);
            GUI.color = oldColor;
        }
        else PrototypeUITheme.Label(titleRect, "DungeonRanger", 40, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
        PrototypeUITheme.DrawDivider(new Rect(x + 50f, y + 102f, width - 100f, 12f));
        PrototypeUITheme.Label(new Rect(x, y + 114f, width, 24f), "Descend. Survive. Claim the Amulet.", 14, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
        PrototypeUITheme.GlobalAlpha = 1f;

        // Buttons slide in one after another.
        var buttonX = x + 60f;
        var buttonWidth = width - 120f;
        if (MenuButton(0, new Rect(buttonX - 10f, y + 156f, buttonWidth + 20f, 64f), "Start", true))
        {
            LoadSlots();
            Open(MenuView.GamesInProgress);
        }
        if (MenuButton(1, new Rect(buttonX, y + 244f, buttonWidth, 50f), "How to Play")) Open(MenuView.HowToPlay);
        if (MenuButton(2, new Rect(buttonX, y + 304f, buttonWidth, 50f), "Leaderboards")) Open(MenuView.Leaderboards);
        if (MenuButton(3, new Rect(buttonX, y + 364f, buttonWidth, 50f), "Settings")) Open(MenuView.Settings);
        PrototypeUITheme.GlobalAlpha = intro;
        PrototypeUITheme.DrawDivider(new Rect(x + 90f, y + 432f, width - 180f, 10f), 0.6f);
        PrototypeUITheme.GlobalAlpha = 1f;
        if (MenuButton(4, new Rect(buttonX + 50f, y + 456f, buttonWidth - 100f, 44f), "Exit") && Application.isPlaying)
            Application.Quit();
    }

    /// <summary>A title-screen button that slides in (staggered by `order`) and nudges right on hover.</summary>
    private static bool MenuButton(int order, Rect rect, string label, bool primary = false)
    {
        var intro = Intro(0.12f + order * 0.07f);
        PrototypeUITheme.GlobalAlpha = intro;
        rect.x += (1f - intro) * 60f;
        if (rect.Contains(Event.current.mousePosition) && intro >= 1f) rect.x += 5f;
        var clicked = primary ? PrototypeUITheme.PrimaryButton(rect, label, 24) : PrototypeUITheme.Button(rect, label);
        PrototypeUITheme.GlobalAlpha = 1f;
        return clicked && intro >= 1f;
    }

    private void LoadSlots()
    {
        for (var i = 0; i < savedGames.Length; i++) savedGames[i] = PrototypeSaveSystem.Load(i);
    }

    /// <summary>Three save slots: continue or delete a saved run, or start a new game in an empty slot.</summary>
    private void DrawGamesInProgress()
    {
        const float slotHeight = 84f;
        var panel = Panel(540f, 150f + PrototypeSaveSystem.SlotCount * (slotHeight + 14f) + 60f, "Games in Progress", PrototypeUITheme.Castle);
        var x = panel.x + 36f;
        var width = panel.width - 72f;
        var y = panel.y + 80f;

        for (var i = 0; i < savedGames.Length; i++)
        {
            var save = savedGames[i];
            var slot = new Rect(x, y, width, slotHeight);
            if (save != null)
            {
                var played = save.LastPlayedLocal;
                var playedText = played == System.DateTime.MinValue ? "unknown" : played.ToString("MMM d, yyyy  h:mm tt");
                var floorText = PrototypeRegions.Label(Mathf.Max(1, save.Floor));
                var heroName = PrototypeHeroClasses.Of(save.HeroClass).Name;
                var main = new Rect(slot.x, slot.y, slot.width - 120f, slot.height);
                PrototypeUITheme.DrawSlot(main, false, main.Contains(Event.current.mousePosition));
                PrototypeUITheme.DrawIcon(new Rect(main.x + 14f, main.y + 18f, 44f, 44f), PrototypeUITheme.Bow);
                PrototypeUITheme.Label(new Rect(main.x + 70f, main.y + 8f, main.width - 80f, 28f), $"Slot {i + 1}:  Continue  -  {floorText}", 16, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(main.x + 70f, main.y + 34f, main.width - 80f, 22f), $"{heroName}   Level {save.Level}   Score {save.Score}   {PrototypeLeaderboard.FormatTime(save.ElapsedSeconds)}", 13, PrototypeUITheme.Parchment);
                PrototypeUITheme.Label(new Rect(main.x + 70f, main.y + 56f, main.width - 80f, 20f), $"Last played: {playedText}", 12, PrototypeUITheme.Muted);
                if (GUI.Button(main, GUIContent.none, GUIStyle.none) && Application.isPlaying)
                {
                    PrototypeSaveSystem.ActiveSlot = i;
                    PrototypeSaveSystem.RequestContinue(save);
                    StartGameplay();
                }
                if (PrototypeUITheme.Button(new Rect(slot.xMax - 108f, slot.y + 18f, 108f, 48f), "Delete"))
                {
                    deleteSlot = i;
                    Open(MenuView.ConfirmDelete);
                }
            }
            else
            {
                PrototypeUITheme.DrawSlot(slot, false, false);
                PrototypeUITheme.Label(new Rect(slot.x + 20f, slot.y, 200f, slot.height), $"Slot {i + 1}:  Empty", 16, PrototypeUITheme.Muted, TextAnchor.MiddleLeft, true);
                if (PrototypeUITheme.Button(new Rect(slot.xMax - 180f, slot.y + 18f, 168f, 48f), "New Game"))
                {
                    newGameSlot = i;
                    Open(MenuView.ChooseClass);
                }
            }
            y += slotHeight + 14f;
        }

        if (PrototypeUITheme.Button(new Rect(x, y + 10f, width, 48f), "Back")) Open(MenuView.Main);
    }

    /// <summary>Four class cards; picking one starts the run.</summary>
    private void DrawChooseClass()
    {
        const float cardWidth = 250f;
        const float cardHeight = 360f;
        const float gap = 14f;
        var count = PrototypeHeroClasses.Count;
        var panel = Panel(count * cardWidth + (count - 1) * gap + 72f, cardHeight + 180f, "Choose Your Hero");
        for (var i = 0; i < count; i++)
        {
            var info = PrototypeHeroClasses.Of(i);
            var card = new Rect(panel.x + 36f + i * (cardWidth + gap), panel.y + 60f, cardWidth, cardHeight);
            PrototypeUITheme.DrawSlot(card, false, card.Contains(Event.current.mousePosition));
            PrototypeUITheme.DrawIcon(new Rect(card.center.x - 28f, card.y + 20f, 56f, 56f), info.MenuIcon);
            PrototypeUITheme.Label(new Rect(card.x, card.y + 82f, card.width, 34f), info.Name, 24, info.Color, TextAnchor.MiddleCenter, true);
            PrototypeUITheme.Label(new Rect(card.x + 12f, card.y + 114f, card.width - 24f, 22f), info.Motto, 13, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
            PrototypeUITheme.Label(new Rect(card.x + 12f, card.y + 138f, card.width - 24f, 22f), $"Health {info.Health}   Strength {info.Strength}", 14, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
            for (var p = 0; p < info.Perks.Length; p++)
                PrototypeUITheme.Label(new Rect(card.x + 18f, card.y + 168f + p * 44f, card.width - 36f, 42f), info.Perks[p], 13, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);
            if (PrototypeUITheme.Button(new Rect(card.x + 24f, card.yMax - 56f, card.width - 48f, 42f), "Play") && Application.isPlaying)
            {
                PrototypeHero.Selected = info.Class;
                StartNewGame(newGameSlot);
            }
        }
        if (PrototypeUITheme.Button(new Rect(panel.center.x - 150f, panel.yMax - 76f, 300f, 48f), "Back")) Open(MenuView.GamesInProgress);
    }

    private void DrawConfirmDelete()
    {
        var panel = Panel(460f, 260f, "Delete Game", PrototypeUITheme.Exclamation);
        PrototypeUITheme.Label(new Rect(panel.x + 36f, panel.y + 76f, panel.width - 72f, 56f),
            $"Delete the game in Slot {deleteSlot + 1}? This cannot be undone.", 15, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter, false, true);
        if (PrototypeUITheme.Button(new Rect(panel.x + 36f, panel.y + 160f, 180f, 48f), "Delete"))
        {
            if (Application.isPlaying) PrototypeSaveSystem.Delete(deleteSlot);
            LoadSlots();
            Open(MenuView.GamesInProgress);
        }
        if (PrototypeUITheme.Button(new Rect(panel.xMax - 216f, panel.y + 160f, 180f, 48f), "Cancel")) Open(MenuView.GamesInProgress);
    }

    private void DrawLeaderboards()
    {
        var entries = PrototypeLeaderboard.Entries;
        var rows = Mathf.Max(1, entries.Count);
        var panel = Panel(660f, 190f + rows * 30f, "Leaderboards", PrototypeUITheme.Trophy);
        var x = panel.x + 36f;
        var y = panel.y + 74f;
        if (entries.Count == 0)
            PrototypeUITheme.Label(new Rect(x, y, panel.width - 72f, 30f), "No runs recorded yet.", 15, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
        else
        {
            PrototypeUITheme.Label(new Rect(x, y, 40f, 24f), "#", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 40f, y, 150f, 24f), "Name", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 190f, y, 80f, 24f), "Score", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 270f, y, 100f, 24f), "Result", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 370f, y, 70f, 24f), "Time", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 440f, y, 140f, 24f), "Date", 13, PrototypeUITheme.Muted);
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var rowY = y + 26f + i * 30f;
                var color = i == 0 ? PrototypeUITheme.Gold : PrototypeUITheme.Parchment;
                PrototypeUITheme.Label(new Rect(x, rowY, 40f, 28f), (i + 1).ToString(), 15, color, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(x + 40f, rowY, 150f, 28f), e.DisplayName, 15, color, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(x + 190f, rowY, 80f, 28f), e.Score.ToString(), 15, color, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(x + 270f, rowY, 100f, 28f), e.Victory ? "Victory" : $"Floor {e.Floor}", 14, e.Victory ? PrototypeUITheme.Gold : PrototypeUITheme.Parchment);
                PrototypeUITheme.Label(new Rect(x + 370f, rowY, 70f, 28f), PrototypeLeaderboard.FormatTime(e.Seconds), 14, PrototypeUITheme.Parchment);
                PrototypeUITheme.Label(new Rect(x + 440f, rowY, 140f, 28f), e.DateText, 13, PrototypeUITheme.Muted);
            }
        }
        if (PrototypeUITheme.Button(new Rect(panel.x + 40f, panel.yMax - 72f, panel.width - 80f, 48f), "Back")) Open(MenuView.Main);
    }

    private void DrawSettings()
    {
        var panel = Panel(460f, 498f, "Settings", PrototypeUITheme.Icon(1, 3));
        var x = panel.x + 40f;
        var width = panel.width - 80f;
        PrototypeSettingsUI.SoundSlider(x, panel.y + 80f, width);
        if (PrototypeUITheme.Button(new Rect(x, panel.y + 152f, width, 46f), PrototypeSettings.Fullscreen ? "Fullscreen: On" : "Fullscreen: Off")
            && Application.isPlaying)
            PrototypeSettings.SetFullscreen(!PrototypeSettings.Fullscreen);
        PrototypeSettingsUI.ScreenShakeButton(new Rect(x, panel.y + 210f, width, 46f));
        PrototypeSettingsUI.BattleTextButton(new Rect(x, panel.y + 268f, width, 46f));
        PrototypeSettingsUI.GraphicsButton(new Rect(x, panel.y + 326f, width, 46f));
        if (PrototypeUITheme.Button(new Rect(x, panel.y + 416f, width, 46f), "Back")) Open(MenuView.Main);
    }

    private static void StartNewGame(int slot)
    {
        if (!Application.isPlaying) return;
        PrototypeSaveSystem.ActiveSlot = slot;
        PrototypeSaveSystem.Delete(slot);
        PrototypeSaveSystem.RequestContinue(null);
        StartGameplay();
    }

    private static void StartGameplay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("DungeonGameplay");
    }
}
