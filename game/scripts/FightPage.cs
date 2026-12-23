using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The fights of one group on the session screen (<see cref="FightListView"/>): a button per fight with the ships it brings, in columns.
/// Pressing a button reports its fight. <see cref="Setup"/> comes before the page enters the tree.
/// </summary>
public partial class FightPage : CellColumns
{
    private const int MaxRows = 6;

    private const int RowSeparation = 4;

    /// <summary>Just wide enough for the longest name of a mixed fight with its icons; a wider button would widen the screen.</summary>
    public const float ButtonWidth = 252;

    private readonly Dictionary<string, Button> _buttons = [];

    /// <summary>The fight whose button was pressed.</summary>
    public event Action<FightPreview>? FightPicked;

    /// <summary>The ids of the fights whose button is pressed; read by the loadout check.</summary>
    public IReadOnlyList<string> Pressed => [.. _buttons.Where(entry => entry.Value.ButtonPressed).Select(entry => entry.Key)];

    /// <param name="picked">The button group all pages share, so one fight is picked at a time.</param>
    /// <param name="fightId">The fight picked so far; its button starts pressed when it is on this page.</param>
    public void Setup(IReadOnlyList<FightPreview> fights, ButtonGroup picked, string? fightId)
    {
        foreach (var preview in fights)
        {
            _buttons[preview.Fight.Id] = CreateButton(preview, picked, preview.Fight.Id == fightId);
        }

        Fill(_buttons.Values, MaxRows, RowSeparation);
    }

    /// <summary>Shows the fight's button as pressed; it reports nothing.</summary>
    public void Press(string fightId)
    {
        // Setting ButtonPressed lets go of the group's other button (SetPressedNoSignal would not); only a click emits Pressed.
        _buttons[fightId].ButtonPressed = true;
    }

    private Button CreateButton(FightPreview preview, ButtonGroup picked, bool isPicked)
    {
        var button = new PickButton { CustomMinimumSize = new Vector2(ButtonWidth, 0) };
        button.Setup(preview.Fight.Name, picked, FightIcons.Of(preview), iconsFirst: false);
        button.ButtonPressed = isPicked;
        button.Pressed += () => FightPicked?.Invoke(preview);
        return button;
    }
}
