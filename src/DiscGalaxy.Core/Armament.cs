namespace DiscGalaxy.Core;

/// <summary>The ship's weapon slots during a fight, each with its own reload, and the set of slots that fire.</summary>
public sealed record Armament(IReadOnlyList<WeaponSlot> Slots, ActiveSlots Active)
{
    /// <summary>The fire button was down in the last step, so a button down now is held, not pressed; a shell gun acts on a press (decision 0040).</summary>
    public bool FireHeld { get; init; }

    /// <summary>Every slot loaded, the first one active.</summary>
    /// <param name="weapons">The weapons in the ship's slots, in slot order (<see cref="WeaponCatalog.Arm"/>).</param>
    /// <param name="hardpoints">The hull's slots in the same order (<see cref="HullSlot.Hardpoint"/>); a slot past their end fires from the center.</param>
    public static Armament Loaded(IReadOnlyList<WeaponParameters> weapons, IReadOnlyList<Hardpoint> hardpoints)
    {
        var slots = weapons.Select((weapon, index) => new WeaponSlot(weapon, 0) { Hardpoint = index < hardpoints.Count ? hardpoints[index] : default });
        return new Armament([.. slots], ActiveSlots.First);
    }

    /// <summary>Where each slot's shot would leave and fly now, in slot order, for the game to draw the guns.</summary>
    /// <param name="aim">The aim point in the world.</param>
    public IReadOnlyList<Muzzle> Muzzles(ShipState ship, Vec2 aim)
    {
        return [.. Slots.Select(slot => slot.Hardpoint.Muzzle(ship, aim))];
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
