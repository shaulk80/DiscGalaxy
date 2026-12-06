namespace DiscGalaxy.Core;

/// <summary>
/// The chase behavior of an enemy (<see cref="EnemyBehavior"/>): it turns its nose onto a lead point, where its
/// rounds would meet the player's ship if neither changed course, thrusts while it is farther than its keep distance
/// and the lead point is ahead, and brakes when it is nearer and still closing. Its gun winds up when the ship is in
/// range and the lead point is within the fire cone, so a turn or a dash during the glow spoils the aim.
/// </summary>
public static class EnemyPilot
{
    /// <summary>The thrust stops while the lead point is more than this far off the nose, so the enemy turns before it closes.</summary>
    private const double ThrustCone = Math.PI / 2;

    /// <summary>The flight input of one step toward the ship.</summary>
    public static ShipInput Steer(Enemy enemy, ShipState ship, double deltaSeconds)
    {
        var gap = AimGap(enemy, ship);
        var turnStep = enemy.Kind.Flight.TurnRate * deltaSeconds;
        var turn = turnStep > 0 ? Math.Clamp(gap / turnStep, -1, 1) : Math.Sign(gap);

        var offset = ship.Position - enemy.Position;
        var distance = offset.Length;
        var keep = enemy.Kind.Behavior.KeepDistance;
        var closing = (enemy.Velocity - ship.Velocity).Dot(offset) > 0;
        var thrust = distance > keep && Math.Abs(gap) < ThrustCone ? 1 : 0;
        var brake = distance < keep && closing ? 1 : 0;
        return ShipInput.None with { Thrust = thrust, Brake = brake, Turn = turn };
    }

    /// <summary>True when a wind-up may start: the ship within the gun's range and the lead point within the fire cone.</summary>
    public static bool InReach(Enemy enemy, ShipState ship)
    {
        var distance = (ship.Position - enemy.Position).Length;
        return distance <= enemy.Kind.Gun.Range && Math.Abs(AimGap(enemy, ship)) <= enemy.Kind.Behavior.FireCone;
    }

    /// <summary>
    /// Where a round fired now would meet the ship: the ship's position plus its velocity relative to the enemy (a
    /// round carries the enemy's velocity) over the round's flight time to the ship's present distance.
    /// </summary>
    public static Vec2 LeadPoint(Enemy enemy, ShipState ship)
    {
        var flightSeconds = (ship.Position - enemy.Position).Length / enemy.Kind.Gun.RoundSpeed;
        return ship.Position + ((ship.Velocity - enemy.Velocity) * flightSeconds);
    }

    /// <summary>Radians from the nose to the lead point, -pi to pi, positive clockwise on screen.</summary>
    private static double AimGap(Enemy enemy, ShipState ship)
    {
        var toLead = LeadPoint(enemy, ship) - enemy.Position;
        return toLead.Length > 0 ? Math.IEEERemainder(toLead.Angle - enemy.Motion.Heading, Math.Tau) : 0;
    }
}
