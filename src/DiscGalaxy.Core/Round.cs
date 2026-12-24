namespace DiscGalaxy.Core;

/// <summary>A cannon round in flight: it flies straight until it hits something or its time runs out.</summary>
/// <param name="SecondsLeft">Time until it is gone (<see cref="CannonParameters.RoundSeconds"/> when fired).</param>
/// <param name="Damage">Hull points it takes from a drone it hits.</param>
/// <param name="Source">For a hostile round, whose gun fired it (<see cref="HostileFire.Step"/>); null for the player's rounds.</param>
/// <param name="Shooter">
/// The index in <see cref="Fight.Targets"/> of the target whose gun fired it: set on a hostile round and kept when
/// Reflect sends it back as the ship's own (<see cref="ReflectParameters.Bounced"/>), whose shooter's shield then lets
/// it through; null for the ship's own rounds.
/// </param>
public readonly record struct Round(Vec2 Position, Vec2 Velocity, double SecondsLeft, double Damage, DamageSource? Source = null, int? Shooter = null)
{
    /// <summary>
    /// True once a target's branch sent it back (<see cref="BranchScreen.Mirrored"/>); Reflect then returns it as fast and
    /// as strong as it is, so a round that flies between the two does not grow without end.
    /// </summary>
    public bool IsMirrored { get; init; }
}
