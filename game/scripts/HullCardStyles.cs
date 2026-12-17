using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The looks of a hull card (<see cref="HullCard"/>): plain as the fight list's buttons, lighter under the mouse, and the
/// picked hull's card darker with a bright edge, so the pick reads at a glance on a large card.
/// </summary>
public static class HullCardStyles
{
    private const int CornerRadius = 3;

    private const int PickedEdge = 2;

    private static readonly Color Plain = new(0.17f, 0.17f, 0.17f);

    private static readonly Color Hovered = new(0.22f, 0.22f, 0.22f);

    private static readonly Color Picked = new(0.11f, 0.11f, 0.11f);

    private static readonly Color PickedEdgeColor = new(0.45f, 0.8f, 1f);

    /// <summary>Gives the card its looks for every state but focus, which keeps the theme's.</summary>
    public static void Apply(Button card)
    {
        var picked = Box(Picked);
        picked.SetBorderWidthAll(PickedEdge);
        picked.BorderColor = PickedEdgeColor;
        card.AddThemeStyleboxOverride("normal", Box(Plain));
        card.AddThemeStyleboxOverride("hover", Box(Hovered));
        card.AddThemeStyleboxOverride("pressed", picked);
        card.AddThemeStyleboxOverride("hover_pressed", picked);
    }

    private static StyleBoxFlat Box(Color color)
    {
        var box = new StyleBoxFlat { BgColor = color };
        box.SetCornerRadiusAll(CornerRadius);
        return box;
    }
}
