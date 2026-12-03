using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The shared energy bar on the HUD: an outline, a fill for the energy left and the amount as text. The fill turns
/// red while the afterburner is locked out (the bar ran empty under it and Shift is still held).
/// </summary>
public partial class EnergyBarView : Control
{
    private const float TextGap = 8;

    private const int FontSize = 14;

    private static readonly Color OutlineColor = new(0.3f, 0.5f, 0.7f);

    private static readonly Color FillColor = new(0.3f, 0.75f, 1f);

    private static readonly Color LockedColor = new(1f, 0.3f, 0.25f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private EnergyBar _energy;

    private bool _lockedOut;

    /// <summary>The fill now, 0 to 1; read by the flight check.</summary>
    public double Fraction => _energy.Fraction;

    public void SetEnergy(EnergyBar energy, bool lockedOut)
    {
        if (energy == _energy && lockedOut == _lockedOut)
        {
            return;
        }

        _energy = energy;
        _lockedOut = lockedOut;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        var label = $"Energy {_energy.Amount:0}";
        var labelWidth = font.GetStringSize("Energy 000", HorizontalAlignment.Left, -1, FontSize).X;
        var baseline = (Size.Y + font.GetAscent(FontSize) - font.GetDescent(FontSize)) / 2;
        DrawString(font, new Vector2(0, baseline), label, HorizontalAlignment.Left, -1, FontSize, TextColor);

        var bar = new Rect2(labelWidth + TextGap, 0, Size.X - labelWidth - TextGap, Size.Y);
        var fill = bar with { Size = new Vector2(bar.Size.X * (float)_energy.Fraction, bar.Size.Y) };
        DrawRect(fill, _lockedOut ? LockedColor : FillColor);
        DrawRect(bar, OutlineColor, false, 1);
    }
}
