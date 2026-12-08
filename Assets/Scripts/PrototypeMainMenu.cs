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

    private enum MenuView { Main, GamesInProgress, ConfirmDelete, Leaderboards, Settings, HowToPlay }

    private MenuView view = MenuView.Main;
    private readonly PrototypeSaveData[] savedGames = new PrototypeSaveData[PrototypeSaveSystem.SlotCount];
    private int deleteSlot = -1;

    /// <summary>Switches panel; opening any panel other than the title screen plays the menu clap.</summary>
    private void Open(MenuView next)
    {
        if (Application.isPlaying && next != view && next != MenuView.Main) PrototypeSfx.MenuOpen();
        view = next;
    }

    private void OnGUI()
    {
        PrototypeUITheme.BeginScaledGui();
        var fullScreen = new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height);
        PrototypeUITheme.DrawWallpaper(fullScreen, PrototypeUITheme.MainMenuWallpaper, new Color(0.05f, 0.04f, 0.05f));
        if (view != MenuView.Main) PrototypeUITheme.Fill(fullScreen, new Color(0.02f, 0.02f, 0.03f, 0.35f));
        switch (view)
        {
            case MenuView.Main: DrawMain(); break;
            case MenuView.GamesInProgress: DrawGamesInProgress(); break;
            case MenuView.ConfirmDelete: DrawConfirmDelete(); break;
            case MenuView.Leaderboards: DrawLeaderboards(); break;
            case MenuView.Settings: DrawSettings(); break;
            case MenuView.HowToPlay: PrototypeHowToPlay.Draw(() => Open(MenuView.Main)); break;
        }
    }

    private static Rect Panel(float width, float height, string title, Texture2D icon = null)
    {
        var rect = new Rect((PrototypeUITheme.Width - width) * 0.5f, (PrototypeUITheme.Height - height) * 0.5f, width, height);
        PrototypeUITheme.DrawPanel(rect);
        if (icon != null) PrototypeUITheme.DrawIcon(new Rect(rect.x + 26f, rect.y + 24f, 36f, 36f), icon);
        PrototypeUITheme.Label(new Rect(rect.x, rect.y + 22f, rect.width, 40f), title, 24, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
        return rect;
    }

    private void DrawMain()
    {
        const float width = 440f;
        const float height = 580f;
        // Right side of the screen; centered when the screen is too narrow to leave room for the art.
        var x = Mathf.Max(PrototypeUITheme.Width - width - mainPanelRightMargin, (PrototypeUITheme.Width - width) * 0.5f);
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));

        PrototypeUITheme.DrawIcon(new Rect(x + 28f, y + 30f, 48f, 48f), PrototypeUITheme.Bow);
        PrototypeUITheme.DrawIcon(new Rect(x + width - 76f, y + 30f, 48f, 48f), PrototypeUITheme.Sword);
        PrototypeUITheme.Label(new Rect(x, y + 26f, width, 52f), "DungeonRanger", 34, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
        PrototypeUITheme.Label(new Rect(x, y + 80f, width, 26f), "Descend. Survive. Claim the Amulet.", 14, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);

        // Main-menu art is 64x32; drawn at whole-number scales to stay crisp.
        if (PrototypeUITheme.ImageButton(new Rect(x + width * 0.5f - 128f, y + 116f, 256f, 128f), PrototypeUITheme.MenuButton(16)))
        {
            LoadSlots();
            Open(MenuView.GamesInProgress);
        }
        if (PrototypeUITheme.Button(new Rect(x + 70f, y + 256f, width - 140f, 48f), "How to Play")) Open(MenuView.HowToPlay);
        if (PrototypeUITheme.Button(new Rect(x + 70f, y + 314f, width - 140f, 48f), "Leaderboards")) Open(MenuView.Leaderboards);
        if (PrototypeUITheme.Button(new Rect(x + 70f, y + 372f, width - 140f, 48f), "Settings")) Open(MenuView.Settings);
        if (PrototypeUITheme.ImageButton(new Rect(x + width * 0.5f - 96f, y + 436f, 192f, 96f), PrototypeUITheme.MenuButton(13)))
            Application.Quit();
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
                var floorText = save.Floor >= 5 ? "Floor 5 (Goo)" : $"Floor {save.Floor}";
                var main = new Rect(slot.x, slot.y, slot.width - 120f, slot.height);
                PrototypeUITheme.DrawSlot(main, false, main.Contains(Event.current.mousePosition));
                PrototypeUITheme.DrawIcon(new Rect(main.x + 14f, main.y + 18f, 44f, 44f), PrototypeUITheme.Bow);
                PrototypeUITheme.Label(new Rect(main.x + 70f, main.y + 8f, main.width - 80f, 28f), $"Slot {i + 1}:  Continue  -  {floorText}", 16, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(main.x + 70f, main.y + 34f, main.width - 80f, 22f), $"Level {save.Level}   Score {save.Score}   {PrototypeLeaderboard.FormatTime(save.ElapsedSeconds)}", 13, PrototypeUITheme.Parchment);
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
                if (PrototypeUITheme.Button(new Rect(slot.xMax - 180f, slot.y + 18f, 168f, 48f), "New Game")) StartNewGame(i);
            }
            y += slotHeight + 14f;
        }

        if (PrototypeUITheme.Button(new Rect(x, y + 10f, width, 48f), "Back")) Open(MenuView.Main);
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
        var panel = Panel(520f, 190f + rows * 30f, "Leaderboards", PrototypeUITheme.Trophy);
        var x = panel.x + 36f;
        var y = panel.y + 74f;
        if (entries.Count == 0)
            PrototypeUITheme.Label(new Rect(x, y, panel.width - 72f, 30f), "No runs recorded yet.", 15, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
        else
        {
            PrototypeUITheme.Label(new Rect(x, y, 40f, 24f), "#", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 40f, y, 90f, 24f), "Score", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 130f, y, 110f, 24f), "Result", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 240f, y, 70f, 24f), "Time", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(x + 310f, y, 140f, 24f), "Date", 13, PrototypeUITheme.Muted);
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var rowY = y + 26f + i * 30f;
                var color = i == 0 ? PrototypeUITheme.Gold : PrototypeUITheme.Parchment;
                PrototypeUITheme.Label(new Rect(x, rowY, 40f, 28f), (i + 1).ToString(), 15, color, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(x + 40f, rowY, 90f, 28f), e.Score.ToString(), 15, color, TextAnchor.MiddleLeft, true);
                PrototypeUITheme.Label(new Rect(x + 130f, rowY, 110f, 28f), e.Victory ? "Victory" : $"Floor {e.Floor}", 14, e.Victory ? PrototypeUITheme.Gold : PrototypeUITheme.Parchment);
                PrototypeUITheme.Label(new Rect(x + 240f, rowY, 70f, 28f), PrototypeLeaderboard.FormatTime(e.Seconds), 14, PrototypeUITheme.Parchment);
                PrototypeUITheme.Label(new Rect(x + 310f, rowY, 140f, 28f), e.DateText, 13, PrototypeUITheme.Muted);
            }
        }
        if (PrototypeUITheme.Button(new Rect(panel.x + 40f, panel.yMax - 72f, panel.width - 80f, 48f), "Back")) Open(MenuView.Main);
    }

    private void DrawSettings()
    {
        var panel = Panel(460f, 440f, "Settings", PrototypeUITheme.Icon(1, 3));
        var x = panel.x + 40f;
        var width = panel.width - 80f;
        PrototypeSettingsUI.SoundSlider(x, panel.y + 80f, width);
        if (PrototypeUITheme.Button(new Rect(x, panel.y + 152f, width, 46f), PrototypeSettings.Fullscreen ? "Fullscreen: On" : "Fullscreen: Off")
            && Application.isPlaying)
            PrototypeSettings.SetFullscreen(!PrototypeSettings.Fullscreen);
        PrototypeSettingsUI.ScreenShakeButton(new Rect(x, panel.y + 210f, width, 46f));
        PrototypeSettingsUI.BattleTextButton(new Rect(x, panel.y + 268f, width, 46f));
        if (PrototypeUITheme.Button(new Rect(x, panel.y + 358f, width, 46f), "Back")) Open(MenuView.Main);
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
