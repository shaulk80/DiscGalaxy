namespace DiscGalaxy.Core;

/// <summary>
/// Where an enemy is in its phases (<see cref="PhaseRunner"/>): the one state every behavior part shares (decision
/// 0041). The default is the start of the first phase, where a fight starts.
/// </summary>
/// <param name="Index">The phase's place in <see cref="EnemyKind.Phases"/>.</param>
/// <param name="Seconds">Time since the phase began.</param>
public readonly record struct PhaseState(int Index, double Seconds)
{
    /// <summary>The start of a phase.</summary>
    public static PhaseState Begin(int index)
    {
        return new PhaseState(index, 0);
    }
}
