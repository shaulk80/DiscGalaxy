using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The fight list of the session screen: each group's name, then a button per fight in it; one fight is picked at a
/// time. Pressing a fight's button reports the fight. The groups fill up to three columns, so the list fits a
/// 720-pixel-high window: whole groups in their order, split where the tallest column is shortest.
/// </summary>
public partial class FightListView : HBoxContainer
{
    private const int ColumnSeparation = 24;

    private const int MaxColumns = 3;

    /// <summary>Just wide enough for the longest fight name, so three columns and the preview fit a 1280-pixel-wide window.</summary>
    private static readonly Vector2 ButtonSize = new(230, 0);

    private readonly ButtonGroup _picked = new();

    private readonly Dictionary<string, Button> _buttons = [];

    private IReadOnlyList<FightGroupPreview> _groups = [];

    private string? _fightId;

    /// <summary>Sets the fights to list; call it before the list enters the tree.</summary>
    /// <param name="fightId">The fight picked so far; its button starts pressed.</param>
    public void Setup(IReadOnlyList<FightGroupPreview> groups, string? fightId)
    {
        _groups = groups;
        _fightId = fightId;
    }

    /// <summary>The fight whose button was pressed.</summary>
    public event Action<FightPreview>? FightPicked;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", ColumnSeparation);
        foreach (var column in Columns())
        {
            FillColumn(column);
        }
    }

    /// <summary>The groups of each column: at most <see cref="MaxColumns"/>, the tallest as short as it can be.</summary>
    private List<List<FightGroupPreview>> Columns()
    {
        var maxRows = _groups.Select(Rows).DefaultIfEmpty().Max();
        var columns = ColumnsOf(maxRows);
        while (columns.Count > MaxColumns)
        {
            maxRows++;
            columns = ColumnsOf(maxRows);
        }

        return columns;
    }

    /// <summary>As many columns as the groups need when none has more rows than that; no single group may have more.</summary>
    private List<List<FightGroupPreview>> ColumnsOf(int maxRows)
    {
        var columns = new List<List<FightGroupPreview>>();
        foreach (var group in _groups)
        {
            if (columns.Count == 0 || columns[^1].Sum(Rows) + Rows(group) > maxRows)
            {
                columns.Add([]);
            }

            columns[^1].Add(group);
        }

        return columns;
    }

    private void FillColumn(IEnumerable<FightGroupPreview> groups)
    {
        var column = new VBoxContainer();
        AddChild(column);
        foreach (var group in groups)
        {
            column.AddChild(new Label { Text = ScreenTexts.GroupName(group.Group) });
            foreach (var preview in group.Fights)
            {
                column.AddChild(CreateButton(preview));
            }
        }
    }

    /// <summary>Presses the fight's button as the player would; false, and nothing changes, for an id the list does not have.</summary>
    public bool Pick(string fightId)
    {
        if (!_buttons.TryGetValue(fightId, out var button))
        {
            return false;
        }

        // Setting ButtonPressed lets go of the group's other button (SetPressedNoSignal would not); only a click emits Pressed.
        button.ButtonPressed = true;
        FightPicked?.Invoke(Find(fightId));
        return true;
    }

    /// <summary>The rows a group takes: its name and a button per fight.</summary>
    private static int Rows(FightGroupPreview group)
    {
        return group.Fights.Count + 1;
    }

    private Button CreateButton(FightPreview preview)
    {
        var id = preview.Fight.Id;
        var button = new Button
        {
            Text = preview.Fight.Name,
            ToggleMode = true,
            ButtonGroup = _picked,
            ButtonPressed = id == _fightId,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = ButtonSize,
        };
        button.Pressed += () => FightPicked?.Invoke(preview);
        _buttons[id] = button;
        return button;
    }

    private FightPreview Find(string fightId)
    {
        return _groups.SelectMany(group => group.Fights).First(preview => preview.Fight.Id == fightId);
    }
}
