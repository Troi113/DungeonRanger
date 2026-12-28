using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The conversation panel: who speaks, what they say, and the answers to choose from. W/S to
/// choose, J or Space to answer, Esc to walk away. PrototypeGameUI runs and draws it, and the game
/// is paused while it is open.
/// </summary>
public static class PrototypeDialogue
{
    public readonly struct Answer
    {
        public readonly string Text;
        /// <summary>Item whose icon to show, or null.</summary>
        public readonly string ItemId;
        public readonly Action Chosen;

        public Answer(string text, Action chosen = null, string itemId = null)
        {
            Text = text;
            Chosen = chosen;
            ItemId = itemId;
        }
    }

    private const int VisibleRows = 6;
    private const float RowHeight = 50f;
    private const float Width = 600f;
    private const float TextHeight = 118f;

    private static readonly List<Answer> Answers = new();
    private static string speaker;
    private static string words;
    private static int cursor;
    private static int openedFrame;

    public static bool IsOpen { get; private set; }

    /// <summary>With no answers given there is just one that closes the panel.</summary>
    public static void Open(string who, string text, params Answer[] answers)
    {
        speaker = char.ToUpperInvariant(who[0]) + who.Substring(1);
        words = text;
        Answers.Clear();
        Answers.AddRange(answers);
        if (Answers.Count == 0) Answers.Add(new Answer("Farewell"));
        cursor = 0;
        openedFrame = Time.frameCount;
        IsOpen = true;
        PrototypeSfx.MenuOpen();
        PrototypeGameUI.ApplyPause();
    }

    public static void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        PrototypeGameUI.ApplyPause();
    }

    public static void HandleInput(Keyboard keyboard)
    {
        if (Time.frameCount == openedFrame) return;
        if (keyboard.escapeKey.wasPressedThisFrame) { Close(); return; }
        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) cursor = Mathf.Max(0, cursor - 1);
        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) cursor = Mathf.Min(Answers.Count - 1, cursor + 1);
        if (keyboard.jKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) Choose(cursor);
    }

    public static void Choose(int index)
    {
        if (!IsOpen || index < 0 || index >= Answers.Count) return;
        var chosen = Answers[index].Chosen;
        // Closed first: an answer may open the next line of the conversation.
        Close();
        chosen?.Invoke();
    }

    public static void Draw()
    {
        if (!IsOpen) return;
        var rows = Mathf.Min(VisibleRows, Answers.Count);
        var height = 130f + TextHeight + rows * RowHeight;
        var x = (PrototypeUITheme.Width - Width) * 0.5f;
        var y = (PrototypeUITheme.Height - height) * 0.5f;
        PrototypeUITheme.Fill(new Rect(0f, 0f, PrototypeUITheme.Width, PrototypeUITheme.Height), new Color(0f, 0f, 0f, 0.45f));
        PrototypeUITheme.DrawPanel(new Rect(x, y, Width, height));
        PrototypeUITheme.Label(new Rect(x + 28f, y + 18f, Width - 56f, 36f), speaker, 24, PrototypeUITheme.Gold, TextAnchor.MiddleLeft, true);
        PrototypeUITheme.Label(new Rect(x + 28f, y + 60f, Width - 56f, TextHeight), words, 16, PrototypeUITheme.Parchment, TextAnchor.UpperLeft, false, true);
        var first = Mathf.Clamp(cursor - VisibleRows / 2, 0, Answers.Count - rows);
        for (var i = first; i < first + rows; i++)
        {
            var row = new Rect(x + 24f, y + 68f + TextHeight + (i - first) * RowHeight, Width - 48f, RowHeight - 6f);
            PrototypeUITheme.DrawSlot(row, false, i == cursor);
            var icon = Answers[i].ItemId != null;
            if (icon) PrototypeUITheme.DrawIcon(new Rect(row.x + 10f, row.y + 5f, 34f, 34f), PrototypeUITheme.ItemIcon(Answers[i].ItemId));
            PrototypeUITheme.Label(new Rect(row.x + (icon ? 54f : 18f), row.y, row.width - 72f, row.height), Answers[i].Text, 15, PrototypeUITheme.Parchment, TextAnchor.MiddleLeft, true);
            if (!GUI.Button(row, GUIContent.none, GUIStyle.none)) continue;
            Choose(i);
            return;
        }
        PrototypeUITheme.Label(new Rect(x + 24f, y + height - 50f, Width - 48f, 28f), "W / S: choose    J / Space: answer    Esc: walk away", 13,
            PrototypeUITheme.Muted, TextAnchor.MiddleCenter);
    }
}
