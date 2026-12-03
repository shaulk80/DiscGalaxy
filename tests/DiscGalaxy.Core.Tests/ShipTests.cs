using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The test ship has 100 energy, recharges 10 per second, and its afterburner draws 30 per second, pushes at
/// 300 px/s² and is limited to 400 px/s (<see cref="TestShipParameters"/>).
/// </summary>
public class ShipTests
{
    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly ShipInput Shift = ShipInput.None with { Afterburner = true };

    [Fact]
    public void A_fight_starts_at_rest_with_a_full_bar()
    {
        var ship = Ship.Start(Parameters);

        Assert.Equal(new ShipState(Vec2.Zero, Vec2.Zero, 0), ship.Motion);
        Assert.Equal(EnergyBar.Full(100), ship.Energy);
        Assert.Equal(AfterburnerState.Off, ship.Afterburner);
    }

    [Theory]
    [InlineData(100.0, false, true, true, false, 80.0)]
    [InlineData(20.0, false, true, true, true, 10.0)]
    [InlineData(10.0, true, true, false, true, 20.0)]
    [InlineData(10.0, true, false, false, false, 20.0)]
    [InlineData(0.0, false, true, false, true, 10.0)]
    [InlineData(50.0, false, false, false, false, 60.0)]
    [InlineData(95.0, false, false, false, false, 100.0)]
    public void Afterburner_pays_from_the_bar_and_locks_out_when_it_runs_empty_until_shift_is_released(
        double energyBefore, bool lockedBefore, bool held, bool expectedBurning, bool expectedLocked, double expectedEnergy)
    {
        var ship = Ship.Start(Parameters) with
        {
            Energy = new EnergyBar(energyBefore, 100),
            Afterburner = new AfterburnerState(false, lockedBefore),
        };

        var next = ship.Step(ShipInput.None with { Afterburner = held }, Parameters, TestArenas.Open, 1);

        Assert.Equal(new AfterburnerState(expectedBurning, expectedLocked), next.Afterburner);
        Assert.Equal(expectedEnergy, next.Energy.Amount, precision: 6);
    }

    [Theory]
    [InlineData(100.0, false, 300.0)]
    [InlineData(100.0, true, 100.0)]
    [InlineData(0.0, false, 100.0)]
    public void Only_a_burning_afterburner_pushes_harder_than_thrust(double energy, bool lockedOut, double expectedSpeed)
    {
        var ship = Ship.Start(Parameters) with
        {
            Energy = new EnergyBar(energy, 100),
            Afterburner = new AfterburnerState(false, lockedOut),
        };

        var next = ship.Step(Shift with { Thrust = 1 }, TestShipParameters.NoDrag, TestArenas.Open, 1);

        Assert.Equal(expectedSpeed, next.Motion.Velocity.Length, precision: 6);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void A_full_bar_burns_for_capacity_over_net_drain_seconds_at_any_frame_rate(int stepsPerSecond)
    {
        // 100 energy, 30 drawn and 10 recharged per second: 5 seconds of burn.
        var ship = Ship.Start(Parameters);
        var stepsToEmpty = 0;
        while (!ship.Afterburner.LockedOut && stepsToEmpty < 10 * stepsPerSecond)
        {
            ship = ship.Step(Shift, Parameters, TestArenas.Open, 1.0 / stepsPerSecond);
            stepsToEmpty++;
        }

        Assert.Equal(5.0, (double)stepsToEmpty / stepsPerSecond, precision: 1);
    }
}
