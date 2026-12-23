using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A tab or a fight of the fight list: a toggle button with small icons before or after its text, one of its group
/// pressed (<see cref="PickStyles"/>).
/// </summary>
public partial class PickButton : Button
{
    /// <summary>The icons' width and height, in pixels.</summary>
    public const float IconSize = 22;

    private const int IconSeparation = 2;

    /// <summary>Pixels between the icons and the text or the button's edge.</summary>
    private const float IconMargin = 6;

    /// <summary>Fills the button; call it before the button enters the tree.</summary>
    /// <param name="icons">Each <see cref="IconSize"/> large.</param>
    /// <param name="iconsFirst">True for icons before the text, false for icons at the button's right end.</param>
    public void Setup(string text, ButtonGroup group, IReadOnlyList<Control> icons, bool iconsFirst)
    {
        Text = text;
        ToggleMode = true;
        ButtonGroup = group;
        Alignment = HorizontalAlignment.Left;
        var width = (icons.Count * (IconSize + IconSeparation)) + IconMargin;
        PickStyles.Apply(this, iconsFirst ? width : 0, iconsFirst ? 0 : width);
        AddChild(CreateStrip(icons, iconsFirst));
    }

    /// <summary>The icons side by side over the button; they leave the mouse to it.</summary>
    private static HBoxContainer CreateStrip(IReadOnlyList<Control> icons, bool iconsFirst)
    {
        var strip = new HBoxContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
            Alignment = iconsFirst ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.End,
        };
        strip.AddThemeConstantOverride("separation", IconSeparation);
        strip.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        strip.OffsetLeft = IconMargin;
        strip.OffsetRight = -IconMargin;
        foreach (var icon in icons)
        {
            icon.MouseFilter = MouseFilterEnum.Ignore;
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            strip.AddChild(icon);
        }

        return strip;
    }
}
