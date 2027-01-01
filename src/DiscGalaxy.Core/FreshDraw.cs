namespace DiscGalaxy.Core;

/// <summary>
/// A random draw that never gives the same thing twice in a row: the planet's surface (decision 0073), the track of a
/// fight (decision 0074).
/// </summary>
public static class FreshDraw
{
    /// <summary>A random index below <paramref name="count"/> other than the last one, or the only one there is.</summary>
    /// <param name="count">How many there are to draw from, at least one.</param>
    /// <param name="last">The index drawn last time, or null for the first draw.</param>
    /// <param name="random">The source of the draw.</param>
    public static int Next(int count, int? last, Random random)
    {
        // From the last one on by 1 to count - 1 places, so it never lands on it again; with a single one it has to.
        return last is { } drawn && count > 1
            ? (drawn + 1 + random.Next(count - 1)) % count
            : random.Next(count);
    }
}
