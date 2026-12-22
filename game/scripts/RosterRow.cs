using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>A row of the session screen's preview: the ship's icon, its name, then how many come.</summary>
public partial class RosterRow : HBoxContainer
{
    /// <summary>Pixels between a row's icon, name and count.</summary>
    private const int CellSeparation = 12;

    private const float NameWidth = 160;

    /// <summary>Fills the row; call it before the row enters the tree.</summary>
    /// <param name="iconSize">The icon's width and height, in pixels.</param>
    /// <param name="amount">Shows how many come, at the end of the row.</param>
    public void Setup(RosterLine line, float iconSize, Control amount)
    {
        AddThemeConstantOverride("separation", CellSeparation);
        var icon = new RosterIcon();
        icon.Setup(line, iconSize);
        AddChild(icon);
        AddChild(new Label { Text = ScreenTexts.RosterName(line), VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(NameWidth, 0) });
        AddChild(amount);
    }
}
