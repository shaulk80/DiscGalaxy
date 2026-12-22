using System;
using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the picked fight brings, on the session screen: one row per line of its roster, with the ship's icon, its name
/// and how many; for the custom fight, the player sets how many (<see cref="LineupRows"/>). It shows who comes, not how
/// to beat them. It is as wide for every fight, so the screen does not shift when another one is picked, and its rows are
/// smaller when there are many, so it is never taller than the fight list.
/// </summary>
public partial class EnemyPreview : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the preview.</summary>
    public const string NodeName = "EnemyPreview";

    /// <summary>The most rows shown at full size; a random fight has more.</summary>
    private const int MaxLargeRows = 3;

    private const float LargeIcon = 64;

    private const float SmallIcon = 40;

    /// <summary>The custom fight has a line under its rows, so six of them are no taller than the fight list only at this size.</summary>
    private const float LineupIcon = 36;

    private const int LargeRowSeparation = 12;

    private const int SmallRowSeparation = 4;

    private const float Width = 310;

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
        var large = Shown.Count <= MaxLargeRows;
        _rows = custom && _lineup is not null ? CreateLineupRows(_lineup) : CreateRosterRows(large ? LargeIcon : SmallIcon);
        _rows.AddThemeConstantOverride("separation", large ? LargeRowSeparation : SmallRowSeparation);
        AddChild(_rows);
    }

    private VBoxContainer CreateRosterRows(float iconSize)
    {
        var rows = new VBoxContainer();
        foreach (var line in Shown)
        {
            var row = new RosterRow();
            row.Setup(line, iconSize, new Label { Text = ScreenTexts.RosterCount(line), VerticalAlignment = VerticalAlignment.Center });
            rows.AddChild(row);
        }

        return rows;
    }

    private LineupRows CreateLineupRows(Lineup lineup)
    {
        var rows = new LineupRows();
        rows.Setup(lineup, _randomBudget, LineupIcon);
        rows.LineupChanged += OnLineupChanged;
        return rows;
    }

    private void OnLineupChanged(Lineup lineup)
    {
        _lineup = lineup;
        LineupChanged?.Invoke(lineup);
    }
}
