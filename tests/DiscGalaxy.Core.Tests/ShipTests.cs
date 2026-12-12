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
        Assert.Equal(HeldSystem.Off, ship.Afterburner);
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
            Afterburner = new HeldSystem(false, lockedBefore),
        };

        var next = ship.Step(ShipInput.None with { Afterburner = held }, Parameters, TestArenas.Open, 1);

        Assert.Equal(new HeldSystem(expectedBurning, expectedLocked), next.Afterburner);
        Assert.Equal(expectedEnergy, next.Energy.Amount, precision: 6);
    }

    [Theory]
    [InlineData(100.0, false, true, true, false, 90.0)]
    [InlineData(15.0, false, true, true, true, 10.0)]
    [InlineData(10.0, true, true, false, true, 20.0)]
    [InlineData(10.0, true, false, false, false, 20.0)]
    [InlineData(50.0, false, false, false, false, 60.0)]
    public void Shield_pays_from_the_bar_and_locks_out_when_it_runs_empty_until_the_button_is_released(
        double energyBefore, bool lockedBefore, bool held, bool expectedRaised, bool expectedLocked, double expectedEnergy)
    {
        // The shield draws 20 a second, the bar recharges 10.
        var ship = Ship.Start(Parameters) with
        {
            Energy = new EnergyBar(energyBefore, 100),
            Shield = new HeldSystem(false, lockedBefore),
        };

        var next = ship.Step(ShipInput.None with { Shield = held }, Parameters, TestArenas.Open, 1);

        Assert.Equal(new HeldSystem(expectedRaised, expectedLocked), next.Shield);
        Assert.Equal(expectedEnergy, next.Energy.Amount, precision: 6);
    }

    [Fact]
    public void Shield_and_afterburner_draw_from_the_same_bar()
    {
        var ship = Ship.Start(Parameters);

        var next = ship.Step(ShipInput.None with { Shield = true, Afterburner = true }, Parameters, TestArenas.Open, 1);

        Assert.True(next.Shield.On && next.Afterburner.On);
        Assert.Equal(60, next.Energy.Amount, precision: 6);
    }

    [Theory]
    [InlineData(false, 100.0, 30.0, 70.0, 100.0, 0.0)]
    [InlineData(true, 100.0, 30.0, 100.0, 40.0, 30.0)]
    [InlineData(true, 20.0, 30.0, 80.0, 0.0, 10.0)]
    [InlineData(true, 0.0, 30.0, 70.0, 0.0, 0.0)]
    [InlineData(false, 100.0, 150.0, 0.0, 100.0, 0.0)]
    public void A_raised_shield_absorbs_what_the_bar_can_pay_and_the_rest_hits_the_hull(
        bool raised, double energy, double damage, double expectedHull, double expectedEnergy, double expectedAbsorbed)
    {
        // The shield costs 2 energy per point of damage it absorbs; the hull has 100 points.
        var ship = Ship.Start(Parameters) with { Energy = new EnergyBar(energy, 100), Shield = new HeldSystem(raised, false) };

        var struck = ship.Struck(damage, new Vec2(5, 0), Parameters.Shield, null);

        Assert.Equal(expectedHull, struck.Ship.Hull, precision: 6);
        Assert.Equal(expectedEnergy, struck.Ship.Energy.Amount, precision: 6);
        Assert.Equal(new ShipHit(new Vec2(5, 0), damage, expectedAbsorbed, 100 - expectedHull, expectedHull == 0), struck.Hit with { Absorbed = Math.Round(struck.Hit.Absorbed, 6) });
    }

    [Fact]
    public void A_shield_that_absorbs_for_free_takes_the_whole_hit_and_no_energy()
    {
        var free = Parameters.Shield with { EnergyPerDamage = 0 };
        var ship = Ship.Start(Parameters) with { Shield = new HeldSystem(true, false) };

        var struck = ship.Struck(50, Vec2.Zero, free, null);

        Assert.Equal(100, struck.Ship.Hull);
        Assert.Equal(100, struck.Ship.Energy.Amount);
        Assert.Equal(50, struck.Hit.Absorbed);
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
            Afterburner = new HeldSystem(false, lockedOut),
        };

        var next = ship.Step(Shift with { Thrust = 1 }, TestShipParameters.NoDrag, TestArenas.Open, 1);

        Assert.Equal(expectedSpeed, next.Motion.Velocity.Length, precision: 6);
    }

    [Theory]
    [InlineData(false, FlightAssistMode.Drag)]
    [InlineData(false, FlightAssistMode.SideGrip)]
    [InlineData(true, FlightAssistMode.SideGrip)]
    public void A_double_tap_of_e_dashes_right_while_assisted_or_drifting(bool drift, FlightAssistMode mode)
    {
        // Tap E, release, tap again: the dash takes 25 at once, the bar recharges 1 per 0.1 s step.
        var parameters = Parameters with { AssistMode = mode };
        var ship = Ship.Start(parameters);
        foreach (var strafe in new[] { 1.0, 0.0, 1.0 })
        {
            ship = ship.Step(ShipInput.None with { Strafe = strafe, Drift = drift }, parameters, TestArenas.Open, 0.1);
        }

        Assert.True(ship.Dash.Active);
        // 300 from the kick, a little from E held, a little lost to the aether drag unless drifting.
        Assert.InRange(ship.Motion.Velocity.Y, 280, 310);
        Assert.Equal(0, ship.Motion.Heading);
        Assert.Equal(76, ship.Energy.Amount, precision: 6);
    }

    [Fact]
    public void A_double_tap_of_w_dashes_along_the_nose()
    {
        var ship = Ship.Start(Parameters);
        foreach (var thrust in new[] { 1.0, 0.0, 1.0 })
        {
            ship = ship.Step(ShipInput.None with { Thrust = thrust }, Parameters, TestArenas.Open, 0.1);
        }

        Assert.Equal(DashDirection.Forward, ship.Dash.Direction);
        // 300 from the kick, held there by the burst's speed cap, less a little aether drag; no sideways speed.
        Assert.InRange(ship.Motion.Velocity.X, 280, 310);
        Assert.Equal(0, ship.Motion.Velocity.Y, precision: 6);
        Assert.Equal(76, ship.Energy.Amount, precision: 6);
    }

    [Fact]
    public void A_double_tap_with_too_little_energy_only_strafes()
    {
        var ship = Ship.Start(Parameters) with { Energy = new EnergyBar(20, 100) };
        foreach (var strafe in new[] { 1.0, 0.0, 1.0 })
        {
            ship = ship.Step(ShipInput.None with { Strafe = strafe }, Parameters, TestArenas.Open, 0.1);
        }

        Assert.False(ship.Dash.Active);
        Assert.InRange(ship.Motion.Velocity.Y, 0, 10);
        Assert.Equal(23, ship.Energy.Amount, precision: 6);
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
