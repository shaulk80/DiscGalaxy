namespace DiscGalaxy.Core;

/// <summary>
/// The hull picked on the loadout screen and the weapon picked for each of its slots, by id, in slot order; several
/// slots may hold the same weapon (brief: two slots filled from three weapons). It starts as the first hull of
/// hulls.json with its starting weapons and holds for the session. <see cref="WeaponCatalog.Arm"/> turns it into
/// weapons and refuses an unknown id or a weapon that does not fit its slot's mount.
/// </summary>
/// <param name="Hull">The id of the hull in game/data/hulls.json.</param>
/// <param name="Slots">One weapon id per slot of the hull.</param>
public sealed record Loadout(string Hull, IReadOnlyList<string> Slots)
{
    /// <summary>The hull with the weapons its slots start with.</summary>
    public static Loadout Starting(ShipParameters hull)
    {
        return new Loadout(hull.Id, hull.StartingWeapons);
    }

    /// <summary>The loadout with this slot holding the weapon; a slot the ship does not have changes nothing.</summary>
    public Loadout Pick(int slot, string weaponId)
    {
        if (slot < 0 || slot >= Slots.Count)
        {
            return this;
        }

        var slots = Slots.ToArray();
        slots[slot] = weaponId;
        return this with { Slots = slots };
    }
}
