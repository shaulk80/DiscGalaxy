using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// <see cref="TestWeapons.Missile"/> (500 px/s, turns 2 rad/s, 8 damage in a blast of radius 50) in a step of
/// 0.1 s (a path of 50 px), in an arena with a wall at 1000 px and an asteroid of radius 50 at (300, 0)
/// (<see cref="TestArenas.OneAsteroid"/>); drones have radius 10.
/// </summary>
public class MissileFlightTests
{
    private const double Step = 0.1;

    private static readonly Missile East = new(Vec2.Zero, 0, 1, null, TestWeapons.Missile.Missile!);

    private static MissilesResolved Fly(Missile missile, params ITarget[] drones)
    {
        return MissileFlight.Step([missile], drones, TestArenas.OneAsteroid, Step);
    }

    private static Drone DroneAt(double x, double y, double hull = 20)
    {
        return Drone.Start(new DronePlacement(x, y, 10, 20)) with { Hull = hull };
    }

    [Fact]
    public void A_missile_with_no_lock_flies_straight_on()
    {
        var resolved = Fly(East, DroneAt(0, 500));

        Assert.Equal(East with { Position = new Vec2(50, 0), SecondsLeft = 0.9 }, Assert.Single(resolved.Missiles));
        Assert.Empty(resolved.Blasts);
    }

    [Theory]
    [InlineData(0, 500, 0.2)]
    [InlineData(0, -500, -0.2)]
    [InlineData(500, 50.167, 0.1)]
    public void A_missile_turns_toward_its_target_by_at_most_its_turn_rate(double droneX, double droneY, double expectedHeading)
    {
        var resolved = Fly(East with { Target = 0 }, DroneAt(droneX, droneY));

        var missile = Assert.Single(resolved.Missiles);
        Assert.Equal(expectedHeading, missile.Heading, 3);
        Assert.Equal(Vec2.FromAngle(missile.Heading).X * 50, missile.Position.X, 9);
        Assert.Equal(0, missile.Target);
    }

    [Fact]
    public void A_missile_whose_target_broke_up_loses_its_lock_and_flies_straight()
    {
        var resolved = Fly(East with { Target = 0 }, DroneAt(0, 500, hull: 0));

        Assert.Equal(East with { Position = new Vec2(50, 0), SecondsLeft = 0.9 }, Assert.Single(resolved.Missiles));
    }

    [Fact]
    public void A_missile_explodes_on_the_first_drone_it_touches_and_the_blast_hits_every_drone_in_its_radius()
    {
        var resolved = Fly(East, DroneAt(40, 0), DroneAt(30, 55), DroneAt(30, 65), DroneAt(30, -40, hull: 0));

        Assert.Empty(resolved.Missiles);
        Assert.Equal(new Blast(new Vec2(30, 0), 50), Assert.Single(resolved.Blasts));
        Assert.Equal([12.0, 12.0, 20.0, 0.0], resolved.Targets.Select(drone => drone.Hull));
        Assert.Equal(
            [new ShotHit(new Vec2(30, 0), HitTarget.Target, 0, false, WeaponKind.Missile, 8), new ShotHit(new Vec2(30, 45), HitTarget.Target, 1, false, WeaponKind.Missile, 8)],
            resolved.Hits);
    }

    [Fact]
    public void The_blast_that_takes_the_last_hull_points_breaks_the_drone()
    {
        var resolved = Fly(East, DroneAt(40, 0, hull: 8));

        Assert.True(resolved.Targets[0].IsBroken);
        Assert.True(Assert.Single(resolved.Hits).BrokeTarget);
    }

    [Theory]
    [InlineData(220, 0, 0, 250, 0)]
    [InlineData(0, 960, Math.PI / 2, 0, 1000)]
    public void Asteroids_and_the_wall_set_a_missile_off(double fromX, double fromY, double heading, double blastX, double blastY)
    {
        var resolved = Fly(East with { Position = new Vec2(fromX, fromY), Heading = heading });

        Assert.Empty(resolved.Missiles);
        var blast = Assert.Single(resolved.Blasts);
        Assert.Equal(blastX, blast.Center.X, 9);
        Assert.Equal(blastY, blast.Center.Y, 9);
    }

    [Fact]
    public void A_missile_explodes_where_it_is_when_its_time_runs_out()
    {
        var resolved = Fly(East with { SecondsLeft = 0.05 }, DroneAt(25, 40));

        Assert.Empty(resolved.Missiles);
        Assert.Equal(new Blast(new Vec2(25, 0), 50), Assert.Single(resolved.Blasts));
        Assert.Equal(12, resolved.Targets[0].Hull);
    }
}
