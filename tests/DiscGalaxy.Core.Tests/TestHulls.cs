using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Hull outlines for the Core tests, nose along +X.</summary>
public static class TestHulls
{
    /// <summary>
    /// Corners 10 px from the center on both axes: on an axis it reaches as far as a circle of radius 10, so
    /// head-on contacts can be worked out by hand.
    /// </summary>
    public static readonly IReadOnlyList<HullPoint> Diamond = [new(10, 0), new(0, 10), new(-10, 0), new(0, -10)];

    /// <summary>40 px long, 8 px wide: its sides are much closer to the center than its ends.</summary>
    public static readonly IReadOnlyList<HullPoint> Bar = [new(20, -4), new(20, 4), new(-20, 4), new(-20, -4)];

    /// <summary>The game's placeholder ship (game/data/ship.json): a dart with a notch in its tail.</summary>
    public static readonly IReadOnlyList<HullPoint> Dart = [new(20, 0), new(-14, -12), new(-8, 0), new(-14, 12)];

    public static Polygon Shape(IReadOnlyList<HullPoint> hull)
    {
        return new Polygon(hull.Select(corner => corner.Point).ToList());
    }
}
