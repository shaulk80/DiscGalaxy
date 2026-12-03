using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Hull radius 10 in <see cref="TestArenas.OneAsteroid"/>: the hull touches the wall at 990 px from the center and the asteroid at 60 px from (300, 0).</summary>
public class ArenaCollisionsTests
{
    private const double HullRadius = 10;

    [Theory]
    [InlineData(0.0, 0.0, 100.0, 0.0, 0.0, 0.0, 100.0, 0.0)]
    [InlineData(995.0, 0.0, 100.0, 0.0, 990.0, 0.0, -50.0, 0.0)]
    [InlineData(995.0, 0.0, 100.0, 40.0, 990.0, 0.0, -50.0, 40.0)]
    [InlineData(0.0, -1000.0, 0.0, -80.0, 0.0, -990.0, 0.0, 40.0)]
    [InlineData(995.0, 0.0, -20.0, 0.0, 990.0, 0.0, -20.0, 0.0)]
    [InlineData(245.0, 0.0, 100.0, 0.0, 240.0, 0.0, -50.0, 0.0)]
    [InlineData(300.0, -55.0, 30.0, 100.0, 300.0, -60.0, 30.0, -50.0)]
    [InlineData(370.0, 0.0, -100.0, 0.0, 370.0, 0.0, -100.0, 0.0)]
    public void Wall_and_asteroid_put_the_hull_back_against_them_and_bounce_the_speed_into_them(
        double x, double y, double vx, double vy, double expectedX, double expectedY, double expectedVx, double expectedVy)
    {
        var ship = new ShipState(new Vec2(x, y), new Vec2(vx, vy), 0);

        var resolved = ArenaCollisions.Resolve(ship, HullRadius, TestArenas.OneAsteroid);

        AssertNear(new Vec2(expectedX, expectedY), resolved.Position);
        AssertNear(new Vec2(expectedVx, expectedVy), resolved.Velocity);
        Assert.Equal(0, resolved.Heading);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, -50.0)]
    [InlineData(1.0, -100.0)]
    public void Bounce_share_sets_the_speed_back_from_the_wall(double bounce, double expectedVx)
    {
        var arena = TestArenas.OneAsteroid with { Bounce = bounce };
        var ship = new ShipState(new Vec2(995, 0), new Vec2(100, 0), 0);

        var resolved = ArenaCollisions.Resolve(ship, HullRadius, arena);

        AssertNear(new Vec2(expectedVx, 0), resolved.Velocity);
    }

    [Fact]
    public void A_ship_on_an_asteroid_center_is_pushed_out_behind_its_tail()
    {
        var ship = new ShipState(new Vec2(300, 0), Vec2.Zero, 0);

        var resolved = ArenaCollisions.Resolve(ship, HullRadius, TestArenas.OneAsteroid);

        AssertNear(new Vec2(240, 0), resolved.Position);
    }

    [Theory]
    [InlineData(0.0, 0.0, true)]
    [InlineData(990.0, 0.0, true)]
    [InlineData(991.0, 0.0, false)]
    [InlineData(240.0, 0.0, true)]
    [InlineData(241.0, 0.0, false)]
    [InlineData(300.0, 0.0, false)]
    public void Is_clear_inside_the_wall_and_off_every_asteroid(double x, double y, bool expected)
    {
        Assert.Equal(expected, ArenaCollisions.IsClear(new Vec2(x, y), HullRadius, TestArenas.OneAsteroid));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void A_ship_on_full_afterburner_never_leaves_the_arena_or_enters_the_asteroid(int stepsPerSecond)
    {
        // Burning toward the asteroid, past it into the wall, and turning, for 10 seconds.
        var parameters = TestShipParameters.Default with { HullRadius = HullRadius };
        var input = ShipInput.None with { Thrust = 1, Turn = 0.1, Afterburner = true };
        var ship = Ship.Start(parameters);
        for (var step = 0; step < 10 * stepsPerSecond; step++)
        {
            ship = ship.Step(input, parameters, TestArenas.OneAsteroid, 1.0 / stepsPerSecond);

            Assert.True(ArenaCollisions.IsClear(ship.Motion.Position, HullRadius, TestArenas.OneAsteroid), $"Step {step}: {ship.Motion}");
        }
    }

    private static void AssertNear(Vec2 expected, Vec2 actual)
    {
        Assert.Equal(expected.X, actual.X, precision: 6);
        Assert.Equal(expected.Y, actual.Y, precision: 6);
    }
}
