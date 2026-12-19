namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy that holds off at a middle distance (<see cref="StandoffPart"/>). It means to fly while the ship
/// is farther than the keep distance plus what braking takes, or while an asteroid blocks its line to the ship
/// (owner's hand test: it waited behind a rock the ship hid behind); then its nose turns onto the way to the lead
/// point (<see cref="EnemyPilot.LeadPoint"/>), bent around asteroids, and the engine thrusts while that way is ahead.
/// Otherwise it brakes and holds, its nose straight on the ship while its gun cools down, so its shielded front faces
/// a ship that circles it (owner's hand test of M7 task 8b: aiming ahead of a circling ship showed it the open flank),
/// and straight on the lead point once the gun is ready, through the wind-up and the burst; so the bend off a nearby
/// asteroid cannot keep its gun off the ship (owner's hand test: it sat by a rock, nose away, and never fired). It
/// never backs away: a ship that comes nearer meets a slow turn. While it guards against a missile, its nose turns
/// straight to the missile, whether it flies or holds.
/// </summary>
public static class StandoffPilot
{
    /// <param name="keepDistance">Pixels from the ship it closes in to, and stops at.</param>
    /// <param name="clearance">Pixels it keeps from asteroids.</param>
    /// <param name="guardAgainst">Where the missile it guards against is; null for none.</param>
    public static ShipInput Steer(Enemy enemy, double keepDistance, double clearance, Vec2? guardAgainst, Surroundings around, double deltaSeconds)
    {
        var toShip = around.Ship.Position - enemy.Position;
        var distance = toShip.Length;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toShip) / distance : 0;
        var toGoal = EnemyPilot.LeadPoint(enemy, around.Ship) - enemy.Position;
        var way = EnemyPilot.Way(enemy, toGoal, EnemyPilot.Obstacles(enemy, around), clearance, 0, around);
        var room = distance - keepDistance - EnemyPilot.StoppingDistance(enemy, closingSpeed);
        var moving = room > 0 || Blocked(enemy.Position, around.Ship.Position, around.Arena);
        var flies = moving && Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        var holding = enemy.Gun.Cooldown > 0 ? toShip : toGoal;
        var fighting = moving ? way : holding;
        var facing = guardAgainst is { } point ? point - enemy.Position : fighting;
        return EnemyPilot.Turned(enemy, facing, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>True when an asteroid lies on the straight line from the enemy to the ship, so its rounds would stop there.</summary>
    private static bool Blocked(Vec2 enemy, Vec2 ship, ArenaLayout arena)
    {
        var line = new Segment(enemy, ship);
        return arena.Asteroids.Any(asteroid => line.EntersAt(asteroid.Shape) is not null);
    }
}
