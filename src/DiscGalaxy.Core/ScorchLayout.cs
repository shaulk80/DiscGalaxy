namespace DiscGalaxy.Core;

/// <summary>
/// Where burn marks sit on a damaged hull, so damage shows on the ship itself: a mark more each time the hull left
/// falls past a step (below 80%, 60%, 40% and 20% for four marks). Marks lie wholly inside the outline and apart from
/// each other, sized by the hull's area, so a hull and the same hull scaled get the same marks, scaled. The same hull
/// always gets the same marks, so nothing has to be stored.
/// </summary>
public static class ScorchLayout
{
    public const int DefaultCount = 4;

    /// <summary>A mark's radius, as a share of the square root of the hull's area.</summary>
    private const double RadiusShare = 0.15;

    /// <summary>Marks keep this many of their radii between their centers.</summary>
    private const double Spacing = 2;

    private const int Tries = 400;

    private const ulong Seed = 0x5C0BC4;

    /// <summary>
    /// Up to <paramref name="count"/> marks, the first to show first; fewer when the hull is too thin to hold them
    /// apart.
    /// </summary>
    public static IReadOnlyList<ScorchMark> For(Polygon hull, int count = DefaultCount)
    {
        if (hull.Corners.Count < 3 || count <= 0)
        {
            return [];
        }

        var radius = RadiusShare * Math.Sqrt(hull.Area);
        var min = new Vec2(hull.Corners.Min(corner => corner.X), hull.Corners.Min(corner => corner.Y));
        var size = new Vec2(hull.Corners.Max(corner => corner.X), hull.Corners.Max(corner => corner.Y)) - min;
        var centers = new List<Vec2>();
        var state = Seed;
        for (var attempt = 0; attempt < Tries && centers.Count < count; attempt++)
        {
            var candidate = min + new Vec2(size.X * SplitMix.NextUnit(ref state), size.Y * SplitMix.NextUnit(ref state));
            if (Fits(hull, centers, candidate, radius))
            {
                centers.Add(candidate);
            }
        }

        return [.. centers.Select((center, index) => new ScorchMark(center, radius, 1 - ((index + 1.0) / (count + 1))))];
    }

    private static bool Fits(Polygon hull, List<Vec2> centers, Vec2 candidate, double radius)
    {
        return hull.Contains(candidate)
            && (hull.NearestPoint(candidate) - candidate).Length >= radius
            && centers.All(center => (center - candidate).Length >= radius * Spacing);
    }
}
