namespace DiscGalaxy.Core;

/// <summary>
/// How a weapon behaves, the "kind" of a weapon in game/data/weapons.json (decision 0007). Each kind reads its
/// values from an object of the same name. The blast missile joins in M3 task 3.
/// </summary>
public enum WeaponKind
{
    /// <summary>Fires rounds that fly straight at a fixed speed (the autocannon).</summary>
    Cannon,

    /// <summary>Hits at once along a short ray while the button is held, paid per second.</summary>
    Beam,
}
