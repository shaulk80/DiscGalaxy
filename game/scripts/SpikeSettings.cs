using System.Collections.Generic;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5 (art direction): the style and hull size picked on the loadout screen for the session. The painter
/// (<see cref="StylePainters.Current"/>) follows the style; the data files (<see cref="DataFiles"/>) grow every hull by
/// the size as they load, so collisions match the drawing. Removed with the losing style in M5 task 3.
/// </summary>
public static class SpikeSettings
{
    /// <summary>The hull sizes to fly, as factors of the sizes in the data.</summary>
    public static IReadOnlyList<double> HullSizes { get; } = [1, 1.5, 2];

    public static SpikeStyle Style { get; set; } = SpikeStyle.LineArt;

    /// <summary>One of <see cref="HullSizes"/>.</summary>
    public static double HullSize { get; set; } = 1;
}
