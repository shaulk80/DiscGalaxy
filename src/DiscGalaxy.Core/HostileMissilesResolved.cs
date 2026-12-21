namespace DiscGalaxy.Core;

/// <summary>The targets' missiles after one step (<see cref="HostileMissileFlight.Step"/>).</summary>
/// <param name="Ship">The ship after the blasts that reached it.</param>
/// <param name="Missiles">Those still in flight.</param>
/// <param name="ShipHits">The blasts that reached the ship.</param>
/// <param name="Blasts">The missiles that exploded in this step, whether they reached the ship or not.</param>
public sealed record HostileMissilesResolved(Ship Ship, IReadOnlyList<HostileMissile> Missiles, IReadOnlyList<ShipHit> ShipHits, IReadOnlyList<Blast> Blasts)
{
    /// <summary>The missiles Reflect sent back in the step, now the ship's own, to fly from the next step.</summary>
    public IReadOnlyList<Missile> Reflected { get; init; } = [];

    /// <summary>Where Reflect met each of those missiles, for the game to show and sound.</summary>
    public IReadOnlyList<RoundReflected> Reflections { get; init; } = [];
}
