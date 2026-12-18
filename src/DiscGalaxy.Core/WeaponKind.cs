namespace DiscGalaxy.Core;

/// <summary>
/// How a weapon behaves, the "kind" of a weapon in game/data/weapons.json (decision 0007). Each kind reads its
/// values from an object of the same name.
/// </summary>
public enum WeaponKind
{
    /// <summary>Fires rounds that fly straight at a fixed speed (the autocannon).</summary>
    Cannon,

    /// <summary>Hits at once along a short ray while the button is held, paid per second.</summary>
    Beam,

    /// <summary>Launches a missile that homes on the drone nearest the mouse and damages everything in its blast.</summary>
    Missile,

    /// <summary>Lays a mine at the gun pod that arms after a delay and blows up when a target comes near or its time runs out (decision 0038).</summary>
    Mine,

    /// <summary>Fires a slow shell with one press of the button and detonates it with the next (decision 0040).</summary>
    Shell,
}
