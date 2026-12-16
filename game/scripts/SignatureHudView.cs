using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The hull's signature system on the HUD (decision 0033): a box with its key and name, where it stands and a bar.
/// Running, the bar drains in the system's color (Overcharge gold, Ram orange, Reflect mint) with the seconds left; in Overcharge's aftermath it drains in grey ("no recharge");
/// cooling down, it fills in blue with the seconds to wait; ready, it is full and the box bright. Hidden for a hull
/// without a signature system.
/// </summary>
public partial class SignatureHudView : Control
{
    private const float BarHeight = 4;

    private const float TextInset = 6;

    private const int FontSize = 14;

    private static readonly Color BrightColor = new(1f, 0.85f, 0.3f);

    private static readonly Color IdleColor = new(0.35f, 0.4f, 0.5f);

    private static readonly Color TextColor = new(0.85f, 0.9f, 1f);

    private static readonly Color ReadyColor = new(0.3f, 0.75f, 1f);

    private SignatureParameters? _parameters;

    private Signature _signature;

    /// <summary>Where the system stands as shown now; read by the overcharge check.</summary>
    public SignaturePhase PhaseShown => _signature.Phase;

    /// <param name="parameters">The hull's signature system; null hides the box.</param>
    public void SetSignature(SignatureParameters? parameters, Signature signature)
    {
        Visible = parameters is not null;
        if (parameters == _parameters && signature == _signature)
        {
            return;
        }

        _parameters = parameters;
        _signature = signature;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_parameters is not { } parameters)
        {
            return;
        }

        var phase = _signature.Phase;
        var bright = phase is SignaturePhase.Ready or SignaturePhase.Running;
        var box = new Rect2(Vector2.Zero, Size);
        DrawRect(box, bright ? BrightColor : IdleColor, false, bright ? 2 : 1);

        var font = ThemeDB.FallbackFont;
        var width = Size.X - (2 * TextInset);
        var baseline = new Vector2(TextInset, ((Size.Y - BarHeight + font.GetAscent(FontSize)) / 2) - 1);
        DrawString(font, baseline, $"F  {parameters.Name}", HorizontalAlignment.Left, width, FontSize, bright ? TextColor : IdleColor);
        DrawString(font, baseline, Status(phase), HorizontalAlignment.Right, width, FontSize, TextColor);

        var bar = new Rect2(0, Size.Y - BarHeight, Size.X * (float)BarFraction(parameters, phase), BarHeight);
        DrawRect(bar, BarColor(parameters.Kind, phase));
    }

    private string Status(SignaturePhase phase)
    {
        return phase switch
        {
            SignaturePhase.Running => $"{_signature.Running:0.0} s",
            SignaturePhase.Afterward => $"no recharge {_signature.Afterward:0.0} s",
            SignaturePhase.Cooling => $"{_signature.Cooldown:0} s",
            _ => "ready",
        };
    }

    /// <summary>The share of the bar filled: the time left of the running system or its aftermath, the cooldown done, or full when ready.</summary>
    private double BarFraction(SignatureParameters parameters, SignaturePhase phase)
    {
        return phase switch
        {
            SignaturePhase.Running => _signature.Running / parameters.Seconds,
            SignaturePhase.Afterward => parameters.AfterSeconds > 0 ? _signature.Afterward / parameters.AfterSeconds : 0,
            SignaturePhase.Cooling => 1 - (_signature.Cooldown / parameters.Cooldown),
            _ => 1,
        };
    }

    private static Color BarColor(SignatureKind kind, SignaturePhase phase)
    {
        return phase switch
        {
            SignaturePhase.Running => SignatureColors.Running(kind),
            SignaturePhase.Afterward => SignatureColors.Stalled,
            _ => ReadyColor,
        };
    }
}
