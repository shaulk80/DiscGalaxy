using System;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>Draws which surface the planet of the next fight has (decision 0073): any of them, but never the one of the last planet fight. Call it only for an arena with a planet.</summary>
public static class SurfaceDraw
{
    private static int? _last;

    /// <param name="count">How many surfaces there are, at least one.</param>
    public static int Next(int count)
    {
        var drawn = FreshDraw.Next(count, _last, Random.Shared);
        _last = drawn;
        return drawn;
    }
}
