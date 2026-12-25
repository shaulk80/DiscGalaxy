using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Drones of radius 10 at (0, 0) and (60, 0), and a broken one at (20, 0).</summary>
public class MissileLockTests
{
    private static readonly IReadOnlyList<ITarget> Drones =
    [
        Drone.Start(new DronePlacement(0, 0, 10, 20)),
        Drone.Start(new DronePlacement(60, 0, 10, 20)),
        Drone.Start(new DronePlacement(20, 0, 10, 20)) with { Hull = 0 },
    ];

    [Theory]
    [InlineData(20, 100, 0)]
    [InlineData(45, 100, 1)]
    [InlineData(150, 100, 1)]
    [InlineData(161, 100, null)]
    [InlineData(300, 100, null)]
    [InlineData(0, 0, 0)]
    public void A_launch_locks_the_whole_drone_nearest_the_aim_within_the_lock_radius(double aimX, double lockRadius, int? expected)
    {
        int[] expectedLock = expected is { } index ? [index] : [];

        Assert.Equal(expectedLock, MissileLock.Targets(Drones, new Vec2(aimX, 0), lockRadius, 1));
    }

    /// <summary>A cloaked enemy nearer the aim than a drone is passed over, by the launch and by the mark of what it would lock.</summary>
    [Theory]
    [InlineData(1.0, 0)]
    [InlineData(0.0, 1)]
    public void A_cloaked_enemy_cannot_be_locked(double cloakLeft, int expected)
    {
        IReadOnlyList<ITarget> targets = [Drones[0], TestEnemies.StalkerAt(new Vec2(50, 0), cloak: new CloakState(cloakLeft))];

        Assert.Equal([expected], MissileLock.Targets(targets, new Vec2(50, 0), 100, 1));
    }

    [Theory]
    [InlineData(1, new[] { 0 })]
    [InlineData(2, new[] { 0, 1 })]
    [InlineData(3, new[] { 0, 1 })]
    public void A_launch_of_several_takes_as_many_whole_drones_as_it_has_missiles_nearest_first(int count, int[] expected)
    {
        Assert.Equal(expected, MissileLock.Targets(Drones, new Vec2(20, 0), 100, count));
    }

    /// <summary>
    /// From (0, 300) aiming north at the drones: (0, 0) lies straight ahead, (60, 0) to the right of the aim, which
    /// in screen coordinates (y down) is the higher angle, so the last missiles of the fan.
    /// </summary>
    [Theory]
    [InlineData(4, new[] { 0, 0, 1, 1 })]
    [InlineData(3, new[] { 0, 0, 1 })]
    [InlineData(2, new[] { 0, 1 })]
    [InlineData(1, new[] { 0 })]
    public void A_swarm_shares_the_drones_near_the_aim_out_in_order_of_their_bearing(int missiles, int[] expected)
    {
        var aim = new Vec2(0, -1);
        var headings = Fan.Directions(aim, missiles, 0.6);

        var locks = MissileLock.Spread(Drones, new Vec2(0, 300), aim, headings, new Vec2(20, 0), 100);

        Assert.Equal(expected.Select(index => (int?)index), locks);
    }

    [Fact]
    public void A_swarm_with_no_drone_near_the_aim_has_no_locks()
    {
        var aim = new Vec2(0, -1);

        var locks = MissileLock.Spread(Drones, new Vec2(0, 300), aim, Fan.Directions(aim, 3, 0.6), new Vec2(500, 0), 100);

        Assert.Equal([null, null, null], locks);
    }
}
