using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Prototype HUD, inventory, and pause menu. Uses immediate-mode GUI drawn with
/// the "Ranger's Iron" pack through PrototypeUITheme. HUD layout (action-RPG style): a health
/// orb and an action console at the bottom (level banner, J/K/L/Shift abilities with cooldowns,
/// I/O/Esc shortcuts, experience bar), the minimap with a floor/score/time/keys strip in the top
/// right, and status tags in the top left.
/// </summary>
[DefaultExecutionOrder(-100)]
public sealed class PrototypeGameUI : MonoBehaviour
{
    private static readonly string[] EquipmentLabels =
    {
        "Weapon",
        "Armor",
        "Wand",
        "Ring"
    };

    private PrototypePlayerStats stats;
    private PrototypeInventory inventory;
    private PrototypeHunger hunger;
    private PrototypePlayerInteraction interaction;
    private PrototypeScrolls scrolls;
    private PrototypeDungeonRun run;
    private PrototypeCombat combat;
    private PrototypeWandUser wandUser;
    private PrototypePlayerMovement movement;
    private PrototypeTalents talentsComponent;
    private PrototypeHero hero;
    private PrototypeGold purse;
    private int inventoryCursor;
    private int actionCursor;
    private bool itemActionsOpen;
    // Inventory results are logged; prompts asking for a confirm or a target are not.
    private string inventoryMessage
    {
        get => inventoryMessageText;
        set
        {
            inventoryMessageText = value;
            if (value != null && !value.Contains("Press J") && !value.StartsWith("Select")) PrototypeGameLog.Add(value);
        }
    }
    private string inventoryMessageText;
    private int targetingScroll = -1;
    private static string noticeText;
    private static float noticeUntil;

    /// <summary>Shows a short message above the interaction prompt (uses unscaled time).</summary>
    public static void ShowNotice(string text, float seconds = 2.5f)
    {
        noticeText = text;
        PrototypeGameLog.Add(text);
        noticeUntil = Time.unscaledTime + seconds;
    }

    public static bool IsInventoryOpen { get; private set; }
    public static bool IsPauseMenuOpen { get; private set; }
    public static bool IsTalentsOpen { get; private set; }
    public static bool IsGamePaused => IsInventoryOpen || IsPauseMenuOpen || IsTalentsOpen || PrototypeShopPanel.IsOpen || PrototypeDialogue.IsOpen || PrototypeBossIntro.IsPlaying;
    private int talentCursor;

    public void Initialize(GameObject player)
    {
        stats = player.GetComponent<PrototypePlayerStats>();
        inventory = player.GetComponent<PrototypeInventory>();
        hunger = player.GetComponent<PrototypeHunger>();
        interaction = player.GetComponent<PrototypePlayerInteraction>();
        scrolls = player.GetComponent<PrototypeScrolls>();
        targetingScroll = -1;
        run = GetComponent<PrototypeDungeonRun>();
        combat = player.GetComponent<PrototypeCombat>();
        wandUser = player.GetComponent<PrototypeWandUser>();
        movement = player.GetComponent<PrototypePlayerMovement>();
        talentsComponent = player.GetComponent<PrototypeTalents>();
        hero = player.GetComponent<PrototypeHero>();
        purse = player.GetComponent<PrototypeGold>();
    }

    // Hidden log: shown/hidden by pressing E five times in a row.
    private const int CombatLogPresses = 5;
    private const int CombatLogLines = 12;
    private int combatLogKeyCount;
    private bool showCombatLog;
    private bool pauseHowToPlay;

    private void HandleCombatLogToggle(Keyboard keyboard)
    {
        if (!keyboard.anyKey.wasPressedThisFrame) return;
        if (!keyboard.eKey.wasPressedThisFrame)
        {
            combatLogKeyCount = 0;
            return;
        }
        if (++combatLogKeyCount < CombatLogPresses) return;
        combatLogKeyCount = 0;
        showCombatLog = !showCombatLog;
        if (showCombatLog) PrototypeSfx.MenuOpen();
        ShowNotice(showCombatLog ? "Log shown." : "Log hidden.");
    }

    private void DrawCombatLog()
    {
        var entries = PrototypeGameLog.Entries;
        const float lineHeight = 18f;
        var count = Mathf.Min(CombatLogLines, entries.Count);
        // Bottom right, clear of the action console.
        var rect = new Rect(PrototypeUITheme.Width - 376f, PrototypeUITheme.Height - 160f - lineHeight * CombatLogLines, 360f, lineHeight * CombatLogLines + 52f);
        PrototypeUITheme.DrawPanel(rect);
        PrototypeUITheme.Label(new Rect(rect.x + 16f, rect.y + 8f, rect.width - 32f, 22f), "Log", 14, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        if (count == 0)
            PrototypeUITheme.Label(new Rect(rect.x + 16f, rect.y + 34f, rect.width - 32f, lineHeight), "Nothing yet.", 12, PrototypeUITheme.Muted);
        for (var i = 0; i < count; i++)
        {
            var text = entries[entries.Count - count + i];
            PrototypeUITheme.Label(new Rect(rect.x + 16f, rect.y + 34f + i * lineHeight, rect.width - 32f, lineHeight), text, 12,
                i == count - 1 ? PrototypeUITheme.Parchment : PrototypeUITheme.Muted);
        }
    }

    private void Update()
    {
        // The boss intro owns the keyboard (Space/Enter/Esc skip it) and hides the HUD.
        if (Keyboard.current == null || PrototypeBossIntro.IsPlaying) return;
        if (PrototypeShopPanel.IsOpen) { PrototypeShopPanel.HandleInput(Keyboard.current); return; }
        if (PrototypeDialogue.IsOpen) { PrototypeDialogue.HandleInput(Keyboard.current); return; }
        HandleCombatLogToggle(Keyboard.current);

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsTalentsOpen)
            {
                IsTalentsOpen = false;
                ApplyPause();
            }
            else if (IsInventoryOpen && targetingScroll >= 0)
            {
                inventoryCursor = targetingScroll;
                targetingScroll = -1;
                inventoryMessage = "Scroll use canceled.";
            }
            else if (IsInventoryOpen && itemActionsOpen)
            {
                itemActionsOpen = false;
                inventoryMessage = null;
            }
            else if (IsPauseMenuOpen && pauseHowToPlay)
                pauseHowToPlay = false;
            else if (IsPauseMenuOpen)
                ResumeGame();
            else if (IsInventoryOpen)
            {
                // Esc on the inventory grid closes it and resumes play.
                IsInventoryOpen = false;
                inventoryMessage = null;
                ApplyPause();
            }
            else
            {
                IsInventoryOpen = false;
                itemActionsOpen = false;
                IsPauseMenuOpen = true;
                pauseHowToPlay = false;
                PrototypeSfx.MenuOpen();
                ApplyPause();
            }
        }
        else if (!IsPauseMenuOpen && !IsInventoryOpen && stats != null && !stats.IsDead && Keyboard.current.oKey.wasPressedThisFrame)
        {
            IsTalentsOpen = !IsTalentsOpen;
            if (IsTalentsOpen) PrototypeSfx.MenuOpen();
            ApplyPause();
        }
        else if (IsTalentsOpen)
        {
            HandleTalentInput();
        }
        else if (!IsPauseMenuOpen && stats != null && !stats.IsDead && Keyboard.current.iKey.wasPressedThisFrame)
        {
            IsInventoryOpen = !IsInventoryOpen;
            if (IsInventoryOpen) PrototypeSfx.MenuOpen();
            itemActionsOpen = false;
            targetingScroll = -1;
            inventoryMessage = null;
            ApplyPause();
        }
        else if (IsInventoryOpen)
        {
            HandleInventoryInput();
        }

