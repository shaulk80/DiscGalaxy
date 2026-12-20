using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The ship's shield (decision 0045): the test ship's draws 20 energy a second, stays up for 3 s at most and then
/// needs 2 s before it can be raised again (<see cref="TestShipParameters"/>). One step lasts 0.5 s.
/// </summary>
public class ShieldTests
{
    private const double Step = 0.5;

    private static readonly ShieldParameters Parameters = TestShipParameters.Default.Shield;

    private static readonly EnergyBar Full = EnergyBar.Full(100);

    private static ShieldStep Stepped(Shield shield, bool held, double energy = 100)
    {
        return shield.Step(held, Full with { Amount = energy }, Parameters, Step);
    }

    private static Shield After(Shield shield, bool held, int steps)
    {
        for (var step = 0; step < steps; step++)
        {
            shield = Stepped(shield, held).Shield;
        }

        return shield;
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void A_held_button_keeps_the_shield_up_for_its_time_and_no_longer(int steps, bool expectedUp)
    {
        Assert.Equal(expectedUp, After(Shield.Ready, held: true, steps).On);
    }

    /// <summary>However long it was up and however it dropped: let go early, its time over, or the bar empty.</summary>
    [Theory]
    [InlineData(1, false, 100)]
    [InlineData(5, false, 100)]
    [InlineData(6, true, 100)]
    [InlineData(1, true, 0)]
    public void A_drop_always_starts_the_whole_cooldown(int stepsUp, bool held, double energy)
    {
        var up = After(Shield.Ready, held: true, stepsUp);

        var dropped = Stepped(up, held, energy).Shield;

        Assert.False(dropped.On);
        Assert.Equal(Parameters.Cooldown, dropped.Cooldown);
        Assert.Equal(0, dropped.UpSeconds);
    }

    /// <summary>The cooldown takes 4 steps; a button pressed during it and still held raises the shield as it ends.</summary>
    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void A_press_during_the_cooldown_raises_the_shield_when_it_is_over(int steps, bool expectedUp)
    {
        var dropped = new Shield(false, Cooldown: Parameters.Cooldown);

        Assert.Equal(expectedUp, After(dropped, held: true, steps).On);
    }

    /// <summary>A button held on after the shield's time is up does not raise it again and again.</summary>
    [Fact]
    public void A_shield_that_ran_out_stays_down_until_the_button_is_released()
    {
        var held = After(Shield.Ready, held: true, 30);

        Assert.False(held.On);
        Assert.True(held.LockedOut);
        Assert.Equal(0, held.Cooldown);

        var released = Stepped(held, held: false).Shield;

        Assert.Equal(Shield.Ready, released);
        Assert.True(Stepped(released, held: true).Shield.On);
    }

    /// <summary>It draws 10 a step while up and nothing while down; an empty bar raises no shield and locks the button out.</summary>
    [Theory]
    [InlineData(true, 0, 100, true, false, 90)]
    [InlineData(true, 0, 5, true, true, 0)]
    [InlineData(true, 0, 0, false, true, 0)]
    [InlineData(true, 1, 100, false, false, 100)]
    [InlineData(false, 0, 100, false, false, 100)]
    public void The_shield_draws_from_the_bar_only_while_it_is_up(bool held, double cooldown, double energy, bool expectedUp, bool expectedLocked, double expectedEnergy)
    {
        var next = Stepped(new Shield(false, Cooldown: cooldown), held, energy);

        Assert.Equal(expectedUp, next.Shield.On);
        Assert.Equal(expectedLocked, next.Shield.LockedOut);
        Assert.Equal(expectedEnergy, next.Energy.Amount, 6);
    }
}
