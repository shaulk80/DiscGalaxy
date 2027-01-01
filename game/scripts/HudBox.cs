using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What a HUD box of a ship system shows (the signature system, the shield, the drift): its name on the left, where it stands on
/// the right and a bar along the bottom. A bright box can be used or works now; a dull one has to wait.
/// </summary>
/// <param name="Fraction">The share of the bar filled, 0 to 1.</param>
public readonly record struct HudBox(string Name, string Status, bool Bright, double Fraction, Color BarColor)
{
    /// <summary>The bar of a system that is ready or cooling down.</summary>
    public static readonly Color ReadyColor = new(0.3f, 0.75f, 1f);

    /// <summary>The frame's color, or null for the color of a bright or a dull box.</summary>
    public Color? FrameColor { get; init; }

    private const float BarHeight = 4;

    private const float TextInset = 6;

    private const int FontSize = 14;

    private static readonly Color BrightColor = new(1f, 0.85f, 0.3f);

    private static readonly Color IdleColor = new(0.35f, 0.4f, 0.5f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    /// <summary>Draws the box over the whole control; call it from the control's _Draw.</summary>
    public void Draw(Control control)
    {
        var size = control.Size;
        HudShade.Draw(control, new Rect2(Vector2.Zero, size));
        control.DrawRect(new Rect2(Vector2.Zero, size), FrameColor ?? (Bright ? BrightColor : IdleColor), false, Bright ? 2 : 1);

        var font = ThemeDB.FallbackFont;
        var width = size.X - (2 * TextInset);
        var baseline = new Vector2(TextInset, ((size.Y - BarHeight + font.GetAscent(FontSize)) / 2) - 1);
        control.DrawString(font, baseline, Name, HorizontalAlignment.Left, width, FontSize, Bright ? TextColor : IdleColor);
        control.DrawString(font, baseline, Status, HorizontalAlignment.Right, width, FontSize, TextColor);
        control.DrawRect(new Rect2(0, size.Y - BarHeight, size.X * (float)Fraction, BarHeight), BarColor);
    }
}
