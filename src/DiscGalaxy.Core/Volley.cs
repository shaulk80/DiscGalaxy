namespace DiscGalaxy.Core;

/// <summary>
/// What firing did in one step (<see cref="Gunnery.Fire"/>): energy spent, reloads started, new rounds, beams fired,
/// missiles launched, mines laid, shells fired and shells the pilot detonates.
/// </summary>
/// <param name="Fired">The new rounds, missiles, mines and shells as shots, for their muzzle flashes and sounds.</param>
public sealed record Volley(Ship Ship, Armament Armament, IReadOnlyList<Round> Rounds, IReadOnlyList<BeamShot> Beams, IReadOnlyList<Missile> Missiles, IReadOnlyList<FiredShot> Fired)
{
    /// <summary>The mines laid in the step (decision 0038).</summary>
    public IReadOnlyList<Mine> Mines { get; init; } = [];

    /// <summary>The shells fired in the step (decision 0040).</summary>
    public IReadOnlyList<Shell> Shells { get; init; } = [];

    /// <summary>The active slots with a shell in flight when the button was pressed in the step: it detonates if it is armed.</summary>
    public IReadOnlyList<int> Detonated { get; init; } = [];

    /// <summary>Nothing fired; the ship and armament as given.</summary>
    public static Volley Quiet(Ship ship, Armament armament)
    {
        return new Volley(ship, armament, [], [], [], []);
    }
}
