namespace DiscGalaxy.Core;

/// <summary>
/// Where an enemy is in its phases (<see cref="PhaseRunner"/>): the one state every behavior part shares (decision
/// 0041). The default is the start of the first phase, where a fight starts.
/// </summary>
/// <param name="Index">The phase's place in <see cref="EnemyKind.Phases"/>.</param>
/// <param name="Seconds">Time since the phase began.</param>
/// <param name="Bearing">
/// Radians, the direction from the player's ship that the phase is about, set as it begins (<see cref="IPhasePart.Bearing"/>):
/// in a flank, the side to fly to; in a break-away, the side it came from. 0 in a phase that needs none.
/// </param>
/// <param name="Fired">True once its gun fired in this phase.</param>
/// <param name="LosingSeconds">In a rush, how long it has lost ground on the ship without a break (<see cref="RushPart"/>); 0 in other phases.</param>
public readonly record struct PhaseState(int Index, double Seconds, double Bearing = 0, bool Fired = false, double LosingSeconds = 0)
{
    /// <summary>The start of a phase.</summary>
    public static PhaseState Begin(int index, double bearing = 0)
    {
        return new PhaseState(index, 0, bearing);
    }
}
