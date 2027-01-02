namespace DiscGalaxy.Core;

/// <summary>
/// Runs an enemy through its phases (<see cref="EnemyKind.Phases"/>, decision 0041): each step it counts the phase's
/// time, asks the phase's part how it stands, moves on to the phase that follows when it is over, and flies and fires
/// by the part of the phase it is then in.
/// </summary>
/// <param name="Phases">The enemy's phases, at least one; a fight starts in the first.</param>
public sealed record PhaseRunner(IReadOnlyList<EnemyPhase> Phases)
{
    /// <summary>The enemy with its phase moved on by one step, before it flies.</summary>
    public Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        // An enemy is made without surroundings, so the first phase of a fight begins here.
        var begun = enemy.Phase == default ? Begun(enemy, 0, around) : enemy;
        begun = begun with { Phase = begun.Phase with { Jump = begun.Phase.Jump with { Landed = false } } };
        if (Part(begun) is not { } part)
        {
            return begun;
        }

        var counted = begun with { Phase = part.Counted(begun, around, deltaSeconds) };
        var outcome = part.Outcome(counted, around);
        if (!StartsSignal(counted, outcome))
        {
            return After(counted, outcome, around);
        }

        return counted.Turn.MustWait(counted.Kind)
            ? counted with { Turn = counted.Turn.Waited(deltaSeconds) }
            : After(counted with { Turn = counted.Turn.Started() }, outcome, around);
    }

    /// <summary>The enemy's motion before the step's flight, with the burst of a dash in it (<see cref="IPhasePart.Kicked"/>).</summary>
    public ShipState Kicked(Enemy enemy, Surroundings around)
    {
        return Part(enemy)?.Kicked(enemy, around) ?? enemy.Motion;
    }

    /// <summary>The flight input of one step, the same <see cref="ShipInput"/> the keyboard gives the player.</summary>
    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return Part(enemy)?.Steer(enemy, around, deltaSeconds) ?? ShipInput.None;
    }

    /// <summary>True when the enemy's gun may start a wind-up at the ship.</summary>
    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return Part(enemy)?.MayFire(enemy, ship) ?? false;
    }

    /// <summary>The enemy after the outcome: the same while the phase goes on, else at the start of the phase that follows.</summary>
    public Enemy After(Enemy enemy, PhaseOutcome outcome, Surroundings around)
    {
        var current = enemy.Phase.Index;
        var phase = Phases[current];
        return outcome switch
        {
            PhaseOutcome.Success => Begun(enemy with { Motion = phase.Part?.Leaving(enemy, around) ?? enemy.Motion }, Following(current, phase.OnSuccess), around),
            PhaseOutcome.Miss => Begun(enemy, Following(current, phase.OnMiss), around),
            _ => enemy,
        };
    }

    /// <summary>True when the phase ends and the one that follows warns of an attack without a gun (<see cref="SignalPart"/>), whose start may have to wait for its turn.</summary>
    private bool StartsSignal(Enemy enemy, PhaseOutcome outcome)
    {
        var current = enemy.Phase.Index;
        return outcome == PhaseOutcome.Success && Phases[Following(current, Phases[current].OnSuccess)].Signal is not null;
    }

    /// <summary>The enemy at the start of the phase, with the bearing the phase's part gives it and its series of jumps so far.</summary>
    private Enemy Begun(Enemy enemy, int index, Surroundings around)
    {
        return enemy with { Phase = PhaseState.Begin(index, Phases[index].Part?.Bearing(enemy, around) ?? 0) with { Jump = enemy.Phase.Jump.Carried() } };
    }

    /// <summary>The place of the named phase, or of the same phase again when none is named.</summary>
    private int Following(int current, string? name)
    {
        for (var index = 0; index < Phases.Count; index++)
        {
            if (Phases[index].Name == name)
            {
                return index;
            }
        }

        return current;
    }

    private IPhasePart? Part(Enemy enemy)
    {
        return Phases[enemy.Phase.Index].Part;
    }
}
