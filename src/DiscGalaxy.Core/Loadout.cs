namespace DiscGalaxy.Core;

/// <summary>
/// The weapon picked for each of the ship's slots on the loadout screen, by weapon id, in slot order; repeats are
/// allowed (brief: two slots filled from three weapons). It starts as ship.json's slots and holds for the session.
/// <see cref="WeaponCatalog.Arm"/> turns it into weapons and refuses an unknown id.
/// </summary>
public sealed record Loadout(IReadOnlyList<string> Slots)
{
    /// <summary>The loadout with this slot holding the weapon; a slot the ship does not have changes nothing.</summary>
    public Loadout Pick(int slot, string weaponId)
    {
        if (slot < 0 || slot >= Slots.Count)
        {
            return this;
        }

        var slots = Slots.ToArray();
        slots[slot] = weaponId;
        return new Loadout(slots);
    }
}
