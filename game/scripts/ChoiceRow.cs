using System;
using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// One gameplay option on the Settings screen: its name and a button per value side by side, the current one pressed.
/// The row takes the focus as a whole, like a slider: Left and Right pick the value beside the current one, and stop at
/// the ends; the mouse picks any.
/// </summary>
public partial class ChoiceRow : HBoxContainer
{
    private readonly ButtonGroup _group = new();

    private readonly List<Button> _buttons = [];

    private string _title = string.Empty;

    private IReadOnlyList<string> _options = [];

    /// <summary>The index of the value picked, on every change.</summary>
    public event Action<int>? Picked;

    /// <summary>The values' buttons from left to right; read by the shell flow check.</summary>
    public IReadOnlyList<Button> Buttons => _buttons;

    /// <summary>The index of the current value.</summary>
    public int Current { get; private set; }

    /// <summary>Sets what the row offers; call it before the row enters the tree.</summary>
    /// <param name="current">The index of the value set so far.</param>
    public void Setup(string title, IReadOnlyList<string> options, int current)
    {
        _title = title;
        _options = options;
        Current = current;
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", SettingsLayout.Separation);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        FocusMode = FocusModeEnum.All;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
        AddChild(new Label { Text = _title, CustomMinimumSize = SettingsLayout.NameSize });
        var buttons = new HBoxContainer { CustomMinimumSize = SettingsLayout.ChoiceSize };
        AddChild(buttons);
        for (var index = 0; index < _options.Count; index++)
        {
            var button = CreateButton(index);
            _buttons.Add(button);
            buttons.AddChild(button);
        }
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        var step = StepOf(inputEvent);
        if (step == 0)
        {
            return;
        }

        AcceptEvent();
        Pick(Math.Clamp(Current + step, 0, _options.Count - 1));
    }

    public override void _Draw()
    {
        if (HasFocus())
        {
            DrawStyleBox(GetThemeStylebox("focus", "Button"), new Rect2(Vector2.Zero, Size));
        }
    }

    private static int StepOf(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_left", allowEcho: true))
        {
            return -1;
        }

        return inputEvent.IsActionPressed("ui_right", allowEcho: true) ? 1 : 0;
    }

    private void Pick(int index)
    {
        if (index == Current)
        {
            return;
        }

        Current = index;
        _buttons[index].ButtonPressed = true;
        Picked?.Invoke(index);
    }

    private Button CreateButton(int index)
    {
        var button = new Button
        {
            Text = _options[index],
            ToggleMode = true,
            ButtonGroup = _group,
            ButtonPressed = index == Current,
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        PickStyles.Apply(button);
        button.Pressed += () =>
        {
            GrabFocus();
            Pick(index);
        };
        return button;
    }
}
