using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The phases of an enemy run in order (<see cref="PhaseRunner"/>): three stand-offs that close in to 300, 500 and 100 px.
/// "first" leads to "second" after a success and to "third" after a miss; "second" names no phase to follow.
/// </summary>
public class PhaseRunnerTests
{
    private static readonly PhaseRunner Runner = new(
    [
        new EnemyPhase("first", TestEnemies.Standoff, OnSuccess: "second", OnMiss: "third"),
        new EnemyPhase("second", TestEnemies.Standoff with { KeepDistance = 500 }),
        new EnemyPhase("third", TestEnemies.Standoff with { KeepDistance = 100, FireCone = 1 }),
    ]);

    [Theory]
    [InlineData(0, PhaseOutcome.Going, 0, 2)]
    [InlineData(0, PhaseOutcome.Success, 1, 0)]
    [InlineData(0, PhaseOutcome.Miss, 2, 0)]
    [InlineData(1, PhaseOutcome.Success, 1, 0)]
    [InlineData(1, PhaseOutcome.Miss, 1, 0)]
    public void The_outcome_of_a_phase_decides_which_one_starts(int index, PhaseOutcome outcome, int expectedIndex, double expectedSeconds)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Phase = new PhaseState(index, 2) };

        var next = Runner.After(gunship, outcome, TestEnemies.Alone(gunship, ShipAt(400, 0), TestArenas.Open));

        Assert.Equal(new PhaseState(expectedIndex, expectedSeconds), next.Phase);
    }

    [Fact]
    public void A_step_adds_to_the_time_of_a_phase_that_goes_on()
    {
        var gunship = TestEnemies.GunshipAtOrigin();

        var advanced = Runner.Advanced(gunship, TestEnemies.Alone(gunship, ShipAt(400, 0), TestArenas.Open), 0.5);

        Assert.Equal(new PhaseState(0, 0.5), advanced.Phase);
    }

    /// <summary>The ship 400 px ahead: the phases that close in to 300 and 100 px fly on, the one that keeps 500 px brakes.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void It_flies_by_the_part_of_its_phase(int index, double thrust)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Phase = PhaseState.Begin(index) };

        var input = Runner.Steer(gunship, TestEnemies.Alone(gunship, ShipAt(400, 0), TestArenas.Open), 0.1);

        Assert.Equal(thrust, input.Thrust);
    }

    /// <summary>The ship 0.46 rad off the nose: outside the cone of 0.1 rad of the first phase, inside the 1 rad of the third.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void It_fires_by_the_part_of_its_phase(int index, bool expected)
    {
        var gunship = TestEnemies.GunshipAtOrigin() with { Phase = PhaseState.Begin(index) };

        Assert.Equal(expected, Runner.MayFire(gunship, ShipAt(200, 100)));
    }

    private static ShipState ShipAt(double x, double y)
    {
        return new ShipState(new Vec2(x, y), Vec2.Zero, 0);
    }
}
