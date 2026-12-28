using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Flight check steps for the arena's wall, asteroids and practice drones: the ship is put a short way off a surface, flying
/// at it nose first or (into an asteroid) side first, and must end up clear of everything and moving away from
/// the surface. The spots are found in the arena data and the hull is the one from the ship data, so the steps
/// hold for any valid layout.
/// </summary>
public static class BounceScenarios
{
    private const int Frames = 30;

    /// <summary>Free flight before contact: at least 60 px, at 600 px/s a tenth of a second.</summary>
    private const double ApproachDistance = 60;

    private const double ApproachSpeed = 600;

    /// <summary>Directions tried around the wall until one has a free lane to it.</summary>
    private const int WallDirections = 16;

    private const int LaneSamples = 10;

    /// <summary>Heading relative to the flight that puts the ship's right side in front (strafing right).</summary>
    private const double SideFirst = -System.Math.PI / 2;

    private static readonly Godot.Key[] None = [];

    /// <param name="hull">The hull outline from the ship data (<see cref="ShipParameters.HullShape"/>).</param>
    public static IReadOnlyList<FlightScenario> For(ArenaLayout arena, Polygon hull)
    {
        var scenarios = new List<FlightScenario> { WallScenario(arena, hull) };
        if (arena.Asteroids.Count > 0)
        {
            scenarios.Add(AsteroidScenario("An asteroid bounces the ship off its nose", 0, arena, hull));
            scenarios.Add(AsteroidScenario("An asteroid bounces the ship off its side", SideFirst, arena, hull));
        }

        if (arena.Drones.Any(drone => drone.Patrol is null))
        {
            scenarios.Add(DroneScenario(arena, hull));
        }

        return scenarios;
    }

    private static FlightScenario WallScenario(ArenaLayout arena, Polygon hull)
    {
        const string name = "The wall bounces the ship back inside";
        var lanes = Enumerable.Range(0, WallDirections)
            .Select(index => Vec2.FromAngle(System.Math.Tau * index / WallDirections))
            .Select(outward => Approach(name, outward * arena.Radius, outward * -1, 0, arena, hull));
        return lanes.FirstOrDefault(scenario => scenario is not null) ?? NoFreeLane(name);
    }

    /// <summary>Each asteroid is approached from the side that faces the arena center.</summary>
    private static FlightScenario AsteroidScenario(string name, double turn, ArenaLayout arena, Polygon hull)
    {
        var lanes = arena.Asteroids.Select(asteroid =>
        {
            var center = asteroid.Shape.Center;
            var away = center * (-1 / center.Length);
            return Approach(name, center + (away * asteroid.Radius), away, turn, arena, hull);
        });
        return lanes.FirstOrDefault(scenario => scenario is not null) ?? NoFreeLane(name);
    }

    /// <summary>
    /// A still drone is approached from the side that faces the arena center. At the drone mass of asteroid-field.json
    /// (`droneKnock.mass` 1, as heavy as the ship) the ship does not bounce back but shoves the drone, and the bump
    /// takes at least half its speed; a much lighter drone would fail this step.
    /// </summary>
    private static FlightScenario DroneScenario(ArenaLayout arena, Polygon hull)
    {
        const string name = "A practice drone takes a bump and slows the ship";
        var lanes = arena.Drones.Where(drone => drone.Patrol is null).Select(drone =>
        {
            var away = drone.Start * (-1 / drone.Start.Length);
            return Approach(name, drone.Start + (away * drone.Radius), away, 0, arena, hull, Halved);
        });
        return lanes.FirstOrDefault(scenario => scenario is not null) ?? NoFreeLane(name);
    }

    private static bool Halved(Ship before, Ship after)
    {
        return after.Motion.Velocity.Length < before.Motion.Velocity.Length / 2;
    }

    /// <summary>
    /// A step that starts the ship off the surface, flying into it, or null when something else is in the way.
    /// The ship's center starts the hull's reach plus <see cref="ApproachDistance"/> from the surface, so no part
    /// of the hull touches it at the start, whichever way the hull is turned.
    /// </summary>
    /// <param name="surface">The point of the surface the ship flies at.</param>
    /// <param name="away">Unit vector from the surface toward the free side.</param>
    /// <param name="turn">The ship's heading relative to its flight: 0 nose first.</param>
    /// <param name="passes">What the step checks; by default that the ship ends clear of the arena, moving away from the surface.</param>
    private static FlightScenario? Approach(
        string name, Vec2 surface, Vec2 away, double turn, ArenaLayout arena, Polygon hull, System.Func<Ship, Ship, bool>? passes = null)
    {
        var into = away * -1;
        var heading = into.Angle + turn;
        var clearance = hull.Reach;
        var lane = Enumerable.Range(0, LaneSamples + 1)
            .Select(sample => surface + (away * (clearance + (ApproachDistance * sample / LaneSamples))))
            .Select(point => new ShipState(point, into * ApproachSpeed, heading));
        if (!lane.All(state => ArenaCollisions.IsClear(state, hull, arena)))
        {
            return null;
        }

        var start = new ShipState(surface + (away * (clearance + ApproachDistance)), into * ApproachSpeed, heading);
        return new FlightScenario(
            name,
            None,
            None,
            Frames,
            passes ?? ((_, after) => ArenaCollisions.IsClear(after.Motion, hull, arena) && after.Motion.Velocity.Dot(away) > 0),
            start);
    }

    private static FlightScenario NoFreeLane(string name)
    {
        return new FlightScenario($"{name} (no free lane in asteroid-field.json to test it)", None, None, 1, (_, _) => false);
    }
}
