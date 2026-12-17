namespace DiscGalaxy.Core;

/// <summary>
/// Every hull's loadout for the session and the hull picked to fly (M8 task 11, decision 0039): each hull keeps the
/// weapons picked for it, so going back to a hull brings back its own picks. It starts as the first hull of hulls.json
/// with every hull at its starting weapons; the pick holds for the session only (saving it is issue #19).
/// </summary>
/// <param name="Loadouts">One loadout per hull, in the order of hulls.json.</param>
/// <param name="Picked">The id of the hull picked; one of the loadouts is for it.</param>
public sealed record Hangar(IReadOnlyList<Loadout> Loadouts, string Picked)
{
    /// <summary>The loadout of the hull picked.</summary>
    public Loadout Current => Loadouts.FirstOrDefault(loadout => loadout.Hull == Picked) ?? Loadouts[0];

    /// <summary>Every hull with its starting weapons; the first hull is picked.</summary>
    public static Hangar Starting(HullCatalog hulls)
    {
        return new Hangar([.. hulls.Hulls.Select(Loadout.Starting)], hulls.First.Id);
    }

    /// <summary>The hangar with that hull picked, with the weapons picked for it before; fails for a hull it does not hold.</summary>
    public Result<Hangar> PickHull(string hullId)
    {
        if (Loadouts.All(loadout => loadout.Hull != hullId))
        {
            return Result<Hangar>.Fail($"No hull '{hullId}' to pick.");
        }

        return Result<Hangar>.Ok(this with { Picked = hullId });
    }

    /// <summary>The hangar with the weapon in a slot of the picked hull; the other hulls keep theirs, and a slot the hull does not have changes nothing.</summary>
    public Hangar Pick(int slot, string weaponId)
    {
        var current = Current;
        var picked = current.Pick(slot, weaponId);
        return this with { Loadouts = [.. Loadouts.Select(loadout => ReferenceEquals(loadout, current) ? picked : loadout)] };
    }
}
