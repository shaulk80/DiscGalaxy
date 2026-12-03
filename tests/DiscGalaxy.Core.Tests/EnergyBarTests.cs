using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class EnergyBarTests
{
    [Theory]
    [InlineData(60.0, 20.0, 40.0)]
    [InlineData(60.0, 60.0, 0.0)]
    [InlineData(60.0, 80.0, 0.0)]
    [InlineData(60.0, -5.0, 60.0)]
    public void Spend_takes_energy_and_stops_at_empty(double amount, double cost, double expected)
    {
        var bar = new EnergyBar(amount, 100);

        Assert.Equal(expected, bar.Spend(cost).Amount, precision: 6);
    }

    [Theory]
    [InlineData(60.0, 20.0, 80.0)]
    [InlineData(90.0, 20.0, 100.0)]
    [InlineData(60.0, -5.0, 60.0)]
    public void Recharge_adds_energy_and_stops_at_full(double amount, double gain, double expected)
    {
        var bar = new EnergyBar(amount, 100);

        Assert.Equal(expected, bar.Recharge(gain).Amount, precision: 6);
    }

    [Theory]
    [InlineData(0.0, true, 0.0)]
    [InlineData(25.0, false, 0.25)]
    [InlineData(100.0, false, 1.0)]
    public void Empty_and_fraction_follow_the_amount(double amount, bool expectedEmpty, double expectedFraction)
    {
        var bar = new EnergyBar(amount, 100);

        Assert.Equal(expectedEmpty, bar.IsEmpty);
        Assert.Equal(expectedFraction, bar.Fraction, precision: 6);
    }

    [Fact]
    public void Full_starts_at_capacity()
    {
        Assert.Equal(new EnergyBar(80, 80), EnergyBar.Full(80));
    }
}
