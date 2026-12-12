namespace DiscGalaxy.Core;

/// <summary>The exit portal during a fight (<see cref="PortalGate"/>): closed while it counts down, then open; the ship's charge in it.</summary>
/// <param name="Wait">Seconds until it opens; 0 once open.</param>
/// <param name="OpensAfter">Seconds it stays closed from the start of the fight (<see cref="PortalRules.OpensAfter"/>).</param>
/// <param name="Charged">Seconds the ship has stayed in the open portal without a break; 0 while it is outside.</param>
/// <param name="Charge">Seconds of charge that take the ship out of the fight (<see cref="PortalRules.Charge"/>).</param>
public readonly record struct Portal(Circle Shape, double Wait, double OpensAfter, double Charged, double Charge)
{
    public bool IsOpen => Wait <= 0;

    /// <summary>True while the ship charges in the open portal and has not left yet.</summary>
    public bool IsCharging => Charged > 0 && !Jumped;

    /// <summary>True once the ship stayed long enough: it has left the fight (<see cref="FightOutcome.Fled"/>).</summary>
    public bool Jumped => Charged >= Charge;

    /// <summary>How far the countdown is, 0 at the start to 1 open; for the ring that fills until it opens.</summary>
    public double Opening => OpensAfter > 0 ? Math.Clamp(1 - (Wait / OpensAfter), 0, 1) : 1;

    /// <summary>How far the charge is, 0 outside to 1 jumped.</summary>
    public double ChargeFraction => Charge > 0 ? Math.Clamp(Charged / Charge, 0, 1) : 1;

    /// <summary>True when the ship's center is in the portal's circle.</summary>
    public bool Holds(Vec2 ship)
    {
        return (ship - Shape.Center).Length <= Shape.Radius;
    }
}
