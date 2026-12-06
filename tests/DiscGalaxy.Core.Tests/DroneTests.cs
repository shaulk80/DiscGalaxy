using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class DroneTests
{
    /// <summary>Starts at (100, 0) and patrols 100 px east and back at 50 px/s: 2 s out, 2 s back.</summary>
    private static readonly DronePlacement Patrolling = new(100, 0, 10, 20, new DronePatrol(100, 0, 50));

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 150)]
    [InlineData(2, 200)]
    [InlineData(3, 150)]
    [InlineData(4, 100)]
    [InlineData(5, 150)]
    public void A_patrolling_drone_goes_to_the_far_end_and_back(double seconds, double expectedX)
    {
        var drone = Drone.Start(Patrolling).At(seconds);

        Assert.Equal(expectedX, drone.Position.X, 6);
        Assert.Equal(0, drone.Position.Y, 6);
    }

    [Theory]
    [InlineData(0.5, 50)]
    [InlineData(1.9, 50)]
    [InlineData(2.5, -50)]
    [InlineData(4.5, 50)]
    public void A_patrolling_drone_moves_at_its_speed_along_the_lane(double seconds, double expectedX)
    {
        var velocity = Drone.Start(Patrolling).At(seconds).Velocity;

        Assert.Equal(new Vec2(expectedX, 0), velocity);
    }

    [Fact]
    public void A_knocked_drone_settles_back_onto_its_lane_without_swinging_past_it()
    {
        var drone = Drone.Start(Patrolling).Knocked(new Vec2(0, 5), new Vec2(0, 60));
        var farthest = 0.0;

        for (var step = 0; step < 180; step++)
        {
            drone = drone.Recovered(2, 1.0 / 60);
            farthest = Math.Max(farthest, drone.Offset.Y);
            Assert.True(drone.Offset.Y >= 0, $"Step {step}: {drone.Offset}");
        }

        Assert.True(farthest > 10, $"The knock should carry it on first, farthest {farthest}");
        Assert.True(drone.Offset.Length < 1, $"{drone.Offset}");
        Assert.Equal(new Vec2(150, drone.Offset.Y), drone.At(1).Position);
    }

    [Fact]
    public void A_drone_without_a_patrol_holds_still()
    {
        var drone = Drone.Start(Patrolling with { Patrol = null }).At(3);

        Assert.Equal(new Vec2(100, 0), drone.Position);
    }

    [Theory]
    [InlineData(5, 15, 0.75, false)]
    [InlineData(20, 0, 0, true)]
    [InlineData(35, 0, 0, true)]
    public void Damage_takes_hull_points_until_the_drone_breaks(double damage, double expectedHull, double expectedCondition, bool broken)
    {
        var drone = Drone.Start(Patrolling).Damaged(damage);

        Assert.Equal(expectedHull, drone.Hull);
        Assert.Equal(expectedCondition, drone.Condition);
        Assert.Equal(broken, drone.IsBroken);
    }
}
