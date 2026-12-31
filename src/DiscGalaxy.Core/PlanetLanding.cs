namespace DiscGalaxy.Core;

/// <summary>
/// Keeps the player's ship clear of everything fixed in the arena (<see cref="ArenaCollisions"/>) and, where it met the planet,
/// takes the damage of the impact by its speed straight down (<see cref="ImpactParameters"/>), as a hit: a raised
/// shield takes what the bar can pay. One impact is one hit: the bounce turns the speed away from the surface at once.
/// Enemies are hurt by the same rule (<see cref="Enemy.Flown"/>, decision 0071).
/// </summary>
public static class PlanetLanding
{
    /// <param name="flown">The ship where its flight, or a bump, has put it; it may overlap the planet.</param>
    public static LandingStep Resolve(Ship flown, ShipParameters parameters, ArenaLayout arena)
    {
        var hull = parameters.HullShape;
        var clear = flown with { Motion = ArenaCollisions.Resolve(flown.Motion, hull, arena) };
        if (ImpactOf(flown.Motion, hull, arena) is not { } impact)
        {
            return new LandingStep(clear, null);
        }

        var spot = clear.Shield.On ? parameters.Shield.RingPoint(clear.Motion.Position, impact.Position) : impact.Position;
        var struck = clear.Struck(impact.Damage, spot, parameters.Shield, DamageSource.PlanetImpact);
        return new LandingStep(struck.Ship, struck.Hit);
    }

    /// <summary>The impact of a hull that overlaps the planet; null when it does not, or came down too slowly to be hurt.</summary>
    /// <param name="flown">Where the flight, or a bump, has put the hull, before it is put back outside the planet.</param>
    internal static PlanetImpact? ImpactOf(ShipState flown, Polygon hull, ArenaLayout arena)
    {
        if (arena.Planet is not { } planet || ArenaCollisions.CircleContact(flown, hull, planet.Shape) is not { } contact)
        {
            return null;
        }

        var damage = planet.Impact.DamageAt(-flown.Velocity.Dot(ArenaCollisions.AwayFromCenter(flown, planet.Shape.Center)));
        return damage > 0 ? new PlanetImpact(planet.Shape.Center + (contact.Normal * planet.Radius), damage) : null;
    }
}
