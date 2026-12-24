namespace DiscGalaxy.Core;

/// <summary>A hostile round, a strike, a mortar's burst, a hostile missile's or mine's blast or a step of a beam between enemies that hit the player's ship in the last step.</summary>
/// <param name="Position">Where the round or the strike met the hull, or the shield's ring while the shield was up.</param>
/// <param name="Damage">The round's or the strike's whole damage.</param>
/// <param name="Absorbed">The part the raised shield took.</param>
/// <param name="HullLost">The part that came off the hull: the rest, but never more than the hull had left.</param>
/// <param name="Destroyed">True when this hit took the hull's last points.</param>
/// <param name="Source">What hit the ship, for the result screen; null only for a hand-made hostile round.</param>
public readonly record struct ShipHit(Vec2 Position, double Damage, double Absorbed, double HullLost, bool Destroyed, DamageSource? Source = null)
{
    /// <summary>True for a step of a burn that goes on (<see cref="CrossbeamFire"/>): it takes its damage without sparks, ripples or a sound of its own.</summary>
    public bool Quiet { get; init; }

    public bool IsShielded => Absorbed > 0;
}
