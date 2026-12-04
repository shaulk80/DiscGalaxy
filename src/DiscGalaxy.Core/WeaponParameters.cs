using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One weapon, an entry of the "weapons" list of game/data/weapons.json (decision 0007): an id that ship.json's
/// slots name, a name for the screens, a kind, and the object of that kind with the weapon's values.
/// </summary>
/// <param name="Id">Unique key, such as "autocannon".</param>
/// <param name="Name">Shown to the player, such as "Autocannon".</param>
/// <param name="Kind">How it behaves: "cannon" or "beam".</param>
/// <param name="Cannon">The values of a cannon; required when the kind is "cannon".</param>
/// <param name="Beam">The values of a beam; required when the kind is "beam".</param>
public sealed record WeaponParameters(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("kind"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<WeaponKind>))] WeaponKind Kind,
    [property: JsonPropertyName("cannon")] CannonParameters? Cannon = null,
    [property: JsonPropertyName("beam")] BeamParameters? Beam = null)
{
    /// <param name="name">How error messages name this entry, such as "weapons[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? KindError(name);
    }

    private string? KindError(string name)
    {
        return Kind switch
        {
            WeaponKind.Cannon => Cannon is null ? DataChecks.Missing($"{name}.cannon") : Cannon.Error($"{name}.cannon"),
            WeaponKind.Beam => Beam is null ? DataChecks.Missing($"{name}.beam") : Beam.Error($"{name}.beam"),

            // The enum converter also accepts numbers, so a value outside the enum can arrive here.
            _ => $"'{name}.kind' must be \"cannon\" or \"beam\".",
        };
    }
}
