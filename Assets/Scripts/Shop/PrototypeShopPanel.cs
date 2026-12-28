using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The merchant's sell panel: the backpack's sellable items with what each is worth. W/S to
/// choose, J to sell one, Esc or Space to leave. Worn equipment is not offered. PrototypeGameUI
/// runs and draws it, and the game is paused while it is open.
/// </summary>
public static class PrototypeShopPanel
{
    private const int VisibleRows = 8;
    private const int FirstBackpackSlot = 4;

    private static readonly List<int> Offers = new();
    private static PrototypeInventory inventory;
    private static PrototypeGold purse;
    private static PrototypeScrolls names;
    private static int cursor;
    private static int openedFrame;
    private static string message;

    public static bool IsOpen { get; private set; }

    public static void Open(GameObject hero)
    {
        inventory = hero.GetComponent<PrototypeInventory>();
        purse = hero.GetComponent<PrototypeGold>();
        names = hero.GetComponent<PrototypeScrolls>();
        if (inventory == null || purse == null) return;
        cursor = 0;
        message = null;
        openedFrame = Time.frameCount;
        IsOpen = true;
        Refresh();
        PrototypeSfx.MenuOpen();
        PrototypeGameUI.ApplyPause();
    }

    public static void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        PrototypeGameUI.ApplyPause();
    }

    private static void Refresh()
    {
        Offers.Clear();
        for (var i = FirstBackpackSlot; i < inventory.Capacity; i++)
            if (PrototypeShopPrices.CanSell(inventory.GetSlot(i))) Offers.Add(i);
        cursor = Mathf.Clamp(cursor, 0, Mathf.Max(0, Offers.Count - 1));
    }

    public static void HandleInput(Keyboard keyboard)
    {
        if (Time.frameCount == openedFrame) return;
        if (inventory == null || keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) { Close(); return; }
        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) cursor = Mathf.Max(0, cursor - 1);
        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) cursor = Mathf.Min(Mathf.Max(0, Offers.Count - 1), cursor + 1);
        if (keyboard.jKey.wasPressedThisFrame) Sell(cursor);
    }

    private static void Sell(int offer)
    {
        if (offer < 0 || offer >= Offers.Count) return;
        var item = inventory.GetSlot(Offers[offer]);
        if (!PrototypeShopPrices.CanSell(item)) { Refresh(); return; }
        var price = PrototypeShopPrices.SellPrice(item);
        var sold = inventory.TakeOneAt(Offers[offer]);
        purse.Add(price);
        message = $"Sold {NameOf(sold)} for {price} gold.";
        PrototypeGameLog.Add(message);
        PrototypeCombatSounds.Coins();
        Refresh();
    }

    private static string NameOf(PrototypeInventoryItem item) => names != null ? names.DisplayName(item) : item.ItemId.Replace('_', ' ');

    public static void Draw()
    {
        if (!IsOpen || inventory == null) return;
        const float width = 520f;
        const float rowHeight = 52f;
        const float height = 150f + VisibleRows * rowHeight;
        var x = (PrototypeUITheme.Width - width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.DrawPanel(new Rect(x, y, width, height));
        PrototypeUITheme.Label(new Rect(x + 28f, y + 20f, 280f, 36f), "Sell", 24, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        PrototypeUITheme.Label(new Rect(x + width - 228f, y + 20f, 200f, 36f), $"{purse.Amount} gold", 18, PrototypeUITheme.Gold, TextAnchor.MiddleRight, true);

        if (Offers.Count == 0)
            PrototypeUITheme.Label(new Rect(x, y + 120f, width, 40f), "You have nothing to sell.", 16, PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
        var first = Mathf.Clamp(cursor - VisibleRows / 2, 0, Mathf.Max(0, Offers.Count - VisibleRows));
        for (var i = first; i < Offers.Count && i < first + VisibleRows; i++)
        {
            var item = inventory.GetSlot(Offers[i]);
            if (item == null) continue;
            var row = new Rect(x + 24f, y + 68f + (i - first) * rowHeight, width - 48f, rowHeight - 6f);
            PrototypeUITheme.DrawSlot(row, false, i == cursor);
            PrototypeUITheme.DrawIcon(new Rect(row.x + 10f, row.y + 6f, 34f, 34f), PrototypeUITheme.ItemIcon(item.ItemId));
            PrototypeUITheme.Label(new Rect(row.x + 54f, row.y, row.width - 170f, row.height), NameOf(item), 15, PrototypeUITheme.Parchment, TextAnchor.MiddleLeft, true);
            PrototypeUITheme.Label(new Rect(row.xMax - 116f, row.y, 100f, row.height), $"{PrototypeShopPrices.SellPrice(item)} gold", 15, PrototypeUITheme.Gold, TextAnchor.MiddleRight, true);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { cursor = i; Sell(i); break; }
        }
        PrototypeUITheme.Label(new Rect(x + 24f, y + height - 58f, width - 48f, 30f),
            message ?? "W / S: choose    J: sell one    Esc / Space: leave", 13, message != null ? PrototypeUITheme.Parchment : PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
    }
}
