namespace DiscGalaxy.Core;

/// <summary>
/// The enemies the player picked for the custom fight (<see cref="CustomFight"/>), kept for the session. It holds
/// at most <see cref="Most"/> ships; it may be empty while the player changes it, and then it cannot be launched.
/// </summary>
/// <param name="Entries">Every kind on offer, in the order of fights.json, also those with none picked.</param>
/// <param name="Most">At most how many ships of all kinds together.</param>
public sealed record Lineup(IReadOnlyList<LineupEntry> Entries, int Most)
{
    /// <summary>How many ships of all kinds together.</summary>
    public int Ships => Entries.Sum(entry => entry.Count);

    /// <summary>True without a single ship: there is nothing to fight.</summary>
    public bool IsEmpty => Ships == 0;

    /// <summary>What a random fight would pay for these ships; shown for comparison, it limits nothing.</summary>
    public double Cost => Entries.Sum(entry => entry.Count * (entry.Kind.Cost ?? 0));

    /// <summary>How many of the kind are picked; 0 for a kind it does not offer.</summary>
    public int CountOf(string enemy)
    {
        return Find(enemy)?.Count ?? 0;
    }

    public bool CanAdd(string enemy)
    {
        return Ships < Most && Find(enemy) is { } entry && entry.Count < entry.Most;
    }

    public bool CanRemove(string enemy)
    {
        return CountOf(enemy) > 0;
    }

    /// <summary>The lineup with one more of the kind, or unchanged when it is full (<see cref="CanAdd"/>).</summary>
    public Lineup Add(string enemy)
    {
        return CanAdd(enemy) ? Change(enemy, 1) : this;
    }

    /// <summary>The lineup with one less of the kind, or unchanged when there is none (<see cref="CanRemove"/>).</summary>
    public Lineup Remove(string enemy)
    {
        return CanRemove(enemy) ? Change(enemy, -1) : this;
    }

    private Lineup Change(string enemy, int by)
    {
        return this with { Entries = [.. Entries.Select(entry => entry.Kind.Id == enemy ? entry with { Count = entry.Count + by } : entry)] };
    }

    private LineupEntry? Find(string enemy)
    {
        return Entries.FirstOrDefault(entry => entry.Kind.Id == enemy);
    }
}
