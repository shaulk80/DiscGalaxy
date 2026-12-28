using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A choice on the session screen in one line, since the screen has no height to spare: its name, then a button per value,
/// one of them pressed. Pressing a button reports its value. The base of <see cref="DifficultyRow"/> and <see cref="ArenaRow"/>, which know what the values
/// are and set them before the row enters the tree.
/// </summary>
public abstract partial class PickRow : HBoxContainer
{
    /// <summary>Room for the longest name, so the buttons of the rows below each other line up.</summary>
    private static readonly Vector2 HeadingSize = new(80, 0);

    private readonly ButtonGroup _group = new();

    private readonly List<Button> _buttons = [];

    private string _heading = string.Empty;

    private IReadOnlyList<string> _names = [];

    private int _picked;

    private float _buttonWidth;

    /// <summary>The values' buttons from left to right; read by the loadout check.</summary>
    public IReadOnlyList<Button> Buttons => _buttons;

    public override void _Ready()
    {
        AddChild(new Label { Text = _heading, CustomMinimumSize = HeadingSize });
        for (var index = 0; index < _names.Count; index++)
        {
            var button = CreateButton(index);
            _buttons.Add(button);
            AddChild(button);
        }
    }

    /// <param name="names">What the buttons say, from left to right.</param>
    /// <param name="picked">The index of the value picked so far; its button starts pressed.</param>
    /// <param name="buttonWidth">Pixels; a longer name widens its button.</param>
    protected void Offer(string heading, IReadOnlyList<string> names, int picked, float buttonWidth)
    {
        _heading = heading;
        _names = names;
        _picked = picked;
        _buttonWidth = buttonWidth;
    }

    /// <summary>Presses the value's button as the player would.</summary>
    protected void Press(int index)
    {
        // Setting ButtonPressed lets go of the group's other button (SetPressedNoSignal would not); only a click emits Pressed.
        _buttons[index].ButtonPressed = true;
        OnPicked(index);
    }

    /// <summary>The value whose button was pressed.</summary>
    protected abstract void OnPicked(int index);

    private Button CreateButton(int index)
    {
        var button = new Button
        {
            Text = _names[index],
            ToggleMode = true,
            ButtonGroup = _group,
            ButtonPressed = index == _picked,
            CustomMinimumSize = new Vector2(_buttonWidth, 0),
        };
        PickStyles.Apply(button);
        button.Pressed += () => OnPicked(index);
        return button;
    }
}
