using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a weapon slot holds its gun, the "mount" of a slot in game/data/hulls.json; a weapon's "fits" list names the
/// mounts it can go on (decision 0029).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<MountKind>))]
public enum MountKind
{
    /// <summary>Turns to aim at the mouse point.</summary>
    Turret,

    /// <summary>Fires along the nose; the pilot aims it by turning the ship. No hull has one now (decision 0040).</summary>
    Fixed,
}
