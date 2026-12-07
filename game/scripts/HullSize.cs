namespace DiscGalaxy.Game;

/// <summary>
/// The hull size picked in decision 0017: every hull, shield ring and practice drone grows by this factor as the data
/// loads (<see cref="DataFiles"/>, <see cref="Core.HullScale"/>), so collisions match the sprites. M5 task 4 writes the
/// grown sizes into the data and removes the factor.
/// </summary>
public static class HullSize
{
    public const double Factor = 2;
}
