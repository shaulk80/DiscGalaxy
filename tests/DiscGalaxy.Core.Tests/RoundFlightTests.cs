using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Rounds fired east from the origin at 1000 px/s, 5 damage, in a step of 0.1 s (a path of 100 px), in an arena
/// with a wall at 1000 px and an asteroid of radius 50 at (300, 0) (<see cref="TestArenas.OneAsteroid"/>).
/// </summary>
public class RoundFlightTests
{
    private const double Step = 0.1;

    private static readonly Round East = new(Vec2.Zero, new Vec2(1000, 0), 1, 5);

    private static ShotsResolved Fly(Round round, params ITarget[] drones)
    {
        return RoundFlight.Step([round], drones, TestArenas.OneAsteroid, Step);
    }

    private static Drone DroneAt(double x, double y, double hull = 20)
    {
        return Drone.Start(new DronePlacement(x, y, 10, 20)) with { Hull = hull };
    }

    [Fact]
    public void A_round_with_nothing_in_its_way_flies_on()
    {
        var resolved = Fly(East);

        Assert.Equal(East with { Position = new Vec2(100, 0), SecondsLeft = 0.9 }, Assert.Single(resolved.Rounds));
        Assert.Empty(resolved.Hits);
    }

    [Fact]
    public void A_round_is_gone_when_its_time_runs_out()
    {
        Assert.Empty(Fly(East with { SecondsLeft = 0.05 }).Rounds);
    }

    [Fact]
    public void A_round_hits_a_drone_on_its_path_even_when_it_would_jump_past_it_in_one_step()
    {
        var resolved = Fly(East, DroneAt(60, 0));

        Assert.Empty(resolved.Rounds);
        Assert.Equal(15, resolved.Targets[0].Hull);
        Assert.Equal(new ShotHit(new Vec2(50, 0), HitTarget.Target, 0, false, WeaponKind.Cannon, 5), Assert.Single(resolved.Hits));
    }

    [Fact]
    public void The_hit_that_takes_the_last_hull_points_breaks_the_drone()
    {
        var resolved = Fly(East, DroneAt(60, 0, hull: 4));

        Assert.True(resolved.Targets[0].IsBroken);
        Assert.True(Assert.Single(resolved.Hits).BrokeTarget);
    }

    [Fact]
    public void The_first_drone_on_the_path_takes_the_hit()
    {
        var resolved = Fly(East, DroneAt(80, 0), DroneAt(40, 0));

        Assert.Equal(1, Assert.Single(resolved.Hits).TargetIndex);
        Assert.Equal(20, resolved.Targets[0].Hull);
    }

    [Fact]
    public void A_round_passes_through_a_broken_drone()
    {
        var resolved = Fly(East, DroneAt(60, 0, hull: 0));

        Assert.Single(resolved.Rounds);
        Assert.Empty(resolved.Hits);
    }

    [Fact]
    public void An_asteroid_is_cover_for_a_drone_behind_it()
    {
        var resolved = Fly(East with { Position = new Vec2(200, 0) }, DroneAt(290, 0));

        Assert.Equal(new ShotHit(new Vec2(250, 0), HitTarget.Asteroid, null, false, WeaponKind.Cannon, 5), Assert.Single(resolved.Hits));
        Assert.Equal(20, resolved.Targets[0].Hull);
    }

    [Fact]
    public void The_wall_stops_a_round()
    {
        var resolved = Fly(East with { Position = new Vec2(0, 950) , Velocity = new Vec2(0, 1000) });

        Assert.Empty(resolved.Rounds);
        Assert.Equal(new ShotHit(new Vec2(0, 1000), HitTarget.Wall, null, false, WeaponKind.Cannon, 5), Assert.Single(resolved.Hits));
    }
}
