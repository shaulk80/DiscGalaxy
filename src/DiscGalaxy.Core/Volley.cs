namespace DiscGalaxy.Core;

/// <summary>
/// What firing did in one step (<see cref="Gunnery.Fire"/>): energy spent, reloads started, new rounds, beams fired,
/// missiles launched and mines laid.
/// </summary>
/// <param name="Fired">The new rounds, missiles and mines as shots, for their muzzle flashes and sounds.</param>
public sealed record Volley(Ship Ship, Armament Armament, IReadOnlyList<Round> Rounds, IReadOnlyList<BeamShot> Beams, IReadOnlyList<Missile> Missiles, IReadOnlyList<FiredShot> Fired)
{
    /// <summary>The mines laid in the step (decision 0038).</summary>
    public IReadOnlyList<Mine> Mines { get; init; } = [];

    /// <summary>Nothing fired; the ship and armament as given.</summary>
    public static Volley Quiet(Ship ship, Armament armament)
    {
        return new Volley(ship, armament, [], [], [], []);
    }
}
