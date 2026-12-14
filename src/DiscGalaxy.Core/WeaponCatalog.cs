using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Every weapon the game knows, loaded from game/data/weapons.json (decisions 0004 and 0007). The hulls' slots
/// name weapons from it by id (<see cref="HullSlot.Weapon"/>).
/// </summary>
/// <param name="Weapons">The weapons, at least one, each with its own id.</param>
public sealed record WeaponCatalog(
    [property: JsonPropertyName("weapons"), JsonRequired] IReadOnlyList<WeaponParameters> Weapons)
{
    public static Result<WeaponCatalog> Parse(string json)
    {
        return TuningData.Parse<WeaponCatalog>(json, "Weapon data", catalog => catalog.Error());
    }

    /// <summary>The weapons that can go on a slot with this mount, in the catalog's order.</summary>
    public IReadOnlyList<WeaponParameters> Fitting(MountKind mount)
    {
        return [.. Weapons.Where(weapon => weapon.FitsOn(mount))];
    }

    /// <summary>
    /// The weapons for the hull's slots, in slot order, or an error when the count differs from the hull's slots, an
    /// id is not in the catalog, or a weapon does not fit its slot's mount.
    /// </summary>
    /// <param name="hull">The hull whose slots are armed.</param>
    /// <param name="weaponIds">One weapon id per slot, such as the hull's starting weapons or a loadout's pick.</param>
    public Result<IReadOnlyList<WeaponParameters>> Arm(ShipParameters hull, IReadOnlyList<string> weaponIds)
    {
        if (weaponIds.Count != hull.Slots.Count)
        {
            return Result<IReadOnlyList<WeaponParameters>>.Fail($"The hull '{hull.Id}' has {hull.Slots.Count} slots, but {weaponIds.Count} weapons were given.");
        }

        var armed = new List<WeaponParameters>();
        for (var index = 0; index < weaponIds.Count; index++)
        {
            var weapon = ArmSlot(hull, index, weaponIds[index]);
            if (weapon.Value is null)
            {
                return Result<IReadOnlyList<WeaponParameters>>.Fail(weapon.Error ?? $"Slot {index + 1} of the hull '{hull.Id}' could not be armed.");
            }

            armed.Add(weapon.Value);
        }

        return Result<IReadOnlyList<WeaponParameters>>.Ok(armed);
    }

    private Result<WeaponParameters> ArmSlot(ShipParameters hull, int index, string id)
    {
        var weapon = Weapons.FirstOrDefault(candidate => candidate.Id == id);
        if (weapon is null)
        {
            return Result<WeaponParameters>.Fail($"Slot {index + 1} of the hull '{hull.Id}' names the weapon '{id}', which weapon data does not have.");
        }

        var mount = hull.Slots[index].Mount;
        if (!weapon.FitsOn(mount))
        {
            return Result<WeaponParameters>.Fail($"Slot {index + 1} of the hull '{hull.Id}' is a {mount.ToString().ToLowerInvariant()} mount, which the weapon '{id}' does not fit.");
        }

        return Result<WeaponParameters>.Ok(weapon);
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
