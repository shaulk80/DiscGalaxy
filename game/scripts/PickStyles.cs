using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The looks of the session screen's buttons of which one is picked (tabs, fights, hull cards, difficulty, arena): dark gray,
/// lighter under the mouse, and the picked one nearly black with a bright edge, so the pick reads at a glance.
/// </summary>
public static class PickStyles
{
    private const int CornerRadius = 3;

    private const int PickedEdge = 2;

    /// <summary>Pixels between a button's edge and its text, the picked one's edge included, so a pick moves nothing.</summary>
    private const float Padding = 6;

    private const float VerticalPadding = 4;

    private static readonly Color Plain = new(0.17f, 0.17f, 0.17f);

    private static readonly Color Hovered = new(0.22f, 0.22f, 0.22f);

    private static readonly Color Picked = new(0.02f, 0.02f, 0.02f);

    private static readonly Color PickedEdgeColor = new(0.45f, 0.8f, 1f);

    /// <summary>Gives the button its looks for every state but focus, which keeps the theme's.</summary>
    /// <param name="left">Pixels kept free of text at the left end, for icons.</param>
    /// <param name="right">Pixels kept free of text at the right end, for icons.</param>
    public static void Apply(Button button, float left = 0, float right = 0)
    {
        var picked = Box(Picked, left, right);
        picked.SetBorderWidthAll(PickedEdge);
        picked.BorderColor = PickedEdgeColor;
        button.AddThemeStyleboxOverride("normal", Box(Plain, left, right));
        button.AddThemeStyleboxOverride("hover", Box(Hovered, left, right));
        button.AddThemeStyleboxOverride("pressed", picked);
        button.AddThemeStyleboxOverride("hover_pressed", picked);
    }

    private static StyleBoxFlat Box(Color color, float left, float right)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = Padding + left,
            ContentMarginRight = Padding + right,
            ContentMarginTop = VerticalPadding,
            ContentMarginBottom = VerticalPadding,
        };
        box.SetCornerRadiusAll(CornerRadius);
        return box;
    }
}
