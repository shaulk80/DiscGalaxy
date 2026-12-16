namespace DiscGalaxy.Core;

/// <summary>
/// The fan a shot of several rounds or missiles flies in: centered on the aim, its directions spaced evenly from one
/// edge to the other (a scatter gun's pellets, decision 0032; a swarm missile's missiles, decision 0036).
/// </summary>
public static class Fan
{
    /// <summary>Widest fan a shot may have, a little under a half circle, so nothing flies backward.</summary>
    public const double WidestSpread = 3;

    /// <summary>The direction of each of <paramref name="count"/> shots, from the edge at the lower angle to the other.</summary>
    /// <param name="aim">Unit vector of the gun's aim, the middle of the fan.</param>
    /// <param name="spread">Radians from edge to edge; a shot of one flies along the aim whatever the spread.</param>
    public static IReadOnlyList<Vec2> Directions(Vec2 aim, int count, double spread)
    {
        if (count <= 1)
        {
            return [aim];
        }

        var gap = spread / (count - 1);
        return [.. Enumerable.Range(0, count).Select(index => aim.Rotated((index * gap) - (spread / 2)))];
    }

    /// <summary>An error naming the spread when it is not a number from 0 to <see cref="WidestSpread"/>, or null.</summary>
    internal static string? SpreadError(string name, double spread)
    {
        if (double.IsFinite(spread) && spread >= 0 && spread <= WidestSpread)
        {
            return null;
        }

        return $"'{name}' must be a number from 0 to {WidestSpread}.";
    }
}
