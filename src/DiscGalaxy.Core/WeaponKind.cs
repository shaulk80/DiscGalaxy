namespace DiscGalaxy.Core;

/// <summary>
/// How a weapon behaves, the "kind" of a weapon in game/data/weapons.json (decision 0007). Each kind reads its
/// values from an object of the same name. The beam and the blast missile join in M3 tasks 2 and 3.
/// </summary>
public enum WeaponKind
{
    /// <summary>Fires rounds that fly straight at a fixed speed (the autocannon).</summary>
    Cannon,
}
