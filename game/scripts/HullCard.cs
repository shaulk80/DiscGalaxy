using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// One hull on the session screen, a toggle button: its icon (<see cref="HullIcon"/>) beside its name, hull points and
/// speed, signature system and slots by mount. The cards of one screen share a button group, so one is picked at a time.
/// </summary>
public partial class HullCard : Button
{
    private static readonly Vector2 CardSize = new(300, 112);

    private const int Padding = 8;

    private const int NameFontSize = 20;

    private static readonly string[] Sides = ["left", "top", "right", "bottom"];

    private ShipParameters? _hull;

    private float _reach = 1;

    /// <summary>The hull on the card; null until <see cref="Setup"/>.</summary>
    public ShipParameters? Hull => _hull;

    /// <summary>The lines of text the card shows, top to bottom; read by the loadout check.</summary>
    public string[] Lines { get; private set; } = [];

    /// <param name="reach">The shared reach of all the cards' icons (<see cref="HullIcon.Reach(System.Collections.Generic.IEnumerable{ShipParameters})"/>).</param>
    public void Setup(ShipParameters hull, float reach, ButtonGroup group)
    {
        _hull = hull;
        _reach = reach;
        ToggleMode = true;
        ButtonGroup = group;
        CustomMinimumSize = CardSize;
        HullCardStyles.Apply(this);
        Lines = [hull.Name, ScreenTexts.HullNumbers(hull), ScreenTexts.SignatureLine(hull), ScreenTexts.MountsLine(hull)];
    }

    public override void _Ready()
    {
        if (_hull is null)
        {
            return;
        }

        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in Sides)
        {
            margin.AddThemeConstantOverride($"margin_{side}", Padding);
        }

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Padding * 2);
        var icon = new HullIcon();
        icon.Setup(_hull, _reach);
        row.AddChild(icon);
        row.AddChild(CreateText());
        margin.AddChild(row);
        AddChild(margin);
    }

    private VBoxContainer CreateText()
    {
        var text = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        text.AddThemeConstantOverride("separation", 0);
        for (var line = 0; line < Lines.Length; line++)
        {
            var label = new Label { Text = Lines[line], MouseFilter = MouseFilterEnum.Ignore };
            if (line == 0)
            {
                label.AddThemeFontSizeOverride("font_size", NameFontSize);
            }

            text.AddChild(label);
        }

        return text;
    }
}
