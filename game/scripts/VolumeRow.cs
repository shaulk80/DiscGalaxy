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

    private static readonly Vector2 NameSize = new(120, 0);

    private static readonly Vector2 SliderSize = new(320, 32);

    private static readonly Vector2 ValueSize = new(56, 0);

    private readonly Label _value = new() { CustomMinimumSize = ValueSize, HorizontalAlignment = HorizontalAlignment.Right };

    private readonly HSlider _slider = new()
    {
        MinValue = PlayerSettings.MinVolume,
        MaxValue = PlayerSettings.MaxVolume,
        Step = Step,
        CustomMinimumSize = SliderSize,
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
        _value.Text = ScreenTexts.Percent(percent);
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 16);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddChild(new Label { Text = ScreenTexts.VolumeName(_channel), CustomMinimumSize = NameSize });
        AddChild(_slider);
        AddChild(_value);
        _slider.ValueChanged += OnValueChanged;
    }

    private void OnValueChanged(double value)
    {
        var percent = (int)Math.Round(value);
        _value.Text = ScreenTexts.Percent(percent);
        VolumeChanged?.Invoke(_channel, percent);
    }
}
