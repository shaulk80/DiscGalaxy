namespace DiscGalaxy.Core;

/// <summary>
/// Space dust: fixed specks scattered over an endless plane, so that motion is visible anywhere in the arena.
/// The plane is cut into square cells and each cell gets the same specks every time it is asked for,
/// derived from the cell coordinates and a seed, so nothing has to be stored.
/// </summary>
public static class DustField
{
    /// <summary>The specks of every cell that touches the square of the given half size around the center.</summary>
    public static IReadOnlyList<Vec2> PointsAround(Vec2 center, double halfSize, DustLayout layout)
    {
        var points = new List<Vec2>();
        var firstX = (long)Math.Floor((center.X - halfSize) / layout.CellSize);
        var lastX = (long)Math.Floor((center.X + halfSize) / layout.CellSize);
        var firstY = (long)Math.Floor((center.Y - halfSize) / layout.CellSize);
        var lastY = (long)Math.Floor((center.Y + halfSize) / layout.CellSize);
        for (var cellX = firstX; cellX <= lastX; cellX++)
        {
            for (var cellY = firstY; cellY <= lastY; cellY++)
            {
                AddCellPoints(points, cellX, cellY, layout);
            }
        }

        return points;
    }

    private static void AddCellPoints(List<Vec2> points, long cellX, long cellY, DustLayout layout)
    {
        var state = Hash((ulong)cellX, (ulong)cellY, layout.Seed);
        for (var index = 0; index < layout.PointsPerCell; index++)
        {
            var x = (cellX + SplitMix.NextUnit(ref state)) * layout.CellSize;
            var y = (cellY + SplitMix.NextUnit(ref state)) * layout.CellSize;
            points.Add(new Vec2(x, y));
        }
    }

    private static ulong Hash(ulong x, ulong y, ulong seed)
    {
        var state = seed;
        state = SplitMix.Mix(state ^ x);
        state = SplitMix.Mix(state ^ y);
        return state;
    }
}