        if (stats != null && stats.IsDead && !PrototypeNameEntry.IsTyping && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartRun();
        }
    }

    private void HandleInventoryInput()
    {
        var keyboard = Keyboard.current;
        var left = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
        var right = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
        var up = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
        var down = keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;

        if (itemActionsOpen)
        {
            var count = ActionsFor(inventory.GetSlot(inventoryCursor), inventoryCursor).Count;
            if (count > 0)
            {
                if (up || left) actionCursor = Mathf.Max(0, actionCursor - 1);
                if (down || right) actionCursor = Mathf.Min(count - 1, actionCursor + 1);
                if (keyboard.jKey.wasPressedThisFrame) ExecuteItemAction();
            }
            return;
        }

        if (left && inventoryCursor % 4 > 0) inventoryCursor--;
        if (right && inventoryCursor % 4 < 3) inventoryCursor++;
        if (up && inventoryCursor >= 4) inventoryCursor -= 4;
        if (down && inventoryCursor < PrototypeInventory.SlotCount - 4) inventoryCursor += 4;
        if (keyboard.jKey.wasPressedThisFrame && inventory.GetSlot(inventoryCursor) != null)
        {
            if (targetingScroll >= 0) SelectScrollTarget(inventoryCursor);
            else OpenItemActions(inventoryCursor);
        }
    }

    private void OpenItemActions(int index)
    {
        inventoryCursor = index;
        actionCursor = 0;
        itemActionsOpen = true;
        PrototypeSfx.MenuOpen();
        inventoryMessage = null;
    }

    private void OnGUI()
    {
        if (stats == null)
        {
            return;
        }

        if (PrototypeBossIntro.IsPlaying) return;
        PrototypeUITheme.BeginScaledGui();
        DrawHud();
        if (!IsGamePaused && !stats.IsDead) PrototypeCooldownBars.Draw(stats.gameObject);
        PrototypeFloatingText.Draw();
        if (showCombatLog) DrawCombatLog();

        var currentTarget = interaction != null ? interaction.CurrentTarget : null;
        var searchProgress = interaction != null ? interaction.SearchProgress : 0f;
        var searchMessage = interaction != null ? interaction.SearchMessage : null;
        if (!IsGamePaused && !stats.IsDead)
        {
            if (searchProgress > 0f) DrawSearchProgress(searchProgress);
            else if (noticeText != null && Time.unscaledTime < noticeUntil) DrawPrompt(noticeText);
            else if (searchMessage != null) DrawPrompt(searchMessage);
            else if (currentTarget != null && currentTarget.isActiveAndEnabled) DrawPrompt(currentTarget.InteractionPrompt);
        }

        if (IsPauseMenuOpen)
        {
            DrawPauseMenu();
            return;
        }

        if (stats.IsDead)
        {
            // Red flash right away; the game-over screen waits for the fall, then fades in.
            var sinceDeath = PrototypeHeroDeath.DeathTime >= 0f ? Time.unscaledTime - PrototypeHeroDeath.DeathTime : 99f;
            var flash = Mathf.Clamp01(1f - sinceDeath / 0.6f) * 0.45f;
            if (flash > 0f) PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0.8f, 0f, 0f, flash));
            var reveal = Mathf.Clamp01((sinceDeath - PrototypeHeroDeath.ScreenDelay) / 0.6f);
            if (reveal > 0f)
            {
                PrototypeUITheme.GlobalAlpha = reveal;
                DrawDeathScreen();
                PrototypeUITheme.GlobalAlpha = 1f;
            }
            return;
        }

        if (IsTalentsOpen)
        {
            DrawTalents();
        }

        PrototypeShopPanel.Draw();
        PrototypeDialogue.Draw();

        if (IsInventoryOpen)
        {
            DrawInventory();
        }
    }

    [Header("Boss Bar")]
    [SerializeField] private float bossBarMaxWidth = 980f;
    [SerializeField] private float bossBarHeight = 34f;
    [SerializeField] private float bossBarIntroSeconds = 0.8f;
    [SerializeField] private float bossTrailDelay = 0.45f;
    [SerializeField] private float bossTrailSpeed = 0.6f;

    private PrototypeEnemy shownBoss;
    private float bossShownAt;
    private float bossTrail = 1f;
    private float bossLastHealth;
    private float bossLastHitAt;

    /// <summary>Huge top-center health bar while the sealed Goo fight is on, with a lagging damage trail.</summary>
    private void DrawBossBar()
    {
        var boss = run != null ? run.ActiveBoss : null;
        if (boss == null || boss.MaxHealth <= 0) { shownBoss = null; return; }
        var now = Time.unscaledTime;
        var fraction = Mathf.Clamp01((float)boss.CurrentHealth / boss.MaxHealth);
        if (boss != shownBoss)
        {
            shownBoss = boss;
            bossShownAt = now;
            bossTrail = fraction;
            bossLastHealth = boss.CurrentHealth;
        }
        if (boss.CurrentHealth < bossLastHealth) bossLastHitAt = now;
        bossLastHealth = boss.CurrentHealth;
        if (Event.current.type == EventType.Repaint)
        {
            if (bossTrail < fraction) bossTrail = fraction;
            else if (now - bossLastHitAt > bossTrailDelay) bossTrail = Mathf.MoveTowards(bossTrail, fraction, bossTrailSpeed * Time.unscaledDeltaTime);
        }

        var intro = Mathf.Clamp01((now - bossShownAt) / bossBarIntroSeconds);
        var ease = 1f - Mathf.Pow(1f - intro, 3f);
        var w = PrototypeUITheme.Width;
        var width = Mathf.Min(bossBarMaxWidth, w - 560f) * Mathf.Lerp(0.3f, 1f, ease);
        var plate = new Rect((w - width) * 0.5f, 14f, width, bossBarHeight + 52f);
        PrototypeUITheme.GlobalAlpha = ease;

        var hitFlash = Mathf.Clamp01(1f - (now - bossLastHitAt) / 0.25f);
        var pulse = 0.25f + 0.1f * Mathf.Sin(now * 3f) + hitFlash * 0.4f;
        PrototypeUITheme.DrawGlow(PrototypeUITheme.Expand(plate, 40f), new Color(0.9f, 0.15f, 0.08f, pulse));
        PrototypeUITheme.DrawPlate(plate, 0.95f);

        var titleWidth = Mathf.Max(260f, 90f + boss.DisplayName.Length * 15f);
        var title = new Rect(plate.center.x - titleWidth * 0.5f, plate.y - 6f, titleWidth, 38f);
        PrototypeUITheme.DrawBanner(title, boss.DisplayName.ToUpperInvariant(), 20);
        var skull = PrototypeUITheme.Glyph("skull");
        if (skull != null)
        {
            var oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, ease);
            GUI.DrawTexture(new Rect(title.x - 30f, title.y + 7f, 24f, 24f), skull, ScaleMode.ScaleToFit, true);
            GUI.DrawTexture(new Rect(title.xMax + 6f, title.y + 7f, 24f, 24f), skull, ScaleMode.ScaleToFit, true);
            GUI.color = oldColor;
        }

        var bar = new Rect(plate.x + 18f, plate.y + 38f, plate.width - 36f, bossBarHeight);
        var shake = hitFlash * 3f * Mathf.Sin(now * 90f);
        bar.x += shake;
        PrototypeUITheme.DrawBar(bar, bossTrail, new Color(1f, 0.85f, 0.55f));
        PrototypeUITheme.DrawBarFill(bar, fraction, Color.Lerp(new Color(0.85f, 0.12f, 0.1f), Color.white, hitFlash * 0.5f));
        var inset = Mathf.Min(3f, bar.height * 0.25f);
        var inner = new Rect(bar.x + inset, bar.y + inset, bar.width - inset * 2f, bar.height - inset * 2f);
        for (var i = 1; i < 4; i++)
            PrototypeUITheme.Fill(new Rect(inner.x + inner.width * i / 4f - 1f, inner.y, 2f, inner.height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.Label(bar, $"{boss.CurrentHealth} / {boss.MaxHealth}", 16, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter, true);
        PrototypeUITheme.GlobalAlpha = 1f;
    }

    private const float ConsoleWidth = 440f;
    private const float ConsoleHeight = 88f;
    private const float OrbSize = 144f;
    private const float AbilitySize = 46f;

    /// <summary>Top of the bottom action console (prompts sit above it).</summary>
    private static float ConsoleTop => PrototypeUITheme.Height - ConsoleHeight - 14f;

    private void DrawHud()
    {
        var w = PrototypeUITheme.Width;
        var h = PrototypeUITheme.Height;

        // Bottom: the action console, shifted right to make room for the orb on its left.
        var console = new Rect(w * 0.5f - ConsoleWidth * 0.5f + OrbSize * 0.36f, ConsoleTop, ConsoleWidth, ConsoleHeight);
        PrototypeUITheme.DrawPanel(console, 0.97f);

        var healthFraction = stats.MaxHealth > 0 ? (float)stats.CurrentHealth / stats.MaxHealth : 0f;
        var lowPulse = healthFraction <= 0.3f ? 0.3f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f) : 0f;
        var orb = new Rect(console.x - OrbSize * 0.74f, h - OrbSize - 6f, OrbSize, OrbSize);
        PrototypeUITheme.DrawOrb(orb, healthFraction, $"{stats.CurrentHealth} / {stats.MaxHealth}", lowPulse);

        PrototypeUITheme.DrawBanner(new Rect(console.center.x - 150f, console.y - 22f, 300f, 34f), $"{(hero != null ? hero.Info.Name + "   ·   " : "")}Level {stats.Level}   ·   STR {stats.EffectiveStrength}", 15);

        // Abilities (J K L Shift), then shortcuts (I O Esc).
        var x = console.x + 24f;
        var y = console.y + 16f;
        const float gap = 6f;
        var weapon = inventory != null ? inventory.GetSlot(0) : null;
        var wand = inventory != null ? inventory.GetSlot(2) : null;
        var attackIcon = hero != null ? hero.Info.AttackIcon : "";
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), attackIcon == "" ? PrototypeUITheme.Glyph("bow") : PrototypeUITheme.ItemIcon(attackIcon), "J",
            combat != null ? combat.BowCooldownFraction : 0f, true);
        x += AbilitySize + gap;
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), weapon != null ? PrototypeUITheme.ItemIcon(weapon.ItemId) : PrototypeUITheme.Glyph("sword"), "K", 0f, true);
        x += AbilitySize + gap;
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), wand != null ? PrototypeUITheme.ItemIcon(wand.ItemId) : PrototypeUITheme.ItemIcon(PrototypeWands.Firebolt), "L",
            wandUser != null ? wandUser.CooldownFraction : 0f, wand != null);
        x += AbilitySize + gap;
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), PrototypeUITheme.Glyph("dash"), "Shift",
            movement != null ? movement.TumbleCooldownFraction : 0f, true);
        x += AbilitySize + gap + 16f;
        PrototypeUITheme.Fill(new Rect(x - 12f, y + 4f, 2f, AbilitySize - 8f), new Color(0.8f, 0.62f, 0.28f, 0.5f));
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), PrototypeUITheme.Glyph("bag"), "I", 0f, true);
        x += AbilitySize + gap;
        var points = talentsComponent != null ? talentsComponent.PointsAvailable : 0;
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), PrototypeUITheme.Glyph("star"), "O", 0f, true,
            hero != null && hero.CanChooseSubclass ? "!" : points > 0 ? $"+{points}" : null);
        x += AbilitySize + gap;
        DrawAbility(new Rect(x, y, AbilitySize, AbilitySize), PrototypeUITheme.Glyph("menu"), "Esc", 0f, true);

        var xpFraction = stats.ExperienceToLevel > 0 ? (float)stats.Experience / stats.ExperienceToLevel : 0f;
        PrototypeUITheme.DrawBar(new Rect(console.x + 20f, console.yMax - 22f, console.width - 40f, 12f), xpFraction, PrototypeUITheme.Arcane);

        DrawBuffIndicator(16f);
        DrawBossBar();

        // Top right: minimap, then the run strip (floor, score, time) and this floor's keys.
        var mapPanel = new Rect(w - 246f, 16f, 230f, 230f);
        PrototypeUITheme.DrawPanel(mapPanel, 0.55f);
        minimap.Draw(new Rect(mapPanel.x + 16f, mapPanel.y + 16f, mapPanel.width - 32f, mapPanel.height - 32f), run, stats.transform.position);
        var strip = new Rect(mapPanel.x, mapPanel.yMax + 4f, mapPanel.width, 128f);
        PrototypeUITheme.DrawPlate(strip, 0.95f);
        if (run != null)
        {
            var bossFloor = PrototypeRegions.IsBossFloor(run.Floor);
            PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 8f, 140f, 26f),
                bossFloor ? $"Floor {run.Floor}: Boss" : $"Floor {run.Floor} / {PrototypeRegions.FinalFloor}", 14, bossFloor ? PrototypeUITheme.Danger : PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
            PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 8f, strip.width - 28f, 26f), PrototypeLeaderboard.FormatTime(run.ElapsedSeconds), 14, PrototypeUITheme.Parchment, TextAnchor.MiddleRight, true);
        }
        PrototypeUITheme.DrawDivider(new Rect(strip.x + 14f, strip.y + 33f, strip.width - 28f, 10f), 0.7f);
        DrawKeyTally(new Rect(strip.x + 8f, strip.y + 40f, strip.width - 16f, 30f));
        if (run != null)
            PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 72f, 110f, 24f), PrototypeRegions.Of(run.Floor).Name, 13, PrototypeUITheme.Muted);
        if (run != null)
        {
            PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 95f, 110f, 24f), "Score", 13, PrototypeUITheme.Muted);
            PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 95f, strip.width - 28f, 24f), run.Score.ToString(), 15, PrototypeUITheme.Gold, TextAnchor.MiddleRight, true);
        }
        PrototypeUITheme.Label(new Rect(strip.x + 14f, strip.y + 72f, strip.width - 28f, 24f), $"{(purse != null ? purse.Amount : 0)} gold", 15,
            PrototypeUITheme.Gold, TextAnchor.MiddleRight, true);
    }

    /// <summary>One action-bar slot: icon, key cap, a dark cooldown curtain and an optional badge.</summary>
    private static void DrawAbility(Rect rect, Texture2D icon, string key, float cooldown, bool available, string badge = null)
    {
        PrototypeUITheme.DrawSlot(rect, false, false);
        var iconRect = new Rect(rect.x + 8f, rect.y + 7f, rect.width - 16f, rect.height - 16f);
        PrototypeUITheme.DrawIcon(iconRect, icon, available ? 1f : 0.3f);
        if (cooldown > 0f)
        {
            var inner = new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f);
            PrototypeUITheme.Fill(new Rect(inner.x, inner.y, inner.width, inner.height * cooldown), new Color(0.02f, 0.02f, 0.04f, 0.7f));
        }
        var capWidth = key.Length > 1 ? 32f : 18f;
        PrototypeUITheme.DrawKeyCap(new Rect(rect.xMax - capWidth + 4f, rect.yMax - 12f, capWidth, 18f), key);
        if (badge == null) return;
        var badgeRect = new Rect(rect.xMax - 20f, rect.y - 8f, 28f, 20f);
        PrototypeUITheme.DrawGlow(PrototypeUITheme.Expand(badgeRect, 8f), new Color(1f, 0.75f, 0.3f, 0.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f)));
        PrototypeUITheme.DrawPlate(badgeRect);
        PrototypeUITheme.Label(badgeRect, badge, 11, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
    }

    /// <summary>This floor's keys (keys only work on the floor they were found on): grey, silver, gold, each with its count.</summary>
    private static void DrawKeyTally(Rect area)
    {
        var slot = area.width / 3f;
        for (var i = 0; i < 3; i++)
        {
            var type = (PrototypeKeyType)i;
            var count = PrototypeKeys.Count(type);
            var x = area.x + i * slot;
            PrototypeUITheme.DrawIcon(new Rect(x + 14f, area.y + 2f, 26f, 26f), PrototypeUITheme.ItemIcon(PrototypeKeys.IdOf(type)), count > 0 ? 1f : 0.3f);
            PrototypeUITheme.Label(new Rect(x + 42f, area.y, slot - 44f, area.height), $"x{count}", 14,
                count > 0 ? PrototypeUITheme.Gold : PrototypeUITheme.Muted, TextAnchor.MiddleLeft, true);
        }
    }

    private readonly System.Collections.Generic.List<PrototypeStatusEffectType> activeBuffs = new();
    private readonly PrototypeMinimap minimap = new();

    /// <summary>
    /// Pixel Dungeon's buff indicator: one small tag per active buff or debuff (and the Hungry /
    /// Famished hunger debuffs) with its own icon and time left. Returns the y below the row.
    /// </summary>
    private float DrawBuffIndicator(float y)
    {
        var statuses = stats.GetComponent<PrototypeStatusEffects>();
        activeBuffs.Clear();
        statuses?.GetActive(activeBuffs);
        // Blindness darkens the whole view from the edges in, under the rest of the HUD.
        if (activeBuffs.Contains(PrototypeStatusEffectType.Blinded))
        {
            var view = new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height);
            PrototypeUITheme.Fill(view, new Color(0f, 0f, 0f, 0.45f));
            PrototypeUITheme.DrawVignette(view);
        }
        var hungerState = hunger != null ? hunger.State : PrototypeHungerState.Satiated;
        var count = activeBuffs.Count + (hungerState != PrototypeHungerState.Satiated ? 1 : 0);
        if (count == 0) return y;

        const float tagWidth = 150f;
        const float tagHeight = 34f;
        var x = 16f;
        var rowY = y;
        void Tag(Texture2D icon, string text, Color color)
        {
            if (x + tagWidth > 16f + tagWidth * 2f + 4f) { x = 16f; rowY += tagHeight + 4f; }
            var rect = new Rect(x, rowY, tagWidth, tagHeight);
            PrototypeUITheme.DrawPlate(rect, 0.92f);
            PrototypeUITheme.DrawIcon(new Rect(rect.x + 8f, rect.y + 6f, 22f, 22f), icon);
            PrototypeUITheme.Label(new Rect(rect.x + 36f, rect.y, rect.width - 42f, rect.height), text, 13, color, TextAnchor.MiddleLeft, true);
            x += tagWidth + 4f;
        }

        if (hungerState == PrototypeHungerState.Starving) Tag(PrototypeBuffIcons.Get(PrototypeBuffIcons.Kind.Famished), "Famished", PrototypeUITheme.Danger);
        else if (hungerState == PrototypeHungerState.Hungry) Tag(PrototypeBuffIcons.Get(PrototypeBuffIcons.Kind.Hungry), "Hungry", PrototypeUITheme.Warning);
        foreach (var type in activeBuffs)
        {
            var remaining = statuses.Remaining(type);
            var debuff = !PrototypeBuffIcons.IsBuff(PrototypeBuffIcons.Of(type));
            var label = type == PrototypeStatusEffectType.Bleeding ? $"{BuffName(type)} {remaining:0}" : $"{BuffName(type)} {Mathf.CeilToInt(remaining)}s";
            Tag(BuffIcon(type), label, debuff ? PrototypeUITheme.Danger : new Color(0.55f, 0.85f, 1f));
        }
        return rowY + tagHeight + 6f;
    }

    private static string BuffName(PrototypeStatusEffectType type) => type switch
    {
        PrototypeStatusEffectType.Poisoned => "Poisoned",
        PrototypeStatusEffectType.Toxic => "Toxic",
        PrototypeStatusEffectType.Paralyzed => "Paralysed",
        PrototypeStatusEffectType.Gripped => "Rooted",
        PrototypeStatusEffectType.Bleeding => "Bleeding",
        PrototypeStatusEffectType.Oozed => "Ooze",
        PrototypeStatusEffectType.Slowed => "Slowed",
        PrototypeStatusEffectType.Invisible => "Invisible",
        PrototypeStatusEffectType.Burning => "Burning",
        PrototypeStatusEffectType.Barkskin => "Barkskin",
        PrototypeStatusEffectType.Crippled => "Crippled",
        PrototypeStatusEffectType.Healing => "Healing",
        PrototypeStatusEffectType.FollowupStrike => "Followup",
        _ => type.ToString()
    };

    private static Texture2D BuffIcon(PrototypeStatusEffectType type) => PrototypeBuffIcons.Get(PrototypeBuffIcons.Of(type));

    /// <summary>
    /// Interaction prompt above the action console. "Key: action" prompts (e.g. "Space: Open the
    /// chest") draw the key as a key cap.
    /// </summary>
    private static void DrawPrompt(string prompt)
    {
        if (string.IsNullOrEmpty(prompt)) return;
        var rect = new Rect(PrototypeUITheme.Width * 0.5f - 230f, ConsoleTop - 82f, 460f, 46f);
        PrototypeUITheme.DrawGlow(PrototypeUITheme.Expand(rect, 16f), new Color(0f, 0f, 0f, 0.5f));
        PrototypeUITheme.DrawPlate(rect, 0.96f);
        var colon = prompt.IndexOf(": ", System.StringComparison.Ordinal);
        if (colon > 0 && colon <= 12)
        {
            var key = prompt.Substring(0, colon);
            var capWidth = Mathf.Max(30f, key.Length * 9f + 14f);
            var text = prompt.Substring(colon + 2);
            PrototypeUITheme.DrawKeyCap(new Rect(rect.x + 16f, rect.y + 11f, capWidth, 24f), key);
            PrototypeUITheme.Label(new Rect(rect.x + 26f + capWidth, rect.y, rect.width - 42f - capWidth, rect.height), text, 16, PrototypeUITheme.Parchment, TextAnchor.MiddleLeft, true);
            return;
        }
        PrototypeUITheme.Label(rect, prompt, 16, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter, true);
    }

    private static void DrawSearchProgress(float progress)
    {
        var rect = new Rect(PrototypeUITheme.Width * 0.5f - 200f, ConsoleTop - 92f, 400f, 60f);
        PrototypeUITheme.DrawPlate(rect, 0.96f);
        PrototypeUITheme.Label(new Rect(rect.x, rect.y + 6f, rect.width, 24f), "Searching...", 15, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter, true);
        PrototypeUITheme.DrawBar(new Rect(rect.x + 30f, rect.y + 32f, rect.width - 60f, 14f), progress, PrototypeUITheme.Gold);
    }

    private void DrawDeathScreen()
    {
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0.15f, 0f, 0f, 0.55f));
        const float width = 460f;
        const float height = 470f;
        var rect = new Rect((PrototypeUITheme.Width - width) * 0.5f, (PrototypeUITheme.Height - height) * 0.5f, width, height);
        PrototypeUITheme.DrawPanel(rect);
        PrototypeUITheme.DrawIcon(new Rect(rect.center.x - 32f, rect.y + 22f, 64f, 64f), PrototypeUITheme.Skull);
        PrototypeUITheme.Label(new Rect(rect.x, rect.y + 90f, width, 44f), "Game Over", 32, PrototypeUITheme.Danger, TextAnchor.MiddleCenter, true);

        var result = PrototypeLeaderboard.LastRun;
        if (result != null)
        {
            PrototypeUITheme.Label(new Rect(rect.x, rect.y + 140f, width, 28f), $"Score  {result.Score}", 20, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
            PrototypeUITheme.Label(new Rect(rect.x, rect.y + 170f, width, 24f),
                $"Reached floor {result.Floor}    Time {PrototypeLeaderboard.FormatTime(result.Seconds)}", 15, PrototypeUITheme.Parchment, TextAnchor.MiddleCenter);
            PrototypeUITheme.Label(new Rect(rect.x, rect.y + 198f, width, 24f),
                PrototypeLeaderboard.LastRunWasBest ? "New high score!" : $"Best  {PrototypeLeaderboard.BestScore}", 15,
                PrototypeLeaderboard.LastRunWasBest ? PrototypeUITheme.Gold : PrototypeUITheme.Muted, TextAnchor.MiddleCenter, true);
        }

        PrototypeNameEntry.Draw(new Rect(rect.x + 40f, rect.y + 232f, width - 80f, 76f));
        if (PrototypeUITheme.Button(new Rect(rect.x + 50f, rect.y + 330f, width - 100f, 46f), "Retry  (R)")) RestartRun();
        if (PrototypeUITheme.Button(new Rect(rect.x + 50f, rect.y + 388f, width - 100f, 46f), "Main Menu"))
        {
            ResumeGame();
            SceneManager.LoadScene("MainMenu");
        }
    }

    private void RestartRun()
    {
        IsInventoryOpen = false;
        IsPauseMenuOpen = false;
        IsTalentsOpen = false;
        PrototypeShopPanel.Close();
        PrototypeDialogue.Close();
        ApplyPause();
        if (run != null) run.Restart();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void DrawPauseMenu()
    {
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.55f));
        if (pauseHowToPlay)
        {
            PrototypeHowToPlay.Draw(() => pauseHowToPlay = false);
            return;
        }
        const float width = 340f;
        const float height = 586f;
        var x = (PrototypeUITheme.Width - width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));
        PrototypeUITheme.DrawIcon(new Rect(x + width * 0.5f - 24f, y + 22f, 48f, 48f), PrototypeUITheme.Pause);
        PrototypeUITheme.Label(new Rect(x, y + 74f, width, 36f), "Paused", 26, PrototypeUITheme.Gold, TextAnchor.MiddleCenter, true);
        if (PrototypeUITheme.Button(new Rect(x + 40f, y + 124f, width - 80f, 48f), "Continue")) ResumeGame();
        if (PrototypeUITheme.Button(new Rect(x + 40f, y + 186f, width - 80f, 48f), "How to Play"))
        {
            pauseHowToPlay = true;
            PrototypeSfx.MenuOpen();
        }
        PrototypeSettingsUI.SoundSlider(x + 40f, y + 246f, width - 80f);
        PrototypeSettingsUI.ScreenShakeButton(new Rect(x + 40f, y + 316f, width - 80f, 48f));
        PrototypeSettingsUI.BattleTextButton(new Rect(x + 40f, y + 378f, width - 80f, 48f));
        PrototypeSettingsUI.GraphicsButton(new Rect(x + 40f, y + 440f, width - 80f, 48f));
        if (PrototypeUITheme.Button(new Rect(x + 40f, y + 502f, width - 80f, 48f), "Quit to Main Menu"))
        {
            // Quitting keeps the run as a game in progress (a finished run is deleted instead).
            if (run != null) run.SaveRun();
            ResumeGame();
            SceneManager.LoadScene("MainMenu");
        }
    }

    private void HandleTalentInput()
    {
        var keyboard = Keyboard.current;
        if (hero != null && hero.CanChooseSubclass)
        {
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) talentCursor = 0;
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) talentCursor = 1;
            talentCursor = Mathf.Clamp(talentCursor, 0, 1);
            if (keyboard.jKey.wasPressedThisFrame) hero.ChooseSubclass(PrototypeSubclassPanel.OptionAt(hero, talentCursor));
            return;
        }
        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) talentCursor = Mathf.Max(0, talentCursor - 1);
        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) talentCursor = Mathf.Min(3, talentCursor + 1);
        if (keyboard.jKey.wasPressedThisFrame) SpendTalent(talentCursor);
    }

    private void SpendTalent(int index)
    {
        var talents = stats.GetComponent<PrototypeTalents>();
        if (talents == null) return;
        if (talents.TrySpend((PrototypeTalents.Talent)index))
            ShowNotice($"{PrototypeTalents.Names[index]} is now rank {talents.Rank((PrototypeTalents.Talent)index)}.");
    }

    /// <summary>Tier-1 talents: W/S to choose, J to spend a point, O or Esc to close. Shows the mastery choice first when there is one.</summary>
    private void DrawTalents()
    {
        var talents = stats.GetComponent<PrototypeTalents>();
        if (talents == null) { IsTalentsOpen = false; ApplyPause(); return; }
        if (hero != null && hero.CanChooseSubclass)
        {
            var clicked = PrototypeSubclassPanel.Draw(hero, Mathf.Clamp(talentCursor, 0, 1));
            if (clicked >= 0) hero.ChooseSubclass(PrototypeSubclassPanel.OptionAt(hero, clicked));
            return;
        }
        const float width = 560f;
        const float height = 470f;
        var x = (PrototypeUITheme.Width - width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));
        PrototypeUITheme.DrawIcon(new Rect(x + 24f, y + 20f, 36f, 36f), PrototypeUITheme.Star);
        PrototypeUITheme.Label(new Rect(x + 68f, y + 20f, 300f, 36f), hero != null ? hero.Title : "Talents", 24, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        PrototypeUITheme.Label(new Rect(x + width - 220f, y + 20f, 196f, 36f), $"Points: {talents.PointsAvailable}", 18,
            talents.PointsAvailable > 0 ? PrototypeUITheme.Gold : PrototypeUITheme.Muted, TextAnchor.MiddleRight, true);
        for (var i = 0; i < 4; i++)
        {
            var talent = (PrototypeTalents.Talent)i;
            var rank = talents.Rank(talent);
            var row = new Rect(x + 24f, y + 70f + i * 86f, width - 48f, 78f);
            PrototypeUITheme.DrawSlot(row, false, i == talentCursor);
            PrototypeUITheme.Label(new Rect(row.x + 16f, row.y + 8f, 300f, 26f), PrototypeTalents.Names[i], 17, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
            PrototypeUITheme.Label(new Rect(row.xMax - 150f, row.y + 8f, 134f, 26f), $"Rank {rank} / {PrototypeTalents.MaxRank}", 15,
                rank > 0 ? PrototypeUITheme.Parchment : PrototypeUITheme.Muted, TextAnchor.MiddleRight, true);
            PrototypeUITheme.Label(new Rect(row.x + 16f, row.y + 34f, row.width - 32f, 40f),
                PrototypeTalents.Describe(talent, Mathf.Max(1, rank < PrototypeTalents.MaxRank ? rank + 1 : rank)), 13, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { talentCursor = i; SpendTalent(i); }
        }
        PrototypeUITheme.Label(new Rect(x + 24f, y + height - 46f, width - 48f, 28f),
            "W / S: choose    J: spend a point    O / Esc: close    (1 point per level, levels 2-5)", 13, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
    }

    private static void ResumeGame()
    {
        IsInventoryOpen = false;
        IsTalentsOpen = false;
        IsPauseMenuOpen = false;
        IsTalentsOpen = false;
        ApplyPause();
    }

    /// <summary>The frame the game last resumed on; keys pressed to close a menu (like J for Throw) must not also act in play.</summary>
    public static int ResumedFrame { get; private set; } = -1;

    internal static void ApplyPause()
    {
        if (!IsGamePaused && Time.timeScale == 0f) ResumedFrame = Time.frameCount;
        Time.timeScale = IsGamePaused ? 0f : 1f;
    }

    private void DrawInventory()
    {
        const float cell = 96f;
        const float panelWidth = cell * 4f + 48f;
        const float panelHeight = cell * 5f + 150f;
        var panelX = PrototypeUITheme.Width * 0.5f - panelWidth * 0.5f;
        var panelY = PrototypeUITheme.Height * 0.5f - panelHeight * 0.5f;

        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.DrawPanel(new Rect(panelX, panelY, panelWidth, panelHeight));
        PrototypeUITheme.DrawIcon(new Rect(panelX + 24f, panelY + 20f, 36f, 36f), PrototypeUITheme.Bag);
        PrototypeUITheme.Label(new Rect(panelX + 68f, panelY + 20f, 220f, 36f), "Inventory", 24, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        PrototypeUITheme.Label(new Rect(panelX + 24f, panelY + 58f, panelWidth - 48f, 22f),
            targetingScroll >= 0 ? "Select a target  -  Esc cancels" : "Top row: equipped", 13,
            targetingScroll >= 0 ? PrototypeUITheme.Gold : PrototypeUITheme.Muted);

        for (var slotIndex = 0; slotIndex < PrototypeInventory.SlotCount; slotIndex++)
        {
            var column = slotIndex % 4;
            var row = slotIndex / 4;
            var rect = new Rect(panelX + 24f + column * cell, panelY + 86f + row * cell, cell - 8f, cell - 8f);
            var item = inventory?.GetSlot(slotIndex);
            PrototypeUITheme.DrawSlot(rect, row == 0, slotIndex == inventoryCursor);
            var iconRect = new Rect(rect.center.x - 22f, rect.y + 10f, 44f, 44f);

            if (item == null)
            {
                if (row == 0)
                {
                    PrototypeUITheme.DrawIcon(iconRect, PrototypeUITheme.EquipmentPlaceholder(column), 0.25f);
                    PrototypeUITheme.Label(new Rect(rect.x + 6f, rect.yMax - 32f, rect.width - 12f, 26f), EquipmentLabels[column], 11, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
                }
                continue;
            }

            var icon = PrototypeUITheme.ItemIcon(item.ItemId);
            if (icon != null) PrototypeUITheme.DrawIcon(iconRect, icon);
            else PrototypeUITheme.DrawIcon(iconRect, PrototypeUITheme.Exclamation, 0.6f);
            var name = scrolls != null ? scrolls.DisplayName(item) : item.ItemId.Replace('_', ' ');
            var nameColor = item.IsIdentified && item.IsCursed ? PrototypeUITheme.Danger : PrototypeUITheme.Parchment;
            PrototypeUITheme.Label(new Rect(rect.x + 6f, rect.yMax - 34f, rect.width - 12f, 30f), name, 11, nameColor, TextAnchor.MiddleCenter, false, true);

            if (!itemActionsOpen && GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                if (targetingScroll >= 0) SelectScrollTarget(slotIndex);
                else OpenItemActions(slotIndex);
            }
        }

        PrototypeUITheme.Label(new Rect(panelX + 24f, panelY + panelHeight - 52f, panelWidth - 48f, 30f),
            inventoryMessage ?? "WASD / arrows: move    J: select    Esc / I: close", 13,
            inventoryMessage != null ? PrototypeUITheme.Parchment : PrototypeUITheme.Muted, TextAnchor.MiddleCenter, false, true);
        if (itemActionsOpen) DrawItemActions();
    }

    // Two-press confirmation for risky potion actions (Pixel Dungeon asks before these).
    private int confirmSlot = -1;
    private ItemAction confirmAction;

    private bool ConfirmPending(ItemAction action)
    {
        if (confirmSlot == inventoryCursor && confirmAction == action)
        {
            confirmSlot = -1;
            return true;
        }
        confirmSlot = inventoryCursor;
        confirmAction = action;
        return false;
    }

    private enum ItemAction { Unequip, Consume, Drink, Eat, Read, Equip, Drop, Throw }

    private readonly System.Collections.Generic.List<ItemAction> actionBuffer = new();

    /// <summary>Fills actionBuffer with the actions available for the item in a slot.</summary>
    private System.Collections.Generic.List<ItemAction> ActionsFor(PrototypeInventoryItem item, int index)
    {
        actionBuffer.Clear();
        if (item == null) return actionBuffer;
        if (index < 4) actionBuffer.Add(ItemAction.Unequip);
        else if (PrototypePotions.IsPotion(item.ItemId)) actionBuffer.Add(ItemAction.Drink);
        else if (item.ItemId == "food" || item.ItemId == PrototypeItemCatalog.Berry) actionBuffer.Add(ItemAction.Eat);
        else if (PrototypeScrolls.IsScroll(item.ItemId)) actionBuffer.Add(ItemAction.Read);
        else if (PrototypeInventory.SlotFor(item) != PrototypeEquipmentSlot.None) actionBuffer.Add(ItemAction.Equip);

        // Cursed equipment that is being worn cannot leave the ranger.
        var stuck = index < 4 && item.IsCursed;
        if (PrototypeItemCatalog.CanLeaveInventory(item.ItemId) && !stuck)
        {
            actionBuffer.Add(ItemAction.Drop);
            actionBuffer.Add(ItemAction.Throw);
        }
        return actionBuffer;
    }

    private static string ActionLabel(ItemAction action) => action switch
    {
        ItemAction.Unequip => "Unequip",
        ItemAction.Consume => "Consume",
        ItemAction.Drink => "Drink",
        ItemAction.Eat => "Eat",
        ItemAction.Read => "Read",
        ItemAction.Equip => "Equip",
        ItemAction.Drop => "Drop",
        ItemAction.Throw => "Throw",
        _ => action.ToString()
    };

    private void ExecuteItemAction()
    {
        var item = inventory.GetSlot(inventoryCursor);
        if (item == null) { itemActionsOpen = false; return; }
        var actions = ActionsFor(item, inventoryCursor);
        if (actionCursor < 0 || actionCursor >= actions.Count) return;

        switch (actions[actionCursor])
        {
            case ItemAction.Unequip:
                if (!inventory.TryUnequip(inventoryCursor)) { inventoryMessage = item.IsCursed ? "Cursed equipment cannot be removed." : "Inventory is full."; return; }
                break;
            case ItemAction.Drink:
            {
                var potions = stats.GetComponent<PrototypePotions>();
                if (potions == null) return;
                // Like Pixel Dungeon, drinking a known harmful potion asks first.
                if (potions.IsKnown(item.ItemId) && PrototypePotions.IsHarmful(item.ItemId) && !ConfirmPending(ItemAction.Drink))
                {
                    inventoryMessage = "Harmful potion! Press J again to drink it anyway.";
                    return;
                }
                var potionId = item.ItemId;
                inventory.ConsumeOneAt(inventoryCursor);
                var message = potions.Drink(potionId);
                stats.GetComponent<PrototypeTalents>()?.OnConsumed();
                PrototypeGameUI.ShowNotice(message);
                inventoryMessage = message;
                itemActionsOpen = false;
                if (potionId == PrototypePotions.LiquidFlame) { IsInventoryOpen = false; ApplyPause(); }
                return;
            }
            case ItemAction.Eat:
                if (item.ItemId == PrototypeItemCatalog.Berry)
                {
                    inventory.ConsumeOneAt(inventoryCursor);
                    PrototypeGameLog.Add("You eat a berry. It heals you a little.");
                    hunger.Eat(PrototypeHunger.HungryLevel / 3f);
                    stats.Heal(2);
                }
                else
                {
                    inventory.RemoveAt(inventoryCursor);
                    PrototypeGameLog.Add($"You eat the {DisplayName(item)}. You feel full.");
                    hunger.Eat(PrototypeHunger.HungryLevel);
                    hero?.OnMeal();
                }
                stats.GetComponent<PrototypeTalents>()?.OnConsumed();
                break;
            case ItemAction.Read:
                if (scrolls == null) return;
                var read = scrolls.Read(inventoryCursor, out var selectTarget, out var readMessage);
                inventoryMessage = readMessage;
                if (!read) return;
                itemActionsOpen = false;
                if (selectTarget) targetingScroll = inventoryCursor;
                return;
            case ItemAction.Equip:
            {
                var slot = PrototypeInventory.SlotFor(item);
                if (!inventory.TryEquip(inventoryCursor, slot)) { inventoryMessage = "Cannot equip: slot may be cursed."; return; }
                itemActionsOpen = false;
                PrototypeGameLog.Add($"You equip {DisplayName(item)}.");
                inventoryMessage = item.IsCursed ? $"The {item.ItemId.Replace('_', ' ')} is cursed and binds to you!" : null;
                return;
            }
            case ItemAction.Drop:
            {
                // Drops the whole stack where the ranger stands.
                var dropped = inventory.RemoveAt(inventoryCursor);
                var position = stats.transform.position;
                var pickup = PrototypeItemPickup.CreateForItem(FloorParent(), new Vector3(position.x, 0f, position.z), dropped);
                PrototypeDungeonRun.HoldDoorOpenIfInDoorway(FloorParent(), pickup);
                inventoryMessage = $"Dropped {DisplayName(dropped)}.";
                itemActionsOpen = false;
                return;
            }
            case ItemAction.Throw:
            {
                // Throwing a known helpful potion asks first (it would just shatter).
                var knownPotions = stats.GetComponent<PrototypePotions>();
                if (knownPotions != null && PrototypePotions.IsPotion(item.ItemId) && knownPotions.IsKnown(item.ItemId)
                    && !PrototypePotions.IsHarmful(item.ItemId) && !ConfirmPending(ItemAction.Throw))
                {
                    inventoryMessage = "Beneficial potion! Press J again to throw it anyway.";
                    return;
                }
                // Throws one item from a stack, then closes the inventory so play resumes.
                var thrown = inventory.TakeOneAt(inventoryCursor);
                itemActionsOpen = false;
                inventoryMessage = null;
                IsInventoryOpen = false;
                ApplyPause();
                PrototypeGameLog.Add($"You throw {DisplayName(thrown)}.");
                PrototypeThrownItem.Throw(thrown, stats.GetComponent<PrototypePlayerMovement>(), FloorParent());
                return;
            }
        }
        itemActionsOpen = false;
        inventoryMessage = null;
    }

    private Transform FloorParent() => run != null ? run.CurrentFloorRoot : stats.transform.parent;

    private string DisplayName(PrototypeInventoryItem item) =>
        scrolls != null ? scrolls.DisplayName(item) : item.ItemId.Replace('_', ' ');

    private void DrawItemActions()
    {
        var item = inventory.GetSlot(inventoryCursor);
        if (item == null) { itemActionsOpen = false; return; }
        var actions = ActionsFor(item, inventoryCursor);
        var count = actions.Count;
        const float width = 360f;
        var height = 190f + Mathf.Max(1, count) * 50f;
        var x = (PrototypeUITheme.Width - width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;

        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.35f));
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));
        PrototypeUITheme.DrawIcon(new Rect(x + 24f, y + 22f, 44f, 44f), PrototypeUITheme.ItemIcon(item.ItemId));
        PrototypeUITheme.Label(new Rect(x + 78f, y + 22f, width - 102f, 44f), DisplayName(item), 18, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true, true);

        string info = null;
        if (item.ItemId == PrototypeSpiritBow.ItemId)
            info = item.UpgradeLevel >= PrototypeSpiritBow.MaxLevel
                ? $"Always available with J. Arrow damage +{item.UpgradeLevel}. Fully upgraded."
                : $"Always available with J. Arrow damage +{item.UpgradeLevel}. Upgrades itself as its arrows hit enemies: " +
                  $"{item.Hits}/{PrototypeSpiritBow.ExperienceToLevel(item.UpgradeLevel)} to +{item.UpgradeLevel + 1}.";
        else if (PrototypeRings.IsRing(item.ItemId))
            info = PrototypeRings.Description(item.ItemId) + (item.IsIdentified && PrototypeRings.IsKnown(item.ItemId)
                ? (item.IsCursed ? " This ring is cursed." : "")
                : $" Wear it for a while to become familiar with it ({item.Hits}/{PrototypeRings.SecondsToKnow:0}s).");
        else if (scrolls != null && PrototypeScrolls.IsScroll(item.ItemId)) info = scrolls.Description(item.ItemId);
        else if (PrototypePotions.IsPotion(item.ItemId) && PrototypePotions.Current != null) info = PrototypePotions.Current.Description(item.ItemId);
        else if (PrototypeMeleeWeapons.TryGet(item.ItemId, out var weapon))
            info = $"Damage {weapon.Damage + item.UpgradeLevel}    Reach {weapon.Range:0} tile{(weapon.Range > 1f ? "s" : "")}    Delay {weapon.Cooldown:0.00}s";
        else if (PrototypeArmors.TryGet(item.ItemId, out _))
            info = $"Absorbs 0-{PrototypeArmors.MaxAbsorb(item)} damage per enemy hit";
        else if (PrototypeWands.IsWand(item.ItemId))
        {
            var wandUser = stats.GetComponent<PrototypeWandUser>();
            var onL = wandUser != null && wandUser.Equipped == item;
            info = $"{PrototypeWands.Description(item.ItemId)}\nCharges {item.Charges}/{PrototypeWands.MaxCharges(item)} (one back every {PrototypeWands.RechargeSeconds:0}s)" +
                   (onL ? "  -  Zaps with L" : "  -  Equip it to zap with L");
        }
        var required = PrototypeStrength.Required(item);
        if (required > 0)
        {
            var shortfall = PrototypeStrength.Shortfall(item, stats.EffectiveStrength);
            info += shortfall > 0
                ? $"\nNeeds {required} Strength (you have {stats.EffectiveStrength}): " + (item.EquipmentSlot == PrototypeEquipmentSlot.Armor ? "slows you down." : "attacks slower.")
                : $"\nNeeds {required} Strength." + (item.EquipmentSlot == PrototypeEquipmentSlot.Weapon && stats.EffectiveStrength > required ? " Extra Strength adds bonus damage." : "");
        }
        else if (PrototypeQuestItems.IsQuestItem(item.ItemId)) info = PrototypeQuestItems.Description(item.ItemId);
        else if (item.ItemId == "food") info = "Restores hunger.";
        if (count == 0 && info == null) info = "No actions available.";
        PrototypeUITheme.Label(new Rect(x + 24f, y + 76f, width - 48f, 56f), info, 13, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);

        for (var i = 0; i < count; i++)
        {
            if (PrototypeUITheme.Button(new Rect(x + 32f, y + 138f + i * 50f, width - 64f, 42f), ActionLabel(actions[i]), i == actionCursor))
            {
                actionCursor = i;
                ExecuteItemAction();
            }
        }
        PrototypeUITheme.Label(new Rect(x + 24f, y + height - 46f, width - 48f, 28f),
            inventoryMessage ?? "J: confirm    Esc: back", 13,
            inventoryMessage != null ? PrototypeUITheme.Warning : PrototypeUITheme.Muted, TextAnchor.MiddleCenter, false, true);
    }

    private void SelectScrollTarget(int index)
    {
        if (scrolls == null || targetingScroll < 0) return;
        inventoryCursor = index;
        var applied = scrolls.ReadOnTarget(targetingScroll, index, out var readMessage);
        inventoryMessage = readMessage;
        if (!applied) return;
        targetingScroll = -1;
    }

    private void OnDestroy()
    {
        minimap.Release();
        IsInventoryOpen = false;
        IsPauseMenuOpen = false;
        IsTalentsOpen = false;
        PrototypeShopPanel.Close();
        PrototypeDialogue.Close();
        Time.timeScale = 1f;
    }
}
