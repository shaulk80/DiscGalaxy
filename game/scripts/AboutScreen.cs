using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The About screen: a scrolling text with version, privacy statement and licenses, and a Back button.
/// Esc goes back to the main menu as well; Page Up and Page Down scroll.
/// </summary>
public partial class AboutScreen : Control, IFlowScreen
{
    private const int TitleFontSize = 32;

    private const int Margin = 48;

    private const float PageFraction = 0.8f;

    private static readonly Vector2 ButtonSize = new(240, 40);

    private RichTextLabel? _textView;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>The text shown; read by the shell flow check.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>How far the text is scrolled, in pixels; read by the shell flow check.</summary>
    public double ScrollPosition => _textView?.GetVScrollBar().Value ?? 0;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Text = AboutText.Build(ProductVersion.Current);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        string[] sides = ["margin_left", "margin_right", "margin_top", "margin_bottom"];
        foreach (var side in sides)
        {
            margin.AddThemeConstantOverride(side, Margin);
        }

        AddChild(margin);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 16);
        margin.AddChild(column);

        var title = new Label { Text = $"About {LegalTexts.ProductName}", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", TitleFontSize);
        column.AddChild(title);
        _textView = CreateTextView(Text);
        column.AddChild(_textView);
        column.AddChild(CreateBackButton());
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ActionRequested?.Invoke(FlowAction.Back);
            return;
        }

        var pages = PagesRequested(inputEvent);
        if (pages != 0 && _textView is not null)
        {
            GetViewport().SetInputAsHandled();
            ScrollPages(_textView, pages);
        }
    }

    private static int PagesRequested(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_page_down", true))
        {
            return 1;
        }

        return inputEvent.IsActionPressed("ui_page_up", true) ? -1 : 0;
    }

    /// <summary>Page Up and Page Down scroll the text while the Back button keeps the focus.</summary>
    private static void ScrollPages(RichTextLabel textView, int pages)
    {
        var bar = textView.GetVScrollBar();
        bar.Value += pages * textView.Size.Y * PageFraction;
    }

    private static RichTextLabel CreateTextView(string text)
    {
        // BBCode stays off: license texts contain square brackets.
        return new RichTextLabel
        {
            Text = text,
            BbcodeEnabled = false,
            ScrollActive = true,
            SelectionEnabled = true,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.Click,
        };
    }

    private CenterContainer CreateBackButton()
    {
        var button = new Button { Text = ScreenTexts.ButtonLabel(FlowAction.Back), CustomMinimumSize = ButtonSize };
        button.Pressed += () => ActionRequested?.Invoke(FlowAction.Back);
        button.CallDeferred(Control.MethodName.GrabFocus);
        var center = new CenterContainer();
        center.AddChild(button);
        return center;
    }
}
