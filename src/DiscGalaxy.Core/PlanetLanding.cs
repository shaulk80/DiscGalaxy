namespace DiscGalaxy.Core;

/// <summary>
/// Keeps the player's ship clear of everything fixed in the arena (<see cref="ArenaCollisions"/>) and, where it met the planet,
/// takes the damage of the impact by its speed straight down (<see cref="ImpactParameters"/>), as a hit: a raised
/// shield takes what the bar can pay. One impact is one hit: the bounce turns the speed away from the surface at once.
/// </summary>
public static class PlanetLanding
{
    /// <param name="flown">The ship where its flight, or a bump, has put it; it may overlap the planet.</param>
    public static LandingStep Resolve(Ship flown, ShipParameters parameters, ArenaLayout arena)
    {
        var hull = parameters.HullShape;
        var clear = flown with { Motion = ArenaCollisions.Resolve(flown.Motion, hull, arena) };
        if (arena.Planet is not { } planet || ArenaCollisions.CircleContact(flown.Motion, hull, planet.Shape) is not { } contact)
        {
            return new LandingStep(clear, null);
        }

        var damage = planet.Impact.DamageAt(-flown.Motion.Velocity.Dot(ArenaCollisions.AwayFromCenter(flown.Motion, planet.Shape.Center)));
        if (damage <= 0)
        {
            return new LandingStep(clear, null);
        }

        var touched = planet.Shape.Center + (contact.Normal * planet.Radius);
        var spot = clear.Shield.On ? parameters.Shield.RingPoint(clear.Motion.Position, touched) : touched;
        var struck = clear.Struck(damage, spot, parameters.Shield, DamageSource.PlanetImpact);
        return new LandingStep(struck.Ship, struck.Hit);
    }
}
