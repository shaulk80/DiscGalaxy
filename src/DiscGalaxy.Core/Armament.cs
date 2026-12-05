namespace DiscGalaxy.Core;

/// <summary>The ship's weapon slots during a fight, each with its own reload, and the set of slots that fire.</summary>
public sealed record Armament(IReadOnlyList<WeaponSlot> Slots, ActiveSlots Active)
{
    /// <summary>Every slot loaded, the first one active.</summary>
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>).</param>
    public static Armament Loaded(IReadOnlyList<WeaponParameters> weapons)
    {
        return new Armament([.. weapons.Select(weapon => new WeaponSlot(weapon, 0))], ActiveSlots.First);
    }

    /// <summary>Only this slot fires from now on; a slot the ship does not have changes nothing.</summary>
    public Armament Select(int slot)
    {
        return this with { Active = Active.Select(slot, Slots.Count) };
    }

    /// <summary>Adds the slot to the firing set or removes it; the last one stays.</summary>
    public Armament Toggle(int slot)
    {
        return this with { Active = Active.Toggle(slot, Slots.Count) };
    }
}
