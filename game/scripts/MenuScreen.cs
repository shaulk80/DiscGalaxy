using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A menu built in code: title, text, optional extra controls (the session screen's fights and slots) and a column
/// of buttons, centered. The first button that can be pressed has the focus.
/// Arrow keys and Enter work through button focus; Esc picks the cancel action when there is one.
/// </summary>
public partial class MenuScreen : Control, IFlowScreen
{
    private const int TitleFontSize = 40;

    private static readonly Vector2 ButtonSize = new(240, 40);

    private MenuContent? _content;

    private Control? _extra;

    private readonly Dictionary<FlowAction, Button> _buttons = [];

    private readonly HashSet<FlowAction> _disabled = [];

    public event Action<FlowAction>? ActionRequested;

    /// <summary>Sets what the menu shows; call it before the menu enters the tree.</summary>
    /// <param name="extra">Shown between the text and the buttons, or null for none.</param>
    public void Setup(MenuContent content, Control? extra = null)
    {
        _content = content;
        _extra = extra;
    }

    /// <summary>Greys an action's button out, or makes it work again; it may be called before the menu enters the tree.</summary>
    public void SetEnabled(FlowAction action, bool enabled)
    {
        if (enabled)
        {
            _disabled.Remove(action);
        }
        else
        {
            _disabled.Add(action);
        }

        if (_buttons.TryGetValue(action, out var button))
        {
            button.Disabled = !enabled;
        }
    }

    public override void _Ready()
    {
        if (_content is null)
        {
            GD.PushError("MenuScreen entered the tree without content.");
            return;
        }

        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 16);
        center.AddChild(column);

        column.AddChild(CreateLabel(_content.Title, TitleFontSize));
        column.AddChild(CreateLabel(_content.Body, null));
        if (_extra is not null)
        {
            column.AddChild(_extra);
        }

        AddButtons(column, _content);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_content?.CancelAction is not { } cancel || !inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        ActionRequested?.Invoke(cancel);
    }

    private void AddButtons(VBoxContainer column, MenuContent content)
    {
        foreach (var action in content.Actions)
        {
            var button = new Button { Text = ScreenTexts.ButtonLabel(action), CustomMinimumSize = ButtonSize, Disabled = _disabled.Contains(action) };
            button.Pressed += () => ActionRequested?.Invoke(action);
            column.AddChild(button);
            _buttons[action] = button;
        }

        var first = content.Actions.Select(action => _buttons[action]).FirstOrDefault(button => !button.Disabled);
        first?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private static Label CreateLabel(string text, int? fontSize)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        if (fontSize is { } size)
        {
            label.AddThemeFontSizeOverride("font_size", size);
        }

        return label;
    }
}
