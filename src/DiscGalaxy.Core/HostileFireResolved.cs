namespace DiscGalaxy.Core;

/// <summary>What the targets' guns did in one step (<see cref="HostileFire.Step"/>).</summary>
/// <param name="Ship">The ship after the hits.</param>
/// <param name="Targets">The targets with their guns stepped.</param>
/// <param name="Rounds">The hostile rounds still in flight.</param>
/// <param name="ShipHits">The rounds that hit the ship.</param>
/// <param name="Hits">The rounds that hit an asteroid or the wall.</param>
public sealed record HostileFireResolved(Ship Ship, IReadOnlyList<ITarget> Targets, IReadOnlyList<Round> Rounds, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<ShotHit> Hits)
{
    /// <summary>The rounds the targets' guns fired, the shells their mortars lobbed, the missiles they launched and the mines they laid in the step, for their muzzle flashes and sounds.</summary>
    public IReadOnlyList<FiredShot> Fired { get; init; } = [];

    /// <summary>The shells the targets' mortars lobbed in the step, for <see cref="MortarFire"/> to fly from this step on.</summary>
    public IReadOnlyList<MortarShell> Lobbed { get; init; } = [];

    /// <summary>The missiles the targets' launchers launched in the step, for <see cref="HostileMissileFlight"/> to fly from this step on.</summary>
    public IReadOnlyList<HostileMissile> Launched { get; init; } = [];

    /// <summary>The mines the targets' layers laid in the step, for <see cref="HostileMineField"/> to age from this step on.</summary>
    public IReadOnlyList<HostileMine> Laid { get; init; } = [];

    /// <summary>The branches the targets' throwers threw in the step, for <see cref="HostileBranchFlight"/> to fly from this step on.</summary>
    public IReadOnlyList<HostileBranch> Thrown { get; init; } = [];

    /// <summary>The rounds Reflect sent back in the step (decision 0035), now the ship's own, to fly from the next step.</summary>
    public IReadOnlyList<Round> Reflected { get; init; } = [];

    /// <summary>Where Reflect met each of those rounds, for the game to show and sound.</summary>
    public IReadOnlyList<RoundReflected> Reflections { get; init; } = [];

    /// <summary>The bursts the targets' guns opened in the step, one cue at each burst's first round.</summary>
    public IReadOnlyList<FightCue> Bursts { get; init; } = [];
}
