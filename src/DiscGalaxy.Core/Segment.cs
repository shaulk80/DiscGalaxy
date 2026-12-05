namespace DiscGalaxy.Core;

/// <summary>
/// A straight piece of line from one point to another: an edge of a hull, the lane a drone patrols, or the path a
/// round covers in one step. Fractions run from 0 at <paramref name="From"/> to 1 at <paramref name="To"/>.
/// </summary>
public readonly record struct Segment(Vec2 From, Vec2 To)
{
    public Vec2 PointAt(double fraction)
    {
        return From + ((To - From) * fraction);
    }

    /// <summary>The point of the segment nearest to the given point.</summary>
    public Vec2 NearestPoint(Vec2 point)
    {
        var line = To - From;
        var lengthSquared = line.Dot(line);
        if (lengthSquared == 0)
        {
            return From;
        }

        var share = Math.Clamp((point - From).Dot(line) / lengthSquared, 0, 1);
        return PointAt(share);
    }

    /// <summary>Where the segment first enters the circle: 0 when it starts inside, null when it misses.</summary>
    public double? EntersAt(Circle circle)
    {
        if (StartsInside(circle))
        {
            return 0;
        }

        var crossing = Crossings(circle);
        if (crossing is not { } fractions || fractions.Enter < 0 || fractions.Enter > 1)
        {
            return null;
        }

        return fractions.Enter;
    }

    /// <summary>Where the segment first meets the outline: 0 when it starts inside, null when it misses.</summary>
    public double? EntersAt(Polygon polygon)
    {
        if (polygon.Contains(From))
        {
            return 0;
        }

        double? first = null;
        var corners = polygon.Corners;
        for (var index = 0; index < corners.Count; index++)
        {
            var edge = new Segment(corners[index], corners[(index + 1) % corners.Count]);
            if (CrossesAt(edge) is { } fraction && (first is null || fraction < first))
            {
                first = fraction;
            }
        }

        return first;
    }

    /// <summary>Where a segment that starts inside the circle leaves it: 0 when it starts outside, null when it stays inside.</summary>
    public double? LeavesAt(Circle circle)
    {
        if (!StartsInside(circle))
        {
            return 0;
        }

        var crossing = Crossings(circle);
        if (crossing is not { } fractions || fractions.Leave > 1)
        {
            return null;
        }

        return fractions.Leave;
    }

    /// <summary>The fraction of this segment where it crosses the other one, or null when they do not cross or run parallel.</summary>
    private double? CrossesAt(Segment other)
    {
        var line = To - From;
        var otherLine = other.To - other.From;
        var turn = line.Cross(otherLine);
        if (turn == 0)
        {
            return null;
        }

        var offset = other.From - From;
        var fraction = offset.Cross(otherLine) / turn;
        var otherFraction = offset.Cross(line) / turn;
        return fraction is >= 0 and <= 1 && otherFraction is >= 0 and <= 1 ? fraction : null;
    }

    private bool StartsInside(Circle circle)
    {
        return (From - circle.Center).Length < circle.Radius;
    }

    /// <summary>
    /// The fractions where the line through the segment enters and leaves the circle (they may lie outside 0 to 1),
    /// or null when the line misses it or the segment has no length.
    /// </summary>
    private CircleCrossing? Crossings(Circle circle)
    {
        var line = To - From;
        var offset = From - circle.Center;
        var a = line.Dot(line);
        var b = 2 * offset.Dot(line);
        var c = offset.Dot(offset) - (circle.Radius * circle.Radius);
        var discriminant = (b * b) - (4 * a * c);
        if (a == 0 || discriminant < 0)
        {
            return null;
        }

        var root = Math.Sqrt(discriminant);
        return new CircleCrossing((-b - root) / (2 * a), (-b + root) / (2 * a));
    }
}
