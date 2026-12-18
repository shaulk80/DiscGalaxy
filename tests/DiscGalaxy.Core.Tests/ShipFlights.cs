using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Flies the player's ship by a script (<see cref="ShipFlight"/>), for tests that watch how an enemy answers.</summary>
public static class ShipFlights
{
    /// <summary>The ship's input of one step.</summary>
    /// <param name="enemy">Where the enemy is that a fleeing ship flies away from.</param>
    public static ShipInput Input(ShipFlight flight, ShipState ship, Vec2 enemy, ArenaLayout arena)
    {
        return flight switch
        {
            ShipFlight.Still => ShipInput.None,
            ShipFlight.Circle => ShipInput.None with { Thrust = 1, Turn = 0.2 },
            _ => Fleeing(ship, enemy, arena) with { Afterburner = flight == ShipFlight.FleeWithAfterburner },
        };
    }

    /// <summary>Full thrust away from the enemy; past two thirds of the arena's radius, along the wall and a little inward.</summary>
    private static ShipInput Fleeing(ShipState ship, Vec2 enemy, ArenaLayout arena)
    {
        var away = ship.Position - enemy;
        var desired = away;
        var fromCenter = ship.Position.Length;
        if (fromCenter > arena.Radius * 2 / 3)
        {
            var along = new Vec2(-ship.Position.Y, ship.Position.X);
            var wallward = along.Dot(away) >= 0 ? along : along * -1;
            desired = wallward + (ship.Position * (-0.3 * wallward.Length / fromCenter));
        }

        var gap = Math.Atan2(desired.Y, desired.X) - ship.Heading;
        var turn = Math.Atan2(Math.Sin(gap), Math.Cos(gap)) * 3;
        return ShipInput.None with { Thrust = 1, Turn = Math.Clamp(turn, -1, 1) };
    }
}
