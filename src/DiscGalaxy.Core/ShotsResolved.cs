namespace DiscGalaxy.Core;

/// <summary>Rounds after one step of flight (<see cref="RoundFlight.Step"/>): those still flying, the targets after the hits, and the hits.</summary>
public sealed record ShotsResolved(IReadOnlyList<Round> Rounds, IReadOnlyList<ITarget> Targets, IReadOnlyList<ShotHit> Hits)
{
    /// <summary>The rounds a target's branch sent back in the step (<see cref="BranchScreen.Mirrored"/>), hostile now, to fly from the next step.</summary>
    public IReadOnlyList<Round> Mirrored { get; init; } = [];
}
