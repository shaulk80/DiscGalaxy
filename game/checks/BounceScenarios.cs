using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Flight check steps for the arena's wall and asteroids: the ship is put a short way off a surface, flying
/// straight at it, and must end up clear of everything and moving away from the surface. The spots are found
/// in the arena data, so the steps hold for any valid layout.
/// </summary>
public static class BounceScenarios
{
    private const int Frames = 30;

    /// <summary>Free flight before contact: 60 px at 600 px/s is a tenth of a second.</summary>
    private const double ApproachDistance = 60;

    private const double ApproachSpeed = 600;

    /// <summary>Directions tried around the wall until one has a free lane to it.</summary>
    private const int WallDirections = 16;

    private const int LaneSamples = 10;

    private static readonly Godot.Key[] None = [];

    public static IReadOnlyList<FlightScenario> For(ArenaLayout arena, double hullRadius)
    {
        var scenarios = new List<FlightScenario> { WallScenario(arena, hullRadius) };
        if (arena.Asteroids.Count > 0)
        {
            scenarios.Add(AsteroidScenario(arena, hullRadius));
        }

        return scenarios;
    }

    private static FlightScenario WallScenario(ArenaLayout arena, double hullRadius)
    {
        const string name = "The wall bounces the ship back inside";
        var reach = arena.Radius - hullRadius;
        var lanes = Enumerable.Range(0, WallDirections)
            .Select(index => Vec2.FromAngle(System.Math.Tau * index / WallDirections))
            .Select(outward => Approach(name, outward * reach, outward * -1, arena, hullRadius));
        return lanes.FirstOrDefault(scenario => scenario is not null) ?? NoFreeLane(name);
    }

    /// <summary>Each asteroid is approached from the side that faces the arena center.</summary>
    private static FlightScenario AsteroidScenario(ArenaLayout arena, double hullRadius)
    {
        const string name = "An asteroid bounces the ship off";
        var lanes = arena.Asteroids.Select(asteroid =>
        {
            var center = asteroid.Shape.Center;
            var away = center * (-1 / center.Length);
            return Approach(name, center + (away * (asteroid.Radius + hullRadius)), away, arena, hullRadius);
        });
        return lanes.FirstOrDefault(scenario => scenario is not null) ?? NoFreeLane(name);
    }

    /// <summary>
    /// A step that starts the ship <see cref="ApproachDistance"/> off the contact point, flying into the surface,
    /// or null when something else is in the way.
    /// </summary>
    /// <param name="away">Unit vector from the surface toward the free side.</param>
    private static FlightScenario? Approach(string name, Vec2 contact, Vec2 away, ArenaLayout arena, double hullRadius)
    {
        var start = contact + (away * ApproachDistance);
        var lane = Enumerable.Range(0, LaneSamples + 1).Select(sample => contact + (away * (ApproachDistance * sample / LaneSamples)));
        if (!lane.All(point => ArenaCollisions.IsClear(point, hullRadius, arena)))
        {
            return null;
        }

        var into = away * -1;
        var startState = new ShipState(start, into * ApproachSpeed, into.Angle);
        return new FlightScenario(
            name,
            null,
            None,
            None,
            Frames,
            (_, after) => ArenaCollisions.IsClear(after.Motion.Position, hullRadius, arena) && after.Motion.Velocity.Dot(away) > 0,
            startState);
    }

    private static FlightScenario NoFreeLane(string name)
    {
        return new FlightScenario($"{name} (no free lane in arena.json to test it)", null, None, None, 1, (_, _) => false);
    }
}
