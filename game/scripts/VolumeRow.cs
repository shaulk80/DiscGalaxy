using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// One volume on the Settings screen: its name, a slider from 0 to 100 % and the value. With the slider focused,
/// Left and Right change it in steps; the mouse drags or clicks it.
/// </summary>
public partial class VolumeRow : HBoxContainer
{
    private const int Step = 5;

    private readonly Label _value = new() { CustomMinimumSize = SettingsLayout.ValueSize, HorizontalAlignment = HorizontalAlignment.Right };

    private readonly HSlider _slider = new()
    {
        MinValue = PlayerSettings.MinVolume,
        MaxValue = PlayerSettings.MaxVolume,
        Step = Step,
        CustomMinimumSize = SettingsLayout.SliderSize,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };

    private VolumeChannel _channel;

    /// <summary>The channel and its new percent, on every change of the slider.</summary>
    public event Action<VolumeChannel, int>? VolumeChanged;

    public HSlider Slider => _slider;

    /// <summary>Sets the channel and its percent; call it before the row enters the tree.</summary>
    public void Setup(VolumeChannel channel, int percent)
    {
        _channel = channel;
        Name = $"{channel}Volume";
        _slider.Value = percent;
        _value.Text = SettingsTexts.Percent(percent);
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", SettingsLayout.Separation);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddChild(new Label { Text = SettingsTexts.VolumeName(_channel), CustomMinimumSize = SettingsLayout.NameSize });
        AddChild(_slider);
        AddChild(_value);
        _slider.ValueChanged += OnValueChanged;
    }

    private void OnValueChanged(double value)
    {
        var percent = (int)Math.Round(value);
        _value.Text = SettingsTexts.Percent(percent);
        VolumeChanged?.Invoke(_channel, percent);
    }
}
