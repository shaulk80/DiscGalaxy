namespace DiscGalaxy.Core;

/// <summary>An enemy's place in its raid cycle (<see cref="RaidCycle"/>). The default is the start of a hold.</summary>
/// <param name="Seconds">Time since the phase began.</param>
/// <param name="LosingSeconds">In a rush, how long it has lost ground on the ship without a break; 0 in other phases.</param>
public readonly record struct RaidState(RaidPhase Phase, double Seconds, double LosingSeconds = 0)
{
    /// <summary>The start of a phase.</summary>
    public static RaidState Begin(RaidPhase phase)
    {
        return new RaidState(phase, 0);
    }
}
