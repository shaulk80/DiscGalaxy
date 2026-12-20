using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The shield on the HUD (decision 0045), a box above the signature system's: while it is up the bar drains with the
/// time it has left; down, the bar fills in blue through the cooldown; ready, it is full and the box bright.
/// </summary>
public partial class ShieldHudView : Control
{
    private static readonly Color UpColor = new(0.6f, 0.9f, 1f);

    private ShieldParameters? _parameters;

    /// <summary>The shield as shown now; read by the shield check.</summary>
    public Shield Shown { get; private set; }

    /// <param name="parameters">The hull's shield; null, before the fight began, draws nothing.</param>
    public void SetShield(ShieldParameters? parameters, Shield shield)
    {
        if (parameters == _parameters && shield == Shown)
        {
            return;
        }

        _parameters = parameters;
        Shown = shield;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_parameters is not { } parameters)
        {
            return;
        }

        var waits = !Shown.On && (Shown.LockedOut || Shown.Cooldown > 0);
        new HudBox("Shield", ScreenTexts.ShieldStatus(Shown, parameters), !waits, BarFraction(parameters), Shown.On ? UpColor : HudBox.ReadyColor).Draw(this);
    }

    /// <summary>The share of its time left while it is up, otherwise the share of the cooldown done.</summary>
    private double BarFraction(ShieldParameters parameters)
    {
        return Shown.On
            ? Mathf.Max(0, 1 - (Shown.UpSeconds / parameters.MaxSeconds))
            : 1 - (Shown.Cooldown / parameters.Cooldown);
    }
}
