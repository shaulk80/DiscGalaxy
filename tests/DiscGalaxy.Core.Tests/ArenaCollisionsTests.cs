using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// In <see cref="TestArenas.OneAsteroid"/> (wall at 1000 px, asteroid of radius 50 at (300, 0)). The
/// <see cref="TestHulls.Diamond"/> hull, flying along an axis, touches the wall at 990 px from the center and the
/// asteroid at 60 px from (300, 0).
/// </summary>
public class ArenaCollisionsTests
{
    private const double StepsPerSecond = 60;

    /// <summary>A hull put against a surface may sit this far inside it, from floating point rounding.</summary>
    private const double Rounding = 1e-6;

    private static readonly Polygon Diamond = TestHulls.Shape(TestHulls.Diamond);

    private static readonly Circle Rock = TestArenas.OneAsteroid.Asteroids[0].Shape;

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

        var resolved = ArenaCollisions.Resolve(ship, Diamond, TestArenas.OneAsteroid);

        AssertNear(new Vec2(expectedX, expectedY), resolved.Position);
        AssertNear(new Vec2(expectedVx, expectedVy), resolved.Velocity);
        Assert.Equal(0, resolved.Heading);
    }

    /// <summary>
    /// The <see cref="TestHulls.Bar"/> hull reaches 20 px along its length and 4 px across it: it touches the
    /// asteroid where its outline does, whichever way it points (a circle around it would stop it 20 px off the
    /// rock on its sides). A turned hull with no speed is pushed off without gaining any.
    /// </summary>
    [Theory]
    [InlineData(0.0, 300.0, -50.0, 0.0, 100.0, 300.0, -54.0, 0.0, -50.0)]
    [InlineData(0.0, 235.0, 0.0, 100.0, 0.0, 230.0, 0.0, -50.0, 0.0)]
    [InlineData(Math.PI / 2, 300.0, -50.0, 0.0, 0.0, 300.0, -70.0, 0.0, 0.0)]
    [InlineData(Math.PI / 2, 250.0, 0.0, 100.0, 0.0, 246.0, 0.0, -50.0, 0.0)]
    public void The_hull_meets_the_asteroid_with_its_outline_not_with_a_circle_around_it(
        double heading, double x, double y, double vx, double vy, double expectedX, double expectedY, double expectedVx, double expectedVy)
    {
        var ship = new ShipState(new Vec2(x, y), new Vec2(vx, vy), heading);

        var resolved = ArenaCollisions.Resolve(ship, TestHulls.Shape(TestHulls.Bar), TestArenas.OneAsteroid);

        AssertNear(new Vec2(expectedX, expectedY), resolved.Position);
        AssertNear(new Vec2(expectedVx, expectedVy), resolved.Velocity);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, -50.0)]
    [InlineData(1.0, -100.0)]
    public void Bounce_share_sets_the_speed_back_from_the_wall(double bounce, double expectedVx)
    {
        var arena = TestArenas.OneAsteroid with { Bounce = bounce };
        var ship = new ShipState(new Vec2(995, 0), new Vec2(100, 0), 0);

        var resolved = ArenaCollisions.Resolve(ship, Diamond, arena);

        AssertNear(new Vec2(expectedVx, 0), resolved.Velocity);
    }

    [Theory]
    [InlineData(300.0, 0.0, 0.0)]
    [InlineData(296.0, 3.0, 0.0)]
    [InlineData(305.0, -2.0, 2.0)]
    public void A_ship_with_the_asteroid_center_inside_its_hull_is_pushed_clear(double x, double y, double heading)
    {
        var ship = new ShipState(new Vec2(x, y), Vec2.Zero, heading);
        var hull = TestHulls.Shape(TestHulls.Dart);

        var resolved = ArenaCollisions.Resolve(ship, hull, TestArenas.OneAsteroid);

        Assert.True(ArenaCollisions.IsClear(resolved, hull, TestArenas.OneAsteroid), $"{resolved}");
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
        var ship = new ShipState(new Vec2(x, y), Vec2.Zero, 0);

        Assert.Equal(expected, ArenaCollisions.IsClear(ship, Diamond, TestArenas.OneAsteroid));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void A_ship_on_full_afterburner_never_leaves_the_arena_or_enters_the_asteroid(int stepsPerSecond)
    {
        // Burning toward the asteroid, past it into the wall, and turning, for 10 seconds.
        var parameters = TestShipParameters.Default with { Hull = TestHulls.Dart };
        var input = ShipInput.None with { Thrust = 1, Turn = 0.1, Afterburner = true };
        var ship = Ship.Start(parameters);
        for (var step = 0; step < 10 * stepsPerSecond; step++)
        {
            ship = ship.Step(input, parameters, TestArenas.OneAsteroid, 1.0 / stepsPerSecond);

            Assert.True(ArenaCollisions.IsClear(ship.Motion, parameters.HullShape, TestArenas.OneAsteroid), $"Step {step}: {ship.Motion}");
        }
    }

    /// <summary>
    /// The owner's M2 finding: strafing the side into a rock stopped the ship with a visible gap. The dart starts
    /// 100 px above the asteroid and meets it with its right side (strafe right), its left side (strafe left),
    /// its nose (thrust) or its tail (drifting backwards); its outline must reach the rock and never enter it.
    /// </summary>
    [Theory]
    [InlineData(0.0, 0.0, 1.0, 0.0, false)]
    [InlineData(Math.PI, 0.0, -1.0, 0.0, false)]
    [InlineData(Math.PI / 2, 1.0, 0.0, 0.0, false)]
    [InlineData(-Math.PI / 2, 0.0, 0.0, 60.0, true)]
    public void Every_side_of_the_dart_touches_the_asteroid_without_a_gap(double heading, double thrust, double strafe, double startSpeed, bool drift)
    {
        var parameters = TestShipParameters.Default with { Hull = TestHulls.Dart };
        var input = ShipInput.None with { Thrust = thrust, Strafe = strafe, Drift = drift };
        var ship = Ship.Start(parameters) with { Motion = new ShipState(new Vec2(300, -100), new Vec2(0, startSpeed), heading) };
        var closest = double.MaxValue;
        for (var step = 0; step < 5 * StepsPerSecond; step++)
        {
            ship = ship.Step(input, parameters, TestArenas.OneAsteroid, 1.0 / StepsPerSecond);

            Assert.True(ArenaCollisions.IsClear(ship.Motion, parameters.HullShape, TestArenas.OneAsteroid), $"Step {step}: {ship.Motion}");
            closest = Math.Min(closest, Gap(ship.Motion, parameters.HullShape));
        }

        Assert.InRange(closest, -Rounding, 0.01);
    }

    /// <summary>Pixels between the hull's outline and the asteroid's edge.</summary>
    private static double Gap(ShipState ship, Polygon hull)
    {
        var nearest = hull.Placed(ship.Position, ship.Heading).NearestPoint(Rock.Center);
        return (nearest - Rock.Center).Length - Rock.Radius;
    }

    private static void AssertNear(Vec2 expected, Vec2 actual)
    {
        Assert.Equal(expected.X, actual.X, precision: 6);
        Assert.Equal(expected.Y, actual.Y, precision: 6);
    }
}
