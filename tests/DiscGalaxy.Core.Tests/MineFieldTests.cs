using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Mines of <see cref="TestWeapons.MineLayer"/> (8 damage in a blast of radius 50, armed after 0.5 s, set off within
/// 30 px, blows on its own after 2 s) at the origin, in steps of 0.1 s; drones have radius 10.
/// </summary>
public class MineFieldTests
{
    private const double Step = 0.1;

    private static readonly MineParameters Layer = TestWeapons.MineLayer.Mine!;

    private static Mine MineAged(double age, int slot = 0)
    {
        return new Mine(Vec2.Zero, age, slot, Layer);
    }

    private static Drone DroneAt(double x, double y, double hull = 20)
    {
        return Drone.Start(new DronePlacement(x, y, 10, 20)) with { Hull = hull };
    }

    [Theory]
    [InlineData(0, 35, true)]
    [InlineData(0.3, 35, true)]
    [InlineData(0.4, 35, false)]
    [InlineData(1, 40, false)]
    [InlineData(1, 41, true)]
    public void An_armed_mine_blows_up_when_a_drones_hull_comes_within_its_trigger_radius(double age, double droneX, bool expectedLying)
    {
        var resolved = MineField.Step([MineAged(age)], [DroneAt(droneX, 0)], Step);

        Assert.Equal(expectedLying, resolved.Mines.Count == 1);
        Assert.Equal(expectedLying ? 0 : 1, resolved.Blasts.Count);
    }

    [Fact]
    public void A_mine_that_lies_on_ages_by_the_step()
    {
        var resolved = MineField.Step([MineAged(0.2, slot: 1)], [DroneAt(500, 0)], Step);

        var mine = Assert.Single(resolved.Mines);
        Assert.Equal(0.3, mine.Age, 9);
        Assert.Equal(1, mine.Slot);
        Assert.False(mine.IsArmed);
        Assert.Equal(1.7, mine.SecondsLeft, 9);
    }

    [Fact]
    public void The_blast_hits_every_drone_in_its_radius_as_a_mine()
    {
        var resolved = MineField.Step([MineAged(1)], [DroneAt(35, 0), DroneAt(0, 55), DroneAt(0, -65)], Step);

        Assert.Equal(new Blast(Vec2.Zero, 50), Assert.Single(resolved.Blasts));
        Assert.Equal([12.0, 12.0, 20.0], resolved.Targets.Select(drone => drone.Hull));
        Assert.Equal(
            [new ShotHit(new Vec2(25, 0), HitTarget.Target, 0, false, WeaponKind.Mine, 8), new ShotHit(new Vec2(0, 45), HitTarget.Target, 1, false, WeaponKind.Mine, 8)],
            resolved.Hits);
    }

    [Fact]
    public void A_mine_blows_up_where_it_lies_when_its_time_runs_out()
    {
        var resolved = MineField.Step([MineAged(1.95)], [DroneAt(0, 50)], Step);

        Assert.Empty(resolved.Mines);
        Assert.Equal(new Blast(Vec2.Zero, 50), Assert.Single(resolved.Blasts));
        Assert.Equal(12, resolved.Targets[0].Hull);
    }

    [Fact]
    public void A_broken_drone_sets_off_no_mine_so_a_blast_that_breaks_it_spares_the_next_mine()
    {
        var resolved = MineField.Step([MineAged(1), MineAged(1, slot: 1)], [DroneAt(35, 0, hull: 8)], Step);

        Assert.Single(resolved.Blasts);
        Assert.Equal(1, Assert.Single(resolved.Mines).Slot);
        Assert.True(Assert.Single(resolved.Hits).BrokeTarget);
    }

    [Fact]
    public void Mines_out_are_counted_per_slot()
    {
        IReadOnlyList<Mine> mines = [MineAged(0), MineAged(0.5, slot: 1), MineAged(1)];

        Assert.Equal([2, 1, 0], Enumerable.Range(0, 3).Select(slot => MineField.Out(mines, slot)));
    }
}
