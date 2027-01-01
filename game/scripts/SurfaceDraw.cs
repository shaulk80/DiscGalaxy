using System;

namespace DiscGalaxy.Game;

/// <summary>Draws which surface the planet of the next fight has (decision 0073): any of them, but never the one of the last planet fight. Call it only for an arena with a planet.</summary>
public static class SurfaceDraw
{
    private static int? _last;

    /// <param name="count">How many surfaces there are, at least one.</param>
    public static int Next(int count)
    {
        // From the last one on by 1 to count - 1 places, so it never lands on it again; with a single surface it has to.
        var drawn = _last is { } last && count > 1
            ? (last + 1 + Random.Shared.Next(count - 1)) % count
            : Random.Shared.Next(count);
        _last = drawn;
        return drawn;
    }
}
