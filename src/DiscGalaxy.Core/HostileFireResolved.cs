namespace DiscGalaxy.Core;

/// <summary>What the targets' guns did in one step (<see cref="HostileFire.Step"/>).</summary>
/// <param name="Ship">The ship after the hits.</param>
/// <param name="Targets">The targets with their guns stepped.</param>
/// <param name="Rounds">The hostile rounds still in flight.</param>
/// <param name="ShipHits">The rounds that hit the ship.</param>
/// <param name="Hits">The rounds that hit an asteroid or the wall.</param>
public sealed record HostileFireResolved(Ship Ship, IReadOnlyList<ITarget> Targets, IReadOnlyList<Round> Rounds, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<ShotHit> Hits)
{
    /// <summary>The rounds the targets' guns fired in the step, for their muzzle flashes.</summary>
    public IReadOnlyList<FiredShot> Fired { get; init; } = [];

    /// <summary>The bursts the targets' guns opened in the step, one cue at each burst's first round.</summary>
    public IReadOnlyList<FightCue> Bursts { get; init; } = [];
}
