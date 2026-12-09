using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Beams of 1 damage in an arena with a wall at 1000 px and an asteroid of radius 50 at (300, 0)
/// (<see cref="TestArenas.OneAsteroid"/>); drones have radius 10.
/// </summary>
public class BeamStrikeTests
{
    private static BeamsResolved Burn(Vec2 from, Vec2 to, params ITarget[] drones)
    {
        return BeamStrike.Resolve([new BeamShot(new Segment(from, to), 1)], drones, TestArenas.OneAsteroid);
    }

    private static Drone DroneAt(double x, double y, double hull = 20)
    {
        return Drone.Start(new DronePlacement(x, y, 10, 20)) with { Hull = hull };
    }

    [Fact]
    public void A_beam_with_nothing_on_it_reaches_its_full_range()
    {
        var resolved = Burn(Vec2.Zero, new Vec2(0, 200));

        Assert.Equal(new BeamTrace(new Segment(Vec2.Zero, new Vec2(0, 200)), false), Assert.Single(resolved.Beams));
        Assert.Empty(resolved.Hits);
    }

    [Fact]
    public void A_beam_stops_at_the_first_drone_and_takes_the_steps_damage()
    {
        var resolved = Burn(Vec2.Zero, new Vec2(0, 200), DroneAt(0, 150), DroneAt(0, 100));

        Assert.Equal(new BeamTrace(new Segment(Vec2.Zero, new Vec2(0, 90)), true), Assert.Single(resolved.Beams));
        Assert.Equal(new ShotHit(new Vec2(0, 90), HitTarget.Target, 1, false, WeaponKind.Beam, 1), Assert.Single(resolved.Hits));
        Assert.Equal([20.0, 19.0], resolved.Targets.Select(drone => drone.Hull));
    }

    [Fact]
    public void The_step_that_takes_the_last_hull_points_breaks_the_drone()
    {
        var resolved = Burn(Vec2.Zero, new Vec2(0, 200), DroneAt(0, 100, hull: 0.5));

        Assert.True(resolved.Targets[0].IsBroken);
        Assert.True(Assert.Single(resolved.Hits).BrokeTarget);
    }

    [Fact]
    public void A_beam_passes_through_a_broken_drone()
    {
        var resolved = Burn(Vec2.Zero, new Vec2(0, 200), DroneAt(0, 100, hull: 0));

        Assert.Equal(new BeamTrace(new Segment(Vec2.Zero, new Vec2(0, 200)), false), Assert.Single(resolved.Beams));
        Assert.Empty(resolved.Hits);
    }

    [Theory]
    [InlineData(0, 0, 400, 0, 250, 0, HitTarget.Asteroid)]
    [InlineData(0, 900, 0, 1200, 0, 1000, HitTarget.Wall)]
    public void Asteroids_and_the_wall_cut_a_beam_short(double fromX, double fromY, double toX, double toY, double endX, double endY, HitTarget target)
    {
        // The drone behind the asteroid is in the beam's range, but in cover.
        var resolved = Burn(new Vec2(fromX, fromY), new Vec2(toX, toY), DroneAt(380, 0));

        var beam = Assert.Single(resolved.Beams);
        Assert.Equal(new Vec2(endX, endY), beam.Ray.To);
        Assert.True(beam.Stopped);
        Assert.Equal(new ShotHit(new Vec2(endX, endY), target, null, false, WeaponKind.Beam, 1), Assert.Single(resolved.Hits));
        Assert.Equal(20, resolved.Targets[0].Hull);
    }
}
