using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The Settings screen: a slider for each volume (Master, Effects, Music), the gameplay options (<see cref="GameplayRows"/>)
/// and a Back button, centered. The first slider has the focus; Up and Down move between the rows, Left and Right change
/// one, Esc goes back. Each change is reported at once, so a volume is heard at once; the router saves the settings when
/// the screen is left.
/// </summary>
public partial class SettingsScreen : Control, IFlowScreen
{
    private const int TitleFontSize = 40;

    private const int HeadingFontSize = 20;

    private const int RowSeparation = 12;

    private static readonly Vector2 ButtonSize = new(240, 40);

    private PlayerSettings _settings = PlayerSettings.Defaults;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>The settings with the change, on every change of a row.</summary>
    public event Action<PlayerSettings>? SettingsChanged;

    /// <summary>Sets the values the rows start at; call it before the screen enters the tree.</summary>
    public void Setup(PlayerSettings settings)
    {
        _settings = settings;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", RowSeparation);
        center.AddChild(column);

        var title = new Label { Text = SettingsTexts.Title, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", TitleFontSize);
        column.AddChild(title);
        column.AddChild(new Label { Text = SettingsTexts.Body, HorizontalAlignment = HorizontalAlignment.Center });
        column.AddChild(CreateHeading(SettingsTexts.SoundHeading));
        AddVolumeRows(column);
        column.AddChild(CreateHeading(SettingsTexts.GameplayHeading));
        AddGameplayRows(column);
        column.AddChild(CreateBackButton());
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        ActionRequested?.Invoke(FlowAction.Back);
    }

    private void AddVolumeRows(VBoxContainer column)
    {
        VolumeRow? first = null;
        foreach (var channel in Enum.GetValues<VolumeChannel>())
        {
            var row = new VolumeRow();
            row.Setup(channel, _settings.Volume(channel));
            row.VolumeChanged += OnVolumeChanged;
            column.AddChild(row);
            first ??= row;
        }

        first?.Slider.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void AddGameplayRows(VBoxContainer column)
    {
        var rows = new GameplayRows();
        rows.Setup(_settings);
        rows.AddThemeConstantOverride("separation", RowSeparation);
        rows.Changed += Change;
        column.AddChild(rows);
    }

    private void OnVolumeChanged(VolumeChannel channel, int percent)
    {
        Change(settings => settings.WithVolume(channel, percent));
    }

    private void Change(Func<PlayerSettings, PlayerSettings> change)
    {
        _settings = change(_settings);
        SettingsChanged?.Invoke(_settings);
    }

    private static Label CreateHeading(string text)
    {
        var heading = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", HeadingFontSize);
        return heading;
    }

    private CenterContainer CreateBackButton()
    {
        var button = new Button { Text = ScreenTexts.ButtonLabel(FlowAction.Back), CustomMinimumSize = ButtonSize };
        button.Pressed += () => ActionRequested?.Invoke(FlowAction.Back);
        var center = new CenterContainer();
        center.AddChild(button);
        return center;
    }
}
