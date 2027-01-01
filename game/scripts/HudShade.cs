using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The dark glass behind the boxes, bars and lines of the HUD, so they can be read over a star or a bright planet (decision 0073);
/// over the dark sky it hardly shows.
/// </summary>
public static class HudShade
{
    private const int OutlineSize = 5;

    private static readonly Color Glass = new(0.02f, 0.03f, 0.06f, 0.7f);

    /// <summary>Draws it behind a part of the HUD; call it before that part is drawn.</summary>
    public static void Draw(CanvasItem canvas, Rect2 area)
    {
        canvas.DrawRect(area, Glass);
    }

    /// <summary>Gives a label's letters a dark outline, for a line of text without a box.</summary>
    public static void Outline(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", Glass);
        label.AddThemeConstantOverride("outline_size", OutlineSize);
    }
}
