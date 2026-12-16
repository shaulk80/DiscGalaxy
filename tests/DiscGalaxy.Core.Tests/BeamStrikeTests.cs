using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Beams of 1 damage in an arena with a wall at 1000 px and an asteroid of radius 50 at (300, 0)
/// (<see cref="TestArenas.OneAsteroid"/>); drones have radius 10. Wide beams burn a strip 40 px across.
/// </summary>
public class BeamStrikeTests
{
    private static BeamsResolved Burn(Vec2 from, Vec2 to, params ITarget[] drones)
    {
        return BeamStrike.Resolve([new BeamShot(new Segment(from, to), 1)], drones, TestArenas.OneAsteroid);
    }

    private static BeamsResolved BurnStrip(Vec2 from, Vec2 to, params ITarget[] drones)
    {
        return BeamStrike.Resolve([new BeamShot(new Segment(from, to), 1, Width: 40)], drones, TestArenas.OneAsteroid);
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

    [Fact]
    public void A_wide_beam_hits_every_drone_that_reaches_into_its_strip_once_and_passes_through_them()
    {
        // The strip runs along y = 200 from x = 0 to 500, its edges at y = 180 and 220; a drone reaches 10 px from its center.
        var resolved = BurnStrip(new Vec2(0, 200), new Vec2(500, 200), DroneAt(100, 200), DroneAt(200, 229), DroneAt(300, 231), DroneAt(400, 175), DroneAt(450, 200, hull: 0));

        var beam = Assert.Single(resolved.Beams);
        Assert.Equal(new BeamTrace(new Segment(new Vec2(0, 200), new Vec2(500, 200)), false, 40) { Burns = beam.Burns }, beam);
        Assert.Equal([0, 1, 3], resolved.Hits.Select(hit => hit.TargetIndex ?? -1));
        Assert.All(resolved.Hits, hit => Assert.True(hit.IsBurn));
        Assert.Equal([19.0, 19.0, 20.0, 19.0, 0.0], resolved.Targets.Select(drone => drone.Hull));
        // Each drone is hit where the line of the strip nearest its center enters it.
        Vec2[] burns = [new Vec2(90, 200), new Vec2(200 - Math.Sqrt(19), 220), new Vec2(400 - Math.Sqrt(75), 180)];
        Assert.Equal(burns.Length, beam.Burns.Count);
        Assert.All(burns.Zip(beam.Burns), pair => Assert.Equal(0, (pair.First - pair.Second).Length, 9));
    }

    [Fact]
    public void An_asteroid_on_a_wide_beams_middle_line_ends_its_strip_and_covers_the_drones_behind_it()
    {
        // The asteroid at (300, 0) of radius 50 lies across the whole strip along y = 0 from x = 250 on.
        var resolved = BurnStrip(Vec2.Zero, new Vec2(500, 0), DroneAt(100, 15), DroneAt(380, 0), DroneAt(380, 28));

        var beam = Assert.Single(resolved.Beams);
        Assert.Equal(new Vec2(250, 0), beam.Ray.To);
        Assert.True(beam.Stopped);
        Assert.Equal([HitTarget.Target, HitTarget.Asteroid], resolved.Hits.Select(hit => hit.Target));
        Assert.Equal([19.0, 20.0, 20.0], resolved.Targets.Select(drone => drone.Hull));
    }

    [Fact]
    public void An_asteroid_beside_a_wide_beams_middle_line_covers_only_the_drones_on_its_side()
    {
        // The strip along y = 60 has its edges at y = 40 and 80; the asteroid reaches up to y = 50, below the middle line.
        var resolved = BurnStrip(new Vec2(0, 60), new Vec2(500, 60), DroneAt(380, 40), DroneAt(380, 75));

        var beam = Assert.Single(resolved.Beams);
        Assert.Equal(new Vec2(500, 60), beam.Ray.To);
        Assert.False(beam.Stopped);
        Assert.Equal(1, Assert.Single(resolved.Hits).TargetIndex);
        Assert.Equal([20.0, 19.0], resolved.Targets.Select(drone => drone.Hull));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(40)]
    public void A_pulse_marks_its_trace_and_its_hits_as_a_pulse(double width)
    {
        var shot = new BeamShot(new Segment(Vec2.Zero, new Vec2(0, 200)), 6, width, Loop: null);

        var resolved = BeamStrike.Resolve([shot], [DroneAt(0, 100)], TestArenas.OneAsteroid);

        Assert.True(Assert.Single(resolved.Beams).Pulse);
        var hit = Assert.Single(resolved.Hits);
        Assert.True(hit.Pulse);
        Assert.False(hit.IsBurn);
        Assert.Equal(14, resolved.Targets[0].Hull);
    }
}
