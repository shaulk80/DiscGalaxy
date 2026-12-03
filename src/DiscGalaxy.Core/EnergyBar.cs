namespace DiscGalaxy.Core;

/// <summary>
/// The shared energy bar: between 0 (empty) and <paramref name="Capacity"/>. Spending stops at empty and
/// recharging at full; a negative amount counts as zero.
/// </summary>
public readonly record struct EnergyBar(double Amount, double Capacity)
{
    public static EnergyBar Full(double capacity)
    {
        return new EnergyBar(capacity, capacity);
    }

    public bool IsEmpty => Amount <= 0;

    /// <summary>How full the bar is, 0 to 1.</summary>
    public double Fraction => Capacity > 0 ? Amount / Capacity : 0;

    public EnergyBar Spend(double amount)
    {
        return this with { Amount = Math.Max(0, Amount - Math.Max(0, amount)) };
    }

    public EnergyBar Recharge(double amount)
    {
        return this with { Amount = Math.Min(Capacity, Amount + Math.Max(0, amount)) };
    }
}
