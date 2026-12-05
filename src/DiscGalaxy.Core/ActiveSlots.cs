using System.Numerics;

namespace DiscGalaxy.Core;

/// <summary>
/// The weapon slots that fire when the button is held (brief: select one weapon or combine several; the set stays
/// until it is changed). One bit per slot, slot 0 in the lowest bit, so two sets with the same slots are equal.
/// Never empty: removing the last slot keeps it.
/// </summary>
public readonly record struct ActiveSlots(int Mask)
{
    /// <summary>Only the first slot, as every fight starts.</summary>
    public static ActiveSlots First => new(1);

    public int Count => BitOperations.PopCount((uint)Mask);

    /// <summary>More than one slot is active, so every shot costs more energy (<see cref="EnergyParameters.CombinedFireFactor"/>).</summary>
    public bool IsCombined => Count > 1;

    public bool Contains(int slot)
    {
        return slot is >= 0 and < 32 && (Mask & (1 << slot)) != 0;
    }

    /// <summary>The active slots, lowest first.</summary>
    public IEnumerable<int> Slots(int slotCount)
    {
        var mask = Mask;
        return Enumerable.Range(0, slotCount).Where(slot => (mask & (1 << slot)) != 0);
    }

    /// <summary>Only this slot (keys 1 to 4); a slot the ship does not have changes nothing.</summary>
    public ActiveSlots Select(int slot, int slotCount)
    {
        if (!Exists(slot, slotCount))
        {
            return this;
        }

        return new ActiveSlots(1 << slot);
    }

    /// <summary>
    /// Adds the slot to the set, or removes it (Alt with keys 1 to 4); the last active slot stays, and a slot the
    /// ship does not have changes nothing.
    /// </summary>
    public ActiveSlots Toggle(int slot, int slotCount)
    {
        if (!Exists(slot, slotCount) || (Contains(slot) && Count == 1))
        {
            return this;
        }

        return new ActiveSlots(Mask ^ (1 << slot));
    }

    private static bool Exists(int slot, int slotCount)
    {
        return slot >= 0 && slot < slotCount;
    }
}
