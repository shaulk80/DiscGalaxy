using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/>'s self-repair: 5 hull points a second after 2 s without a hit, and only half of
/// each hit's damage can come back.
/// </summary>
public class RepairTests
{
    private static readonly RepairParameters Repair = TestEnemies.Raider.Repair!;

    /// <summary>A step of 0.1 s with 40 full hull points: nothing before the delay; 0.5 points after it; never past the full hull less the wear.</summary>
    [Theory]
    [InlineData(1.5, 30, 5, 30)]
    [InlineData(2, 30, 5, 30.5)]
    [InlineData(2, 34.8, 5, 35)]
    [InlineData(3, 35, 5, 35)]
    [InlineData(3, 40, 0, 40)]
    public void Repairs_start_after_the_delay_and_stop_at_the_cap(double calm, double hull, double wear, double expected)
    {
        var repaired = new RepairState(calm, wear).Repaired(hull, 40, Repair, 0.1);

        Assert.Equal(expected, repaired, 9);
    }

    /// <summary>A hit starts the calm again and adds half the hull it took to the wear; damage past the last hull point does not count.</summary>
    [Theory]
    [InlineData(40, 10, 30, 5)]
    [InlineData(4, 10, 0, 2)]
    public void A_hit_restarts_the_calm_and_wears_half_its_damage(double hull, double damage, double hullAfter, double wear)
    {
        var raider = TestEnemies.RaiderAt(Vec2.Zero, 0) with { Hull = hull, Repair = new RepairState(5, 0) };

        var hit = (Enemy)raider.Damaged(damage);

        Assert.Equal(hullAfter, hit.Hull, 9);
        Assert.Equal(new RepairState(0, wear), hit.Repair);
    }

    /// <summary>
    /// Hit for 10 and left alone in steps of 1/8 s, far from the ship: no repair for 2 s, then it climbs back to 35 of
    /// 40 and stops there. A fighter, which does not repair, stays damaged.
    /// </summary>
    [Theory]
    [InlineData(true, 15, 30, false)]
    [InlineData(true, 17, 31.25, true)]
    [InlineData(true, 40, 35, false)]
    [InlineData(false, 40, 10, false)]
    public void Left_alone_after_a_hit_it_repairs_part_of_the_damage(bool raider, int steps, double hull, bool repairing)
    {
        var start = raider ? TestEnemies.RaiderAt(Vec2.Zero, 0) : TestEnemies.At(Vec2.Zero, 0);
        ITarget enemy = start.Damaged(10);
        var ship = new ShipState(new Vec2(5000, 0), Vec2.Zero, 0);

        for (var step = 0; step < steps; step++)
        {
            enemy = enemy.Moved(new Surroundings(ship, [enemy], 0, TestArenas.Open, 0), 0.125);
        }

        Assert.Equal(hull, enemy.Hull, 9);
        Assert.Equal(repairing, ((Enemy)enemy).Repairing);
    }
}
