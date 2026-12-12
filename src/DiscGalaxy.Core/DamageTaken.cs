namespace DiscGalaxy.Core;

/// <summary>
/// The damage the player's ship took so far in a fight, one entry per source in the order each first hit, and the
/// source of the hit that took the hull's last points. A hit without a source (only a hand-made hostile round has
/// none) is left out.
/// </summary>
/// <param name="KillingBlow">The source of the hit that destroyed the ship; null while it stands.</param>
public sealed record DamageTaken(IReadOnlyList<DamageEntry> Entries, DamageSource? KillingBlow)
{
    public static DamageTaken None { get; } = new([], null);

    /// <summary>The entries with the most damage first; equal ones keep the order they first hit in.</summary>
    public IReadOnlyList<DamageEntry> ByTotal => [.. Entries.OrderByDescending(entry => entry.Total)];

    public DamageTaken Add(IEnumerable<ShipHit> hits)
    {
        return hits.Aggregate(this, (taken, hit) => taken.Add(hit));
    }

    public DamageTaken Add(ShipHit hit)
    {
        if (hit.Source is not { } source)
        {
            return this;
        }

        var entries = Entries.ToList();
        var index = entries.FindIndex(entry => entry.Source == source);
        var entry = index >= 0 ? entries[index] : new DamageEntry(source, 0, 0);
        var added = entry with { Shield = entry.Shield + hit.Absorbed, Hull = entry.Hull + hit.HullLost };
        if (index >= 0)
        {
            entries[index] = added;
        }
        else
        {
            entries.Add(added);
        }

        return new DamageTaken(entries, hit.Destroyed ? source : KillingBlow);
    }
}
