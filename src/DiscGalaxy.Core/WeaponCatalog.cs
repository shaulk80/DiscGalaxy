using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Every weapon the game knows, loaded from game/data/weapons.json (decisions 0004 and 0007). The ship's slots
/// name weapons from it by id (<see cref="ShipParameters.Slots"/>).
/// </summary>
/// <param name="Weapons">The weapons, at least one, each with its own id.</param>
public sealed record WeaponCatalog(
    [property: JsonPropertyName("weapons"), JsonRequired] IReadOnlyList<WeaponParameters> Weapons)
{
    public static Result<WeaponCatalog> Parse(string json)
    {
        return TuningData.Parse<WeaponCatalog>(json, "Weapon data", catalog => catalog.Error());
    }

    /// <summary>The weapons the slots name, in slot order, or an error naming the first id that is not in the catalog.</summary>
    public Result<IReadOnlyList<WeaponParameters>> Arm(IReadOnlyList<string> slots)
    {
        var armed = new List<WeaponParameters>();
        foreach (var id in slots)
        {
            var weapon = Weapons.FirstOrDefault(candidate => candidate.Id == id);
            if (weapon is null)
            {
                return Result<IReadOnlyList<WeaponParameters>>.Fail($"Ship data names the weapon '{id}', which weapon data does not have.");
            }

            armed.Add(weapon);
        }

        return Result<IReadOnlyList<WeaponParameters>>.Ok(armed);
    }

    private string? Error()
    {
        // "weapons": null passes JsonRequired, so it can be null here despite its type.
        if (Weapons is null || Weapons.Count == 0)
        {
            return "'weapons' must be a list of at least one weapon.";
        }

        var error = DataChecks.Entries("weapons", Weapons, (weapon, name) => weapon.Error(name));
        if (error is not null)
        {
            return error;
        }

        var repeated = Weapons.GroupBy(weapon => weapon.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one weapon.";
    }
}
