using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the picked fight brings, on the session screen: one row per line of its roster, with the ship's icon, its name
/// and how many. It shows who comes, not how to beat them. It is as wide for every fight, so the screen does not shift
/// when another one is picked, and its rows are smaller when there are many, so it is never taller than the fight list.
/// </summary>
public partial class EnemyPreview : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the preview.</summary>
    public const string NodeName = "EnemyPreview";

    /// <summary>The most rows shown at full size; a random fight has more.</summary>
    private const int MaxLargeRows = 3;

    private const float LargeIcon = 64;

    private const float SmallIcon = 40;

    private const int LargeRowSeparation = 12;

    private const int SmallRowSeparation = 4;

    /// <summary>Pixels between a row's icon, name and count.</summary>
    private const int CellSeparation = 12;

    private const float Width = 310;

    private const float NameWidth = 160;

    private readonly VBoxContainer _rows = new();

    private IReadOnlyList<RosterLine> _shown = [];

    /// <summary>The roster on show; read by the shell flow check.</summary>
    public IReadOnlyList<RosterLine> Shown => _shown;

    public override void _Ready()
    {
        Name = NodeName;
        CustomMinimumSize = new Vector2(Width, 0);
        AddChild(new Label { Text = ScreenTexts.PreviewHeading });
        AddChild(_rows);
        Fill();
    }

    /// <summary>Shows the fight's roster in place of the one before.</summary>
    public void Show(FightPreview preview)
    {
        _shown = preview.Roster;
        if (IsInsideTree())
        {
            Fill();
        }
    }

    private void Fill()
    {
        foreach (var row in _rows.GetChildren())
        {
            row.QueueFree();
        }

        var large = _shown.Count <= MaxLargeRows;
        _rows.AddThemeConstantOverride("separation", large ? LargeRowSeparation : SmallRowSeparation);
        foreach (var line in _shown)
        {
            _rows.AddChild(CreateRow(line, large ? LargeIcon : SmallIcon));
        }
    }

    private static HBoxContainer CreateRow(RosterLine line, float iconSize)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", CellSeparation);
        var icon = new RosterIcon();
        icon.Setup(line, iconSize);
        row.AddChild(icon);
        row.AddChild(new Label { Text = ScreenTexts.RosterName(line), VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(NameWidth, 0) });
        row.AddChild(new Label { Text = ScreenTexts.RosterCount(line), VerticalAlignment = VerticalAlignment.Center });
        return row;
    }
}
