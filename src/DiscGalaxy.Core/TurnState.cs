namespace DiscGalaxy.Core;

/// <summary>
/// An enemy's turn to attack in a mixed fight (decision 0076): while an enemy of another kind warns of its attack, one
/// with a <see cref="EnemyKind.TurnWait"/> does not start a warning of its own until that wait is used up, so the pilot
/// mostly reads one signal at a time. Only the start of an attack waits, never a signal that has begun.
/// </summary>
/// <param name="Taken">In this step an enemy of another kind has the turn.</param>
/// <param name="Waiting">Its own attack was due in this step and was held back.</param>
/// <param name="HeldSeconds">How long the attack that is due has been held back so far; it starts over with the next attack.</param>
public readonly record struct TurnState(bool Taken, bool Waiting, double HeldSeconds)
{
    /// <summary>The state at the start of a step, from what the enemy sees around it; the default for a kind that does not wait.</summary>
    internal static TurnState Seen(Enemy enemy, Surroundings around)
    {
        if (enemy.Kind.TurnWait <= 0)
        {
            return default;
        }

        var taken = Enumerable.Range(0, around.Targets.Count).Any(index => HasTurn(index, enemy, around));
        return new TurnState(taken, false, enemy.Turn.HeldSeconds);
    }

    /// <summary>True when an attack that is due has to wait: another has the turn and the wait is not used up.</summary>
    internal bool MustWait(EnemyKind kind)
    {
        return Taken && HeldSeconds < kind.TurnWait;
    }

    /// <summary>The state after a step in which the attack was due and waited.</summary>
    internal TurnState Waited(double deltaSeconds)
    {
        return this with { Waiting = true, HeldSeconds = HeldSeconds + deltaSeconds };
    }

    /// <summary>The state once the attack has started.</summary>
    internal TurnState Started()
    {
        return this with { Waiting = false, HeldSeconds = 0 };
    }

    /// <summary>
    /// True for an unbroken enemy of another kind that warns or attacks, or whose own attack has waited longer (ties by their
    /// order in the fight), so two that waited for the same attack do not start together. A mine layer never has the turn: it
    /// lays all the time, and its mines show their own ring.
    /// </summary>
    private static bool HasTurn(int index, Enemy enemy, Surroundings around)
    {
        if (around.Targets[index] is not Enemy { IsBroken: false } other || other.Kind.Id == enemy.Kind.Id || other.Kind.Layer is not null)
        {
            return false;
        }

        return other.WindUpFraction > 0 || (other.Turn.Waiting && IsAhead(other.Turn.HeldSeconds, index, enemy.Turn.HeldSeconds, around.Self));
    }

    private static bool IsAhead(double otherHeld, int other, double ownHeld, int own)
    {
        return otherHeld > ownHeld || (otherHeld == ownHeld && other < own);
    }
}
