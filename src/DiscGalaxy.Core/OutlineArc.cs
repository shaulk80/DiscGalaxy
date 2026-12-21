namespace DiscGalaxy.Core;

/// <summary>
/// Parts of a hull outline picked by angle, seen from the hull's origin (its center): the shielded front of a gunship
/// (<see cref="FrontShieldParameters.Edge"/>) and how far a ripple runs along it. The outline must be star-shaped
/// around the origin, so that each ray from it crosses the outline once, as every hull in game/data/enemies is.
/// </summary>
public static class OutlineArc
{
    /// <summary>
    /// The outline from the angle <paramref name="from"/> to <paramref name="to"/>, both in radians from +X between
    /// minus and plus pi: where the ray at each angle leaves the outline, with the corners in between in order.
    /// Empty when the angles are in the wrong order or a ray misses the outline.
    /// </summary>
    public static IReadOnlyList<Vec2> Between(Polygon outline, double from, double to)
    {
        if (to <= from || At(outline, from) is not { } start || At(outline, to) is not { } end)
        {
            return [];
        }

        var inside = outline.Corners
            .Where(corner => corner.Length > 0 && corner.Angle > from && corner.Angle < to)
            .OrderBy(corner => corner.Angle);
        return [start, .. inside, end];
    }

    /// <summary>The farthest point where the ray from the origin at the angle meets the outline, or null when it misses.</summary>
    public static Vec2? At(Polygon outline, double angle)
    {
        var direction = Vec2.FromAngle(angle);
        double? farthest = null;
        var corners = outline.Corners;
        for (var index = 0; index < corners.Count; index++)
        {
            var corner = corners[index];
            var edge = corners[(index + 1) % corners.Count] - corner;
            var across = direction.Cross(edge);
            if (Math.Abs(across) < 1e-12)
            {
                continue;
            }

            var reach = corner.Cross(edge) / across;
            var along = corner.Cross(direction) / across;
            if (reach > 0 && along >= 0 && along <= 1 && (farthest is null || reach > farthest))
            {
                farthest = reach;
            }
        }

        return farthest is { } distance ? direction * distance : null;
    }
}
