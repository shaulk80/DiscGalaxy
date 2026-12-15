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

    /// <summary>
    /// The weapons that can go in the hull's slot (<see cref="SlotError"/> finds nothing against them), in the catalog's
    /// order: a slot that starts with a built-in weapon offers only that one.
    /// </summary>
    /// <param name="slot">The slot's index in the hull's slots, from 0.</param>
    public IReadOnlyList<WeaponParameters> Fitting(ShipParameters hull, int slot)
    {
        return [.. Weapons.Where(weapon => SlotError(hull, slot, weapon) is null)];
    }

    /// <summary>
    /// The weapons for the hull's slots, in slot order, or an error when the count differs from the hull's slots, an
    /// id is not in the catalog, or a weapon cannot go in its slot (<see cref="SlotError"/>).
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

        var error = SlotError(hull, index, weapon);
        return error is null ? Result<WeaponParameters>.Ok(weapon) : Result<WeaponParameters>.Fail(error);
    }

    /// <summary>
    /// Why the weapon cannot go in the hull's slot, or null when it can: it does not fit the slot's mount; the slot
    /// starts with a built-in weapon and this is another one; it is built in and the slot does not start with it; or it
    /// is heavy and the hull takes no heavy weapons (decision 0032).
    /// </summary>
    private string? SlotError(ShipParameters hull, int index, WeaponParameters weapon)
    {
        var slot = hull.Slots[index];
        var name = $"Slot {index + 1} of the hull '{hull.Id}'";
        if (!weapon.FitsOn(slot.Mount))
        {
            return $"{name} is a {slot.Mount.ToString().ToLowerInvariant()} mount, which the weapon '{weapon.Id}' does not fit.";
        }

        var builtIn = Weapons.FirstOrDefault(candidate => candidate.Id == slot.Weapon && candidate.BuiltIn);
        if (builtIn is not null && builtIn.Id != weapon.Id)
        {
            return $"{name} holds only its built-in weapon '{builtIn.Id}', not '{weapon.Id}'.";
        }

        if (weapon.BuiltIn && slot.Weapon != weapon.Id)
        {
            return $"The weapon '{weapon.Id}' is built into other slots, not into slot {index + 1} of the hull '{hull.Id}'.";
        }

        return weapon.IsCarriedBy(hull) ? null : $"The weapon '{weapon.Id}' in slot {index + 1} is heavy, and the hull '{hull.Id}' takes no heavy weapons.";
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
