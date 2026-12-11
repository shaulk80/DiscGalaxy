using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The Settings screen: a slider for each volume (Master, Effects, Music) and a Back button, centered. The first slider
/// has the focus; Up and Down move between the rows, Left and Right change a volume, Esc goes back. Each change is
/// reported at once, so it is heard at once; the router saves the settings when the screen is left.
/// </summary>
public partial class SettingsScreen : Control, IFlowScreen
{
    private const int TitleFontSize = 40;

    private static readonly Vector2 ButtonSize = new(240, 40);

    private PlayerSettings _settings = PlayerSettings.Defaults;

    public event Action<FlowAction>? ActionRequested;

    /// <summary>The settings with the changed volume, on every change of a slider.</summary>
    public event Action<PlayerSettings>? SettingsChanged;

    /// <summary>Sets the volumes the sliders start at; call it before the screen enters the tree.</summary>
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
        column.AddThemeConstantOverride("separation", 16);
        center.AddChild(column);

        var title = new Label { Text = ScreenTexts.SettingsTitle, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", TitleFontSize);
        column.AddChild(title);
        column.AddChild(new Label { Text = ScreenTexts.SettingsBody, HorizontalAlignment = HorizontalAlignment.Center });
        AddVolumeRows(column);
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

    private void OnVolumeChanged(VolumeChannel channel, int percent)
    {
        _settings = _settings.WithVolume(channel, percent);
        SettingsChanged?.Invoke(_settings);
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
