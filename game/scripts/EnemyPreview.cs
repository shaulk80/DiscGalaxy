using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the picked fight brings, on the session screen: one row per line of its roster, with the ship's icon, its name
/// and how many. It shows who comes, not how to beat them.
/// </summary>
public partial class EnemyPreview : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the preview.</summary>
    public const string NodeName = "EnemyPreview";

    private const int RowSeparation = 12;

    private readonly VBoxContainer _rows = new();

    private IReadOnlyList<RosterLine> _shown = [];

    /// <summary>The roster on show; read by the shell flow check.</summary>
    public IReadOnlyList<RosterLine> Shown => _shown;

    public override void _Ready()
    {
        Name = NodeName;
        AddChild(new Label { Text = ScreenTexts.PreviewHeading });
        _rows.AddThemeConstantOverride("separation", RowSeparation);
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

        foreach (var line in _shown)
        {
            _rows.AddChild(CreateRow(line));
        }
    }

    private static HBoxContainer CreateRow(RosterLine line)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", RowSeparation);
        var icon = new RosterIcon();
        icon.Setup(line);
        row.AddChild(icon);
        row.AddChild(new Label { Text = ScreenTexts.RosterName(line), VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(220, 0) });
        row.AddChild(new Label { Text = ScreenTexts.RosterCount(line.Count), VerticalAlignment = VerticalAlignment.Center });
        return row;
    }
}
