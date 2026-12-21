using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The fight list of the session screen: each group's name, then a button per fight in it; one fight is picked at a
/// time. Pressing a fight's button reports the fight. The groups fill two columns, so the list fits a 720-pixel-high
/// window: whole groups go into the first, the rest into the second, split where the taller column is shortest.
/// </summary>
public partial class FightListView : HBoxContainer
{
    private const int ColumnSeparation = 24;

    private static readonly Vector2 ButtonSize = new(260, 0);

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
        var first = FirstColumnGroups();
        FillColumn(_groups.Take(first));
        FillColumn(_groups.Skip(first));
    }

    /// <summary>How many groups go into the first column, so the taller of the two is as short as it can be.</summary>
    private int FirstColumnGroups()
    {
        return Enumerable.Range(1, Math.Max(1, _groups.Count)).MinBy(count => Math.Max(_groups.Take(count).Sum(Rows), _groups.Skip(count).Sum(Rows)));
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
