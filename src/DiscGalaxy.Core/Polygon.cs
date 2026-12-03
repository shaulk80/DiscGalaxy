namespace DiscGalaxy.Core;

/// <summary>
/// A closed outline: each corner joins the next, the last joins the first. It may be concave (the ship's tail
/// notch). The collision rules use it for the ship's hull (<see cref="ShipParameters.Hull"/>).
/// </summary>
public sealed record Polygon(IReadOnlyList<Vec2> Corners)
{
    /// <summary>Enclosed area, whichever way the corners run.</summary>
    public double Area => Math.Abs(SignedDoubleArea()) / 2;

    /// <summary>Distance from the origin to the farthest corner.</summary>
    public double Reach => Corners.Count == 0 ? 0 : Corners.Max(corner => corner.Length);

    /// <summary>The outline turned by the heading around the origin, then moved to the position: the hull in the world.</summary>
    public Polygon Placed(Vec2 position, double heading)
    {
        return new Polygon(Corners.Select(corner => position + corner.Rotated(heading)).ToList());
    }

    /// <summary>True for a point inside the outline (even-odd rule); a point on an edge may count either way.</summary>
    public bool Contains(Vec2 point)
    {
        var inside = false;
        for (var index = 0; index < Corners.Count; index++)
        {
            var from = Corners[index];
            var to = Corners[(index + 1) % Corners.Count];
            if ((from.Y > point.Y) != (to.Y > point.Y) && point.X < from.X + ((point.Y - from.Y) / (to.Y - from.Y) * (to.X - from.X)))
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>The point of the outline's edges nearest to the given point.</summary>
    public Vec2 NearestPoint(Vec2 point)
    {
        var nearest = Corners[0];
        var best = double.MaxValue;
        for (var index = 0; index < Corners.Count; index++)
        {
            var candidate = NearestOnEdge(Corners[index], Corners[(index + 1) % Corners.Count], point);
            var distance = (candidate - point).Length;
            if (distance < best)
            {
                best = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private static Vec2 NearestOnEdge(Vec2 from, Vec2 to, Vec2 point)
    {
        var edge = to - from;
        var lengthSquared = edge.Dot(edge);
        if (lengthSquared == 0)
        {
            return from;
        }

        var share = Math.Clamp((point - from).Dot(edge) / lengthSquared, 0, 1);
        return from + (edge * share);
    }

    private double SignedDoubleArea()
    {
        var sum = 0.0;
        for (var index = 0; index < Corners.Count; index++)
        {
            var from = Corners[index];
            var to = Corners[(index + 1) % Corners.Count];
            sum += (from.X * to.Y) - (to.X * from.Y);
        }

        return sum;
    }
}
