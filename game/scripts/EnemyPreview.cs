using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the picked fight brings, on the session screen: one row per line of its roster, with the ship's icon, its name
/// and how many; for the custom fight, the player sets how many (<see cref="LineupRows"/>). It shows who comes, not how
/// to beat them. It is as wide for every fight, so the screen does not shift when another one is picked. A few kinds show
/// large, one under the other; more show smaller, in two columns with room for ten (decision 0055).
/// </summary>
public partial class EnemyPreview : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the preview.</summary>
    public const string NodeName = "EnemyPreview";

    /// <summary>The most kinds shown at full size; a random fight has more.</summary>
    private const int MaxLargeRows = 3;

    /// <summary>Rows of a column at the small size.</summary>
    private const int MaxSmallRows = 5;

    private const float LargeIcon = 64;

    private const float SmallIcon = 40;

    private const int LargeRowSeparation = 12;

    private const int SmallRowSeparation = 4;

    /// <summary>Two columns of small rows.</summary>
    private const float Width = 620;

    private FightPreview? _shown;

    private VBoxContainer? _rows;

    private Lineup? _lineup;

    private double? _randomBudget;

    /// <summary>The custom fight's enemies after the player changed them.</summary>
    public event Action<Lineup>? LineupChanged;

    /// <summary>The roster on show; read by the shell flow check.</summary>
    public IReadOnlyList<RosterLine> Shown => _shown?.Roster ?? [];

    /// <summary>The custom fight's rows, or null while another fight is on show; read by the custom fight check.</summary>
    public LineupRows? LineupRows => _rows as LineupRows;

    /// <summary>Sets what the custom fight shows; call it before the preview enters the tree.</summary>
    /// <param name="lineup">The enemies picked for the custom fight so far; null without one.</param>
    /// <param name="randomBudget">What a random fight spends, or null when there is none to compare with.</param>
    public void Setup(Lineup? lineup, double? randomBudget)
    {
        _lineup = lineup;
        _randomBudget = randomBudget;
    }

    public override void _Ready()
    {
        Name = NodeName;
        CustomMinimumSize = new Vector2(Width, 0);
        AddChild(new Label { Text = ScreenTexts.PreviewHeading });
        Fill();
    }

    /// <summary>Shows the fight's roster in place of the one before.</summary>
    public void Show(FightPreview preview)
    {
        _shown = preview;
        if (IsInsideTree())
        {
            Fill();
        }
    }

    private void Fill()
    {
        _rows?.QueueFree();
        var custom = _shown?.Fight.Custom is not null;
        _rows = custom && _lineup is not null ? CreateLineupRows(_lineup) : CreateRosterRows();
        _rows.AddThemeConstantOverride("separation", SmallRowSeparation);
        AddChild(_rows);
    }

    private VBoxContainer CreateRosterRows()
    {
        var large = Shown.Count <= MaxLargeRows;
        var columns = new CellColumns();
        columns.Fill(
            Shown.Select(line => CreateRosterRow(line, large ? LargeIcon : SmallIcon)),
            large ? MaxLargeRows : MaxSmallRows,
            large ? LargeRowSeparation : SmallRowSeparation);
        var rows = new VBoxContainer();
        rows.AddChild(columns);
        return rows;
    }

    private static RosterRow CreateRosterRow(RosterLine line, float iconSize)
    {
        var row = new RosterRow();
        row.Setup(line, iconSize, new Label { Text = ScreenTexts.RosterCount(line), VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    private LineupRows CreateLineupRows(Lineup lineup)
    {
        var rows = new LineupRows();
        rows.Setup(lineup, _randomBudget, SmallIcon, MaxSmallRows, SmallRowSeparation);
        rows.LineupChanged += OnLineupChanged;
        return rows;
    }

    private void OnLineupChanged(Lineup lineup)
    {
        _lineup = lineup;
        LineupChanged?.Invoke(lineup);
    }
}
