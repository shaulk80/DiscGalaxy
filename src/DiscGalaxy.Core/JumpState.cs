namespace DiscGalaxy.Core;

/// <summary>
/// Where a teleporting enemy is in its series of jumps (<see cref="TeleportPart"/>). It goes along from phase to phase, since
/// the enemy does other things between two jumps; the default is a series that has not begun.
/// </summary>
/// <param name="Spot">The marked spot it is about to land on; null while it marks none.</param>
/// <param name="MarkSeconds">How long the mark on the spot shows.</param>
/// <param name="Done">Jumps of the series so far; a full series stays counted until the next one begins.</param>
/// <param name="EscapedAt">The fight's time when it last jumped early to get away from a missile; null when it has not yet.</param>
/// <param name="Landed">True only in the step in which it lands.</param>
public readonly record struct JumpState(Vec2? Spot = null, double MarkSeconds = 0, int Done = 0, double? EscapedAt = null, bool Landed = false)
{
    /// <summary>What the next phase starts with: the mark is used up, the rest is kept.</summary>
    internal JumpState Carried()
    {
        return this with { Spot = null, MarkSeconds = 0 };
    }
}
