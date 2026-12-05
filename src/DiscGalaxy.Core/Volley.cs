namespace DiscGalaxy.Core;

/// <summary>
/// What firing did in one step (<see cref="Gunnery.Fire"/>): energy spent, reloads started, new rounds, beams fired
/// and missiles launched.
/// </summary>
public sealed record Volley(Ship Ship, IReadOnlyList<WeaponSlot> Slots, IReadOnlyList<Round> Rounds, IReadOnlyList<BeamShot> Beams, IReadOnlyList<Missile> Missiles)
{
    /// <summary>Nothing fired; the ship and slots as given.</summary>
    public static Volley Quiet(Ship ship, IReadOnlyList<WeaponSlot> slots)
    {
        return new Volley(ship, slots, [], [], []);
    }
}
