using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The custom fight in the session screen's preview: a row per kind on offer with a counter
/// (<see cref="LineupCounter"/>), then how many ships come and what they would cost a random fight. The rows stay and
/// only their numbers change, so a pressed button keeps the focus. <see cref="Setup"/> comes before the rows enter the tree.
/// </summary>
public partial class LineupRows : VBoxContainer
{
    private readonly Dictionary<string, LineupCounter> _counters = [];

    private readonly Label _summary = new();

    private Lineup? _lineup;

    private double? _randomBudget;

    private float _iconSize;

    private int _maxRows;

    private int _rowSeparation;

    /// <summary>The lineup after a button changed it.</summary>
    public event Action<Lineup>? LineupChanged;

    /// <summary>The counter of each kind, by its id; read by the custom fight check.</summary>
    public IReadOnlyDictionary<string, LineupCounter> Counters => _counters;

    /// <summary>The line under the rows; read by the custom fight check.</summary>
    public string Summary => _summary.Text;

    /// <param name="randomBudget">What a random fight spends, or null when there is none to compare with.</param>
    /// <param name="iconSize">The icons' width and height, in pixels.</param>
    /// <param name="maxRows">At most how many kinds a column holds (<see cref="CellColumns"/>).</param>
    /// <param name="rowSeparation">Pixels between the rows of a column.</param>
    public void Setup(Lineup lineup, double? randomBudget, float iconSize, int maxRows, int rowSeparation)
    {
        _maxRows = maxRows;
        _rowSeparation = rowSeparation;
        _lineup = lineup;
        _randomBudget = randomBudget;
        _iconSize = iconSize;
    }

    public override void _Ready()
    {
        if (_lineup is null)
        {
            GD.PushError("LineupRows entered the tree without a lineup.");
            return;
        }

        var columns = new CellColumns();
        columns.Fill(_lineup.Entries.Select(CreateRow), _maxRows, _rowSeparation);
        AddChild(columns);
        AddChild(_summary);
        ShowNumbers(_lineup);
    }

    private RosterRow CreateRow(LineupEntry entry)
    {
        var id = entry.Kind.Id;
        var counter = new LineupCounter();
        counter.LessPressed += () => Change(lineup => lineup.Remove(id));
        counter.MorePressed += () => Change(lineup => lineup.Add(id));
        _counters[id] = counter;
        var row = new RosterRow();
        row.Setup(new RosterLine(RosterShip.Enemy, entry.Count, entry.Kind), _iconSize, counter);
        return row;
    }

    private void Change(Func<Lineup, Lineup> change)
    {
        if (_lineup is null)
        {
            return;
        }

        _lineup = change(_lineup);
        ShowNumbers(_lineup);
        LineupChanged?.Invoke(_lineup);
    }

    private void ShowNumbers(Lineup lineup)
    {
        foreach (var (id, counter) in _counters)
        {
            counter.Show(lineup.CountOf(id), lineup.CanRemove(id), lineup.CanAdd(id));
        }

        _summary.Text = ScreenTexts.LineupSummary(lineup, _randomBudget);
    }
}
