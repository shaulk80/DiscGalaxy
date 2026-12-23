using System;
using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The session screen's difficulty: a button per level side by side under a heading, one of them pressed. Pressing a
/// button reports its level. <see cref="Setup"/> comes before the row enters the tree.
/// </summary>
public partial class DifficultyRow : VBoxContainer
{
    /// <summary>The node name, so the loadout check can find the row.</summary>
    public const string NodeName = "DifficultyRow";

    private static readonly Vector2 ButtonSize = new(90, 0);

    private readonly ButtonGroup _group = new();

    private readonly Dictionary<Difficulty, Button> _buttons = [];

    private Difficulty _difficulty;

    /// <summary>The level whose button was pressed.</summary>
    public event Action<Difficulty>? DifficultyPicked;

    /// <summary>The levels' buttons; read by the loadout check.</summary>
    public IReadOnlyDictionary<Difficulty, Button> Buttons => _buttons;

    /// <param name="difficulty">The level picked so far; its button starts pressed.</param>
    public void Setup(Difficulty difficulty)
    {
        _difficulty = difficulty;
    }

    public override void _Ready()
    {
        Name = NodeName;
        AddChild(new Label { Text = ScreenTexts.DifficultyHeading });
        var row = new HBoxContainer();
        AddChild(row);
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var button = CreateButton(difficulty);
            _buttons[difficulty] = button;
            row.AddChild(button);
        }
    }

    /// <summary>Presses the level's button as the player would.</summary>
    public void Pick(Difficulty difficulty)
    {
        // Setting ButtonPressed lets go of the group's other button (SetPressedNoSignal would not); only a click emits Pressed.
        _buttons[difficulty].ButtonPressed = true;
        DifficultyPicked?.Invoke(difficulty);
    }

    private Button CreateButton(Difficulty difficulty)
    {
        var button = new Button
        {
            Text = ScreenTexts.DifficultyName(difficulty),
            ToggleMode = true,
            ButtonGroup = _group,
            ButtonPressed = difficulty == _difficulty,
            CustomMinimumSize = ButtonSize,
        };
        PickStyles.Apply(button);
        button.Pressed += () => DifficultyPicked?.Invoke(difficulty);
        return button;
    }
}
