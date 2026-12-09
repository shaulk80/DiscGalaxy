namespace DiscGalaxy.Core;

/// <summary>
/// What firing did in one step (<see cref="Gunnery.Fire"/>): energy spent, reloads started, new rounds, beams fired
/// and missiles launched.
/// </summary>
/// <param name="Fired">The new rounds and missiles as shots, for their muzzle flashes.</param>
public sealed record Volley(Ship Ship, Armament Armament, IReadOnlyList<Round> Rounds, IReadOnlyList<BeamShot> Beams, IReadOnlyList<Missile> Missiles, IReadOnlyList<FiredShot> Fired)
{
    /// <summary>Nothing fired; the ship and armament as given.</summary>
    public static Volley Quiet(Ship ship, Armament armament)
    {
        return new Volley(ship, armament, [], [], [], []);
    }
}
