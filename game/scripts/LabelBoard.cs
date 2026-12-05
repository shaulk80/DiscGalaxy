using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Places the tactical pause's small labels in a field of the screen: each label is kept inside the field and moved
/// by whole lines until it clears the labels placed before it, so the earlier (nearer) targets keep theirs in place.
/// </summary>
public sealed class LabelBoard(CanvasItem canvas, Rect2 field)
{
    private const int FontSize = 13;

    /// <summary>How often a label is moved aside before it is drawn where it is.</summary>
    private const int MaxShifts = 8;

    private static readonly Color Shade = new(0, 0, 0, 0.6f);

    private readonly List<Rect2> _taken = [];

    private readonly Font _font = ThemeDB.FallbackFont;

    public float LineHeight => _font.GetHeight(FontSize);

    /// <summary>Keeps labels out of a part of the field, such as the HUD in its corner.</summary>
    public void Reserve(Rect2 area)
    {
        _taken.Add(area);
    }

    public Vector2 Measure(string text)
    {
        return _font.GetStringSize(text, HorizontalAlignment.Left, -1, FontSize);
    }

    /// <param name="box">Where the text should go, from <see cref="Measure"/>; it is clamped into the field.</param>
    /// <param name="shiftDirection">-1 moves the text up to clear another label, 1 down.</param>
    public void Draw(string text, Rect2 box, Color color, int shiftDirection)
    {
        var x = Mathf.Clamp(box.Position.X, field.Position.X, Mathf.Max(field.Position.X, field.End.X - box.Size.X));
        var y = Mathf.Clamp(box.Position.Y, field.Position.Y, Mathf.Max(field.Position.Y, field.End.Y - box.Size.Y));
        var placed = new Rect2(x, y, box.Size);
        for (var shift = 0; shift < MaxShifts && _taken.Exists(other => other.Intersects(placed)); shift++)
        {
            placed.Position += new Vector2(0, shiftDirection * box.Size.Y);
        }

        _taken.Add(placed);
        var baseline = placed.Position + new Vector2(0, _font.GetAscent(FontSize));
        canvas.DrawString(_font, baseline + Vector2.One, text, HorizontalAlignment.Left, -1, FontSize, Shade);
        canvas.DrawString(_font, baseline, text, HorizontalAlignment.Left, -1, FontSize, color);
    }

    /// <summary>A label centered on a point, its bottom at the point's height.</summary>
    public void DrawAbove(string text, Vector2 bottomCenter, Color color)
    {
        var size = Measure(text);
        Draw(text, new Rect2(bottomCenter - new Vector2(size.X / 2, size.Y), size), color, -1);
    }
}
