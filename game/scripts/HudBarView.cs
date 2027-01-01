using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A bar on the HUD, used for the shared energy bar and the hull: the caption with the amount as text, an outline
/// and a fill for the share left. The fill turns red on an alert: the afterburner is locked out (the bar ran empty
/// under it and its key is still held), or the hull is low; otherwise a tint may color it (the energy bar while
/// Overcharge runs, or while its aftermath or the raised shield stops the recharge). The bar flashes white for a moment when a hit takes its points
/// (<see cref="Flash"/>).
/// </summary>
public partial class HudBarView : Control
{
    private const double FlashSeconds = 0.3;

    private const float TextGap = 8;

    private const int FontSize = 14;

    /// <summary>Pixels the shade reaches past the caption and the bar; two bars lie 6 px apart.</summary>
    private const float ShadeMargin = 3;

    private static readonly Color OutlineColor = new(0.3f, 0.5f, 0.7f);

    private static readonly Color AlertColor = new(1f, 0.3f, 0.25f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private double _amount;

    private double _fraction;

    private bool _alert;

    private Color? _tint;

    /// <summary>Seconds the flash has left.</summary>
    private double _flash;

    /// <summary>The word in front of the amount, such as "Energy".</summary>
    [Export]
    public string Caption { get; set; } = string.Empty;

    [Export]
    public Color FillColor { get; set; } = new(0.3f, 0.75f, 1f);

    /// <summary>The fill now, 0 to 1; read by the checks.</summary>
    public double Fraction => _fraction;

    /// <summary>True for a moment after a hit took points from the bar; read by the checks.</summary>
    public bool Flashing => _flash > 0;

    /// <summary>A hit took points from the bar: it flashes white and fades back.</summary>
    public void Flash()
    {
        _flash = FlashSeconds;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_flash <= 0)
        {
            return;
        }

        _flash -= delta;
        QueueRedraw();
    }

    /// <param name="amount">Shown as text, rounded.</param>
    /// <param name="fraction">The share of the bar filled, 0 to 1.</param>
    /// <param name="alert">Fills the bar red.</param>
    /// <param name="tint">Fills the bar in this color instead of its own, unless it is red for an alert; null for its own.</param>
    public void SetLevel(double amount, double fraction, bool alert, Color? tint = null)
    {
        if (amount == _amount && fraction == _fraction && alert == _alert && tint == _tint)
        {
            return;
        }

        _amount = amount;
        _fraction = fraction;
        _alert = alert;
        _tint = tint;
        QueueRedraw();
    }

    public override void _Draw()
    {
        HudShade.Draw(this, new Rect2(Vector2.Zero, Size).Grow(ShadeMargin));
        var font = ThemeDB.FallbackFont;
        var label = $"{Caption} {_amount:0}";
        var labelWidth = font.GetStringSize("Energy 000", HorizontalAlignment.Left, -1, FontSize).X;
        var baseline = (Size.Y + font.GetAscent(FontSize) - font.GetDescent(FontSize)) / 2;
        DrawString(font, new Vector2(0, baseline), label, HorizontalAlignment.Left, -1, FontSize, TextColor);

        var bar = new Rect2(labelWidth + TextGap, 0, Size.X - labelWidth - TextGap, Size.Y);
        var fill = bar with { Size = new Vector2(bar.Size.X * (float)_fraction, bar.Size.Y) };
        var flash = (float)Mathf.Max(_flash / FlashSeconds, 0);
        DrawRect(fill, (_alert ? AlertColor : _tint ?? FillColor).Lerp(Colors.White, flash));
        DrawRect(bar, OutlineColor.Lerp(Colors.White, flash), false, 1 + flash);
    }
}
