namespace DiscGalaxy.Core;

/// <summary>A hostile round or a strike that hit the player's ship in the last step.</summary>
/// <param name="Position">Where the round or the strike met the hull, or the shield's ring while the shield was up.</param>
/// <param name="Damage">The round's or the strike's whole damage.</param>
/// <param name="Absorbed">The part the raised shield took; the rest came off the hull.</param>
/// <param name="Destroyed">True when this hit took the hull's last points.</param>
public readonly record struct ShipHit(Vec2 Position, double Damage, double Absorbed, bool Destroyed)
{
    public bool IsShielded => Absorbed > 0;
}
