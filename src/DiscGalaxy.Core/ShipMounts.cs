using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Where a hull's engine and side thrusters sit, the "mounts" object of a hull in game/data/hulls.json, in ship
/// coordinates (pixels from the center, nose along +X, +Y to the ship's right). The gun pods belong to the slots
/// (<see cref="HullSlot.Pod"/>). The sprite bake marks them on the blockout, so the rendered ship has its engine and
/// thrusters there, and the flames leave from them. Each lies inside the hull.
/// </summary>
/// <param name="Engine">The main engine at the back: the afterburner's flame leaves from it.</param>
/// <param name="Thrusters">
/// The side thrusters, at least one on each side (Y below and above 0): a side dash's jet leaves from those on the
/// flank away from the dash.
/// </param>
public sealed record ShipMounts(
    [property: JsonPropertyName("engine"), JsonRequired] HullPoint Engine,
    [property: JsonPropertyName("thrusters"), JsonRequired] IReadOnlyList<HullPoint> Thrusters)
{
    /// <summary>The thrusters on one side: 1 the right (+Y), -1 the left.</summary>
    public IEnumerable<HullPoint> ThrustersOn(int side)
    {
        return Thrusters.Where(thruster => Math.Sign(thruster.Y) == side);
    }

    /// <param name="hull">The hull outline every mount must lie in.</param>
    internal string? Error(Polygon hull)
    {
        // "engine": null, "thrusters": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (Thrusters is null || !ThrustersOn(-1).Any() || !ThrustersOn(1).Any())
        {
            return "'mounts.thrusters' must be a list with at least one point on each side (y below and above 0).";
        }

        return (Engine is null ? DataChecks.Missing("mounts.engine") : PointError("mounts.engine", Engine, hull))
            ?? DataChecks.Entries("mounts.thrusters", Thrusters, (point, entry) => PointError(entry, point, hull));
    }

    private static string? PointError(string name, HullPoint point, Polygon hull)
    {
        return point.Error(name) ?? (hull.Contains(point.Point) ? null : $"'{name}' must lie inside the hull.");
    }
}
