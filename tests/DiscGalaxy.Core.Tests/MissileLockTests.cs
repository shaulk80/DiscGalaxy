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
        Assert.Equal(expected, MissileLock.Target(Drones, new Vec2(aimX, 0), lockRadius));
    }
}
