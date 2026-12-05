using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A bar on the HUD, used for the shared energy bar and the hull: the caption with the amount as text, an outline
/// and a fill for the share left. The fill turns red on an alert: the afterburner or the shield is locked out (the
/// bar ran empty under it and its key is still held), or the hull is low.
/// </summary>
public partial class HudBarView : Control
{
    private const float TextGap = 8;

    private const int FontSize = 14;

    private static readonly Color OutlineColor = new(0.3f, 0.5f, 0.7f);

    private static readonly Color AlertColor = new(1f, 0.3f, 0.25f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private double _amount;

    private double _fraction;

    private bool _alert;

    /// <summary>The word in front of the amount, such as "Energy".</summary>
    [Export]
    public string Caption { get; set; } = string.Empty;

    [Export]
    public Color FillColor { get; set; } = new(0.3f, 0.75f, 1f);

    /// <summary>The fill now, 0 to 1; read by the checks.</summary>
    public double Fraction => _fraction;

    /// <param name="amount">Shown as text, rounded.</param>
    /// <param name="fraction">The share of the bar filled, 0 to 1.</param>
    /// <param name="alert">Fills the bar red.</param>
    public void SetLevel(double amount, double fraction, bool alert)
    {
        if (amount == _amount && fraction == _fraction && alert == _alert)
        {
            return;
        }

        _amount = amount;
        _fraction = fraction;
        _alert = alert;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        var label = $"{Caption} {_amount:0}";
        var labelWidth = font.GetStringSize("Energy 000", HorizontalAlignment.Left, -1, FontSize).X;
        var baseline = (Size.Y + font.GetAscent(FontSize) - font.GetDescent(FontSize)) / 2;
        DrawString(font, new Vector2(0, baseline), label, HorizontalAlignment.Left, -1, FontSize, TextColor);

        var bar = new Rect2(labelWidth + TextGap, 0, Size.X - labelWidth - TextGap, Size.Y);
        var fill = bar with { Size = new Vector2(bar.Size.X * (float)_fraction, bar.Size.Y) };
        DrawRect(fill, _alert ? AlertColor : FillColor);
        DrawRect(bar, OutlineColor, false, 1);
    }
}
