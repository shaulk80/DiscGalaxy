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
/// <param name="Guarding">In a stand-off or a throw, true while it turns its front to a missile instead of fighting (<see cref="StandoffPart.MissileReaction"/>, <see cref="ThrowPart.MissileReaction"/>); false in other phases.</param>
/// <param name="Scatter">In a regroup, radians, the direction it dashes in while it scatters from a missile (<see cref="RegroupPart.Scatter"/>), kept until the missile is gone; else null.</param>
/// <param name="HoldsBack">True while it starts no attack: because the player's shield is up (<see cref="ShieldWaitParameters"/>), a mate has the turn (<see cref="SkirmishPart"/>), its mines are out (<see cref="LayPart"/>), its branch is out or an asteroid in its way (<see cref="ThrowPart"/>), or an asteroid is in the way of its burst (<see cref="AmbushPart"/>, <see cref="SnipePart"/>).</param>
/// <param name="HeldBackSeconds">How long the attack that is due has been held back so far; it starts over with the next attack.</param>
/// <param name="Patient">In a mend, the index in <see cref="Fight.Targets"/> of the enemy it mends (<see cref="Mending"/>); null in other phases and while it has none.</param>
/// <param name="Linked">In a mend, true once its link was on in this phase; false in other phases.</param>
/// <param name="Jump">Its marked spot and its series of jumps (<see cref="TeleportPart"/>), the one part that outlasts a phase; the default for an enemy that does not teleport.</param>
public readonly record struct PhaseState(int Index, double Seconds, double Bearing = 0, bool Fired = false, double LosingSeconds = 0, bool Guarding = false, double? Scatter = null, bool HoldsBack = false, double HeldBackSeconds = 0, int? Patient = null, bool Linked = false, JumpState Jump = default)
{
    /// <summary>The start of a phase.</summary>
    public static PhaseState Begin(int index, double bearing = 0)
    {
        return new PhaseState(index, 0, bearing);
    }
}
