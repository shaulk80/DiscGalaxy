using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A placeholder menu built in code: title, text and a column of buttons, centered.
/// Arrow keys and Enter work through button focus; Esc picks the cancel action when there is one.
/// </summary>
public partial class MenuScreen : Control, IFlowScreen
{
    private const int TitleFontSize = 40;

    private static readonly Vector2 ButtonSize = new(240, 40);

    private MenuContent? _content;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>Sets what the menu shows; call it before the menu enters the tree.</summary>
    public void Setup(MenuContent content)
    {
        _content = content;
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
        Button? first = null;
        foreach (var action in content.Actions)
        {
            var button = new Button { Text = ScreenTexts.ButtonLabel(action), CustomMinimumSize = ButtonSize };
            button.Pressed += () => ActionRequested?.Invoke(action);
            column.AddChild(button);
            first ??= button;
        }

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
