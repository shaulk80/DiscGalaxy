namespace DiscGalaxy.Core;

/// <summary>
/// Where a line enters and leaves a circle, as fractions along a <see cref="Segment"/> (they may lie before 0 or
/// past 1, where the line goes on beyond the segment's ends).
/// </summary>
public readonly record struct CircleCrossing(double Enter, double Leave);
