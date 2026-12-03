namespace DiscGalaxy.Core;

/// <summary>How dense a dust layer is: cell size in world units, specks per cell, and a seed that makes layers differ.</summary>
public sealed record DustLayout(double CellSize, int PointsPerCell, ulong Seed);
