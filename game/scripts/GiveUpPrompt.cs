using System;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The question Esc asks in a fight: a panel in the middle of the dimmed screen, "Give up the fight?". While it shows it
/// takes every key: Enter gives up (<see cref="Confirmed"/>), Esc goes back to the fight (<see cref="Cancelled"/>). The
/// arena holds the fight meanwhile (<see cref="FightNode.Hold"/>); this node runs on in the frozen tree (Arena.tscn).
/// </summary>
public partial class GiveUpPrompt : Control
{
    private const float PanelWidth = 440;

    private const float PanelInset = 20;

    private const int TitleSize = 24;

    private const int LineSize = 16;

    private static readonly Color Dim = new(0, 0, 0, 0.45f);

    private static readonly Color PanelFill = new(0.02f, 0.03f, 0.06f, 0.92f);

    private static readonly Color PanelEdge = new(0.3f, 0.5f, 0.7f);

    private static readonly Color TitleColor = new(1f, 0.85f, 0.3f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    public event Action? Confirmed;

    public event Action? Cancelled;

    public void Open()
    {
        Visible = true;
        QueueRedraw();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || inputEvent is not InputEventKey key)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (!key.Pressed || key.Echo)
        {
            return;
        }

        // Enter only, not every ui_accept key: Space, the pause key, must not give the fight up.
        if (key.IsAction("ui_cancel"))
        {
            Visible = false;
            Cancelled?.Invoke();
        }
        else if (key.Keycode is Key.Enter or Key.KpEnter)
        {
            Visible = false;
            Confirmed?.Invoke();
        }
    }

    public override void _Draw()
    {
        var screen = GetViewportRect();
        var font = ThemeDB.FallbackFont;
        var lineHeight = font.GetHeight(LineSize) + 6;
        var height = font.GetHeight(TitleSize) + (2 * lineHeight) + (2 * PanelInset) + 8;
        var panel = new Rect2(screen.GetCenter() - new Vector2(PanelWidth / 2, height / 2), new Vector2(PanelWidth, height));
        DrawRect(screen, Dim);
        DrawRect(panel, PanelFill);
        DrawRect(panel, PanelEdge, false, 1);
        var width = PanelWidth - (2 * PanelInset);
        var y = panel.Position.Y + PanelInset + font.GetAscent(TitleSize);
        var x = panel.Position.X + PanelInset;
        DrawString(font, new Vector2(x, y), ScreenTexts.GiveUpTitle, HorizontalAlignment.Center, width, TitleSize, TitleColor);
        y += lineHeight + 8;
        DrawString(font, new Vector2(x, y), ScreenTexts.GiveUpBody, HorizontalAlignment.Center, width, LineSize, TextColor);
        y += lineHeight;
        DrawString(font, new Vector2(x, y), ScreenTexts.GiveUpKeys, HorizontalAlignment.Center, width, LineSize, TextColor);
    }
}
