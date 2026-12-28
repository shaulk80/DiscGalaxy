using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Kinds of debris for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestDebris
{
    /// <summary>A compact kind: a square with one circle of radius 10.</summary>
    public static readonly DebrisKind Lump = new("lump", Box(10, 10), [new DebrisCircle(0, 0, 10)]);

    /// <summary>A long kind along X: circles of radius 10 at -20 and 20.</summary>
    public static readonly DebrisKind Beam = new("beam", Box(30, 10), [new DebrisCircle(-20, 0, 10), new DebrisCircle(20, 0, 10)]);

    public static readonly DebrisCatalog Kinds = new([Lump, Beam]);

    private static IReadOnlyList<HullPoint> Box(double halfLength, double halfWidth)
    {
        return [new(-halfLength, -halfWidth), new(halfLength, -halfWidth), new(halfLength, halfWidth), new(-halfLength, halfWidth)];
    }
}
