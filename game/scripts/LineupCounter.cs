using System;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>How many of one kind come to the custom fight, between a button for one less and one for one more.</summary>
public partial class LineupCounter : HBoxContainer
{
    private const int Separation = 4;

    private const float CountWidth = 18;

    private static readonly Vector2 ButtonSize = new(28, 0);

    private readonly Button _less = CreateButton(ScreenTexts.OneLess);

    private readonly Button _more = CreateButton(ScreenTexts.OneMore);

    private readonly Label _count = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        CustomMinimumSize = new Vector2(CountWidth, 0),
    };

    public LineupCounter()
    {
        AddThemeConstantOverride("separation", Separation);
        _less.Pressed += () => LessPressed?.Invoke();
        _more.Pressed += () => MorePressed?.Invoke();
        AddChild(_less);
        AddChild(_count);
        AddChild(_more);
    }

    public event Action? LessPressed;

    public event Action? MorePressed;

    /// <summary>The button for one less; read by the custom fight check.</summary>
    public Button Less => _less;

    /// <summary>The button for one more; read by the custom fight check.</summary>
    public Button More => _more;

    /// <summary>The count on show; read by the custom fight check.</summary>
    public string Count => _count.Text;

    /// <param name="canRemove">False greys out the button for one less.</param>
    /// <param name="canAdd">False greys out the button for one more.</param>
    public void Show(int count, bool canRemove, bool canAdd)
    {
        _count.Text = $"{count}";
        _less.Disabled = !canRemove;
        _more.Disabled = !canAdd;
    }

    private static Button CreateButton(string text)
    {
        return new Button { Text = text, CustomMinimumSize = ButtonSize, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    }
}
