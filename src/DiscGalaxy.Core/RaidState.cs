namespace DiscGalaxy.Core;

/// <summary>An enemy's place in its raid cycle (<see cref="RaidCycle"/>). The default is the start of a hold.</summary>
/// <param name="Seconds">Time since the phase began.</param>
public readonly record struct RaidState(RaidPhase Phase, double Seconds)
{
    /// <summary>The start of a phase.</summary>
    public static RaidState Begin(RaidPhase phase)
    {
        return new RaidState(phase, 0);
    }
}
