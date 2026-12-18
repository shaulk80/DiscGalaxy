namespace DiscGalaxy.Core;

/// <summary>
/// Runs an enemy through its phases (<see cref="EnemyKind.Phases"/>, decision 0041): each step it counts the phase's
/// time, asks the phase's part how it stands, moves on to the phase that follows when it is over, and flies and fires
/// by the part of the phase it is then in.
/// </summary>
/// <param name="Phases">The enemy's phases, at least one; a fight starts in the first.</param>
public sealed record PhaseRunner(IReadOnlyList<EnemyPhase> Phases) : IEnemyBehavior
{
    public Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var counted = enemy with { Phase = enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds } };
        var outcome = Part(counted)?.Outcome(counted, around) ?? PhaseOutcome.Going;
        return counted with { Phase = After(counted.Phase, outcome) };
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return Part(enemy)?.Steer(enemy, around, deltaSeconds) ?? ShipInput.None;
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return Part(enemy)?.MayFire(enemy, ship) ?? false;
    }

    /// <summary>The state after the outcome: the same while the phase goes on, else the start of the phase that follows.</summary>
    public PhaseState After(PhaseState state, PhaseOutcome outcome)
    {
        var phase = Phases[state.Index];
        return outcome switch
        {
            PhaseOutcome.Success => Following(state, phase.OnSuccess),
            PhaseOutcome.Miss => Following(state, phase.OnMiss),
            _ => state,
        };
    }

    /// <summary>The start of the named phase, or of the same phase again when none is named.</summary>
    private PhaseState Following(PhaseState state, string? name)
    {
        for (var index = 0; index < Phases.Count; index++)
        {
            if (Phases[index].Name == name)
            {
                return PhaseState.Begin(index);
            }
        }

        return PhaseState.Begin(state.Index);
    }

    private IPhasePart? Part(Enemy enemy)
    {
        return Phases[enemy.Phase.Index].Part;
    }
}
