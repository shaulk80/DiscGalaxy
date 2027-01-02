namespace DiscGalaxy.Core;

/// <summary>
/// What a target sees when it moves (<see cref="ITarget.Moved"/>): the player's ship after its step, every target as
/// it was at the start of the step (itself among them), the arena and the fight's time. All targets of one step see
/// the same list, so a swarm decides together.
/// </summary>
/// <param name="Targets">The fight's targets at the start of the step (<see cref="Fight.Targets"/>).</param>
/// <param name="Self">The moving target's own index in <see cref="Targets"/>.</param>
/// <param name="Seconds">Time since the fight started, after this step.</param>
public sealed record Surroundings(ShipState Ship, IReadOnlyList<ITarget> Targets, int Self, ArenaLayout Arena, double Seconds)
{
    /// <summary>The ship's missiles in flight at the start of the step (<see cref="Fight.Missiles"/>), which an enemy may react to (<see cref="MissileWatch"/>).</summary>
    public IReadOnlyList<Missile> Missiles { get; init; } = [];

    /// <summary>The ship's mines out at the start of the step (<see cref="Fight.Mines"/>), which an enemy may steer around (<see cref="MineWatch"/>).</summary>
    public IReadOnlyList<Mine> Mines { get; init; } = [];

    /// <summary>The targets' mines out at the start of the step (<see cref="Fight.HostileMines"/>), which a layer counts against its cap (<see cref="LayPart"/>).</summary>
    public IReadOnlyList<HostileMine> HostileMines { get; init; } = [];

    /// <summary>The targets' thrown branches out at the start of the step (<see cref="Fight.HostileBranches"/>), which a thrower waits for (<see cref="ThrowPart"/>).</summary>
    public IReadOnlyList<HostileBranch> HostileBranches { get; init; } = [];

    /// <summary>How long the ship's shield has been up (<see cref="Shield.UpSeconds"/>), which an enemy may wait out (<see cref="ShieldWaitParameters"/>); 0 while it is down.</summary>
    public double ShieldSeconds { get; init; }
}
