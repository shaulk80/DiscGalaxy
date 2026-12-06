using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The diamond hull at the origin, nose east at (10, 0), against a drone of radius 10 centered at (19, 0), 1 px
/// into the nose, in an arena with bounce 0.5 (<see cref="TestArenas.OneAsteroid"/>: an asteroid of radius 50 at
/// (300, 0), wall at 1000).
/// </summary>
public class TargetCollisionsTests
{
    private static readonly Polygon Diamond = TestHulls.Shape(TestHulls.Diamond);

    private static readonly ShipState EastAt100 = new(Vec2.Zero, new Vec2(100, 0), 0);

    private static Drone Ahead(DronePatrol? patrol = null)
    {
        return Drone.Start(new DronePlacement(19, 0, 10, 20, patrol));
    }

    private static TargetBump Bump(ShipState ship, Drone drone, double mass = 1)
    {
        var arena = TestArenas.OneAsteroid with { DroneKnock = TestArenas.EvenKnock with { Mass = mass } };
        return TargetCollisions.Bump(ship, Diamond, [drone], arena);
    }

    /// <summary>Closing at 100 px/s with bounce 0.5 makes 150 px/s of change, shared like the 1 px overlap.</summary>
    [Theory]
    [InlineData(1, 25, 75, -0.5, 19.5)]
    [InlineData(3, -12.5, 37.5, -0.75, 19.25)]
    public void Ship_and_drone_share_the_push_and_the_bounce_by_mass(
        double mass, double shipSpeed, double droneSpeed, double shipX, double droneX)
    {
        var bump = Bump(EastAt100, Ahead(), mass);

        Assert.Equal(shipSpeed, bump.Ship.Velocity.X, 9);
        Assert.Equal(droneSpeed, ((Drone)bump.Targets[0]).Drift.X, 9);
        Assert.Equal(shipX, bump.Ship.Position.X, 9);
        Assert.Equal(droneX, ((Drone)bump.Targets[0]).Position.X, 9);
        Assert.Equal(droneX - 19, ((Drone)bump.Targets[0]).Offset.X, 9);
    }

    [Fact]
    public void A_drone_patrolling_into_a_ship_at_rest_pushes_it_away()
    {
        var bump = Bump(EastAt100 with { Velocity = Vec2.Zero }, Ahead(new DronePatrol(-100, 0, 100)));

        Assert.Equal(-75, bump.Ship.Velocity.X, 9);
        Assert.Equal(75, ((Drone)bump.Targets[0]).Drift.X, 9);
    }

    [Fact]
    public void A_ship_already_moving_away_is_only_separated_from_the_drone()
    {
        var bump = Bump(EastAt100 with { Velocity = new Vec2(-100, 0) }, Ahead());

        Assert.Equal(new Vec2(-100, 0), bump.Ship.Velocity);
        Assert.Equal(Vec2.Zero, ((Drone)bump.Targets[0]).Drift);
        Assert.Equal(-0.5, bump.Ship.Position.X, 9);
    }

    [Theory]
    [InlineData(0, 19)]
    [InlineData(20, 50)]
    public void A_broken_drone_or_one_out_of_reach_does_not_touch_the_ship(double hull, double droneX)
    {
        var drone = Drone.Start(new DronePlacement(droneX, 0, 10, 20)) with { Hull = hull };

        var bump = Bump(EastAt100, drone);

        Assert.Equal(EastAt100, bump.Ship);
        Assert.Equal(drone, bump.Targets[0]);
    }

    /// <summary>A drone knocked 5 px into the asteroid or the wall at 100 px/s is put back and bounces at 50 px/s.</summary>
    [Theory]
    [InlineData(245, 0, 1, 0, 240, 0)]
    [InlineData(0, 995, 0, 1, 0, 990)]
    public void A_knocked_drone_is_kept_out_of_asteroids_and_inside_the_wall(
        double x, double y, double directionX, double directionY, double expectedX, double expectedY)
    {
        var start = Drone.Start(new DronePlacement(0, 100, 10, 20));
        var direction = new Vec2(directionX, directionY);
        var knocked = start.Knocked(new Vec2(x, y) - start.Position, direction * 100);

        var clear = TargetCollisions.KeepClear(knocked, TestArenas.OneAsteroid);

        Assert.Equal(expectedX, clear.Position.X, 9);
        Assert.Equal(expectedY, clear.Position.Y, 9);
        Assert.Equal(-50, clear.Drift.Dot(direction), 9);
    }
}
