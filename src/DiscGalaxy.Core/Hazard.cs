namespace DiscGalaxy.Core;

/// <summary>
/// The planet or the star of an arena as an enemy sees it (<see cref="ArenaLayout.Hazard"/>): something too large to dodge, that it
/// falls toward and that hurts it. It flies round the zone (<see cref="EnemyPilot"/>) and saves itself from flying in (<see cref="HazardGuard"/>).
/// </summary>
/// <param name="Body">The planet or the star itself.</param>
/// <param name="Zone">What it keeps out of: a planet's surface, the rim of a star's heat.</param>
/// <param name="Gravity">How the body pulls.</param>
/// <param name="SafeSpeed">How fast it may come to the zone's edge, in pixels a second straight in.</param>
/// <param name="IsHot">True for a star, whose zone an enemy can get into and has to leave again.</param>
public readonly record struct Hazard(Circle Body, Circle Zone, GravityParameters Gravity, double SafeSpeed, bool IsHot)
{
    /// <summary>An enemy comes down on a planet at this share of the speed that starts to hurt.</summary>
    private const double SafeShare = 0.7;

    /// <summary>Pixels a second into the heat that an enemy's brake lets pass, so it does not jerk on a way along the rim.</summary>
    private const double SafeSpeedAtHeat = 20;

    public static Hazard Of(Planet planet)
    {
        return new Hazard(planet.Shape, planet.Shape, planet.Gravity, planet.Impact.FreeSpeed * SafeShare, IsHot: false);
    }

    public static Hazard Of(Star star)
    {
        return new Hazard(star.Shape, star.HotZone, star.Gravity, SafeSpeedAtHeat, IsHot: true);
    }

    /// <summary>
    /// What is in an enemy's way to the goal: the zone, or for a goal inside it only the part below the goal. So an enemy flies round the
    /// zone until a ship in the heat is in sight, and then at it, its gun ahead, as far as the rim.
    /// </summary>
    public Circle Below(Vec2 goal)
    {
        return Zone with { Radius = Math.Max(Body.Radius, Math.Min(Zone.Radius, (goal - Zone.Center).Length)) };
    }
}
