using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The planet of game/data/arenas/planet.json with the game's hulls (decision 0070).</summary>
public class PlanetDataTests
{
    private const double Step = 1.0 / 60;

    private static readonly ArenaLayout Arena = GameDataFiles.Arena("planet");

    private static readonly Planet Planet = Arena.Planet!;

    /// <summary>The rocks would be in the way of the flights below.</summary>
    private static readonly ArenaLayout PlanetAlone = Arena with { Asteroids = [] };

    public static TheoryData<string> Hulls()
    {
        return [.. GameDataFiles.Hulls().Hulls.Select(hull => hull.Id)];
    }

    /// <summary>A ship above the planet, as seen on the screen, that far from its surface; its heading and speed point down for a dive, up for a climb.</summary>
    private static Ship Above(ShipParameters hull, double height, bool dives, double speed)
    {
        var direction = new Vec2(0, dives ? 1 : -1);
        var position = Planet.Shape.Center - new Vec2(0, Planet.Radius + height);
        return Ship.Start(hull) with { Motion = new ShipState(position, direction * speed, direction.Angle) };
    }

    /// <summary>The widest enemy, turned any way, fits between the planet and any rock, and between the planet and the wall.</summary>
    [Fact]
    public void The_planet_leaves_room_for_the_widest_enemy()
    {
        var widest = 2 * GameDataFiles.Enemies().Enemies.Max(kind => kind.HullShape.Reach);

        Assert.True(Arena.Radius - Planet.Shape.Center.Length - Planet.Radius > widest);
        Assert.All(Arena.Asteroids, rock => Assert.True((rock.Shape.Center - Planet.Shape.Center).Length - rock.Radius - Planet.Radius > widest, $"{rock} is too near to the planet."));
    }

    [Theory]
    [MemberData(nameof(Hulls))]
    public void Every_hull_climbs_off_the_surface_on_its_engine(string hullId)
    {
        var hull = ScriptedFights.Hull(hullId);
        var ship = Above(hull, hull.HullShape.Reach + 1, dives: false, speed: 0);
        for (var step = 0; step < 5 / Step; step++)
        {
            ship = ship.Step(ShipInput.None with { Thrust = 1 }, hull, PlanetAlone, Step);
        }

        Assert.True((ship.Motion.Position - Planet.Shape.Center).Length > Planet.Radius + 400, $"{hullId} is at {ship.Motion.Position}.");
        Assert.Equal(hull.HullPoints, ship.Hull);
    }

    /// <summary>A dive at full thrust passes the speed limit, and the impact at its end costs a good part of the hull but not all of it.</summary>
    [Theory]
    [MemberData(nameof(Hulls))]
    public void A_dive_passes_the_speed_limit_and_its_impact_is_survived(string hullId)
    {
        var hull = ScriptedFights.Hull(hullId);
        var ship = Above(hull, 1000, dives: true, hull.MaxSpeed);
        var fastest = 0.0;
        for (var step = 0; step < 4 / Step && ship.Hull >= hull.HullPoints; step++)
        {
            ship = ship.Step(ShipInput.None with { Thrust = 1 }, hull, PlanetAlone, Step);
            fastest = Math.Max(fastest, ship.Motion.Velocity.Length);
        }

        Assert.InRange(fastest, hull.MaxSpeed * 1.1, hull.MaxSpeed * 1.5);
        Assert.InRange(ship.Hull / hull.HullPoints, 0.05, 0.9);
    }

    /// <summary>With flight assist on and off, a ship that does nothing at the start of a fight falls, but slowly: after three seconds it is still 200 px off the surface.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_still_ship_has_time_at_the_start(bool drifts)
    {
        var hull = GameDataFiles.Ship();
        var ship = Ship.Start(hull);
        var fell = 0.0;
        for (var step = 0; step < 3 / Step; step++)
        {
            ship = ship.Step(ShipInput.None with { Drift = drifts }, hull, Arena, Step);
            fell = Math.Max(fell, ship.Motion.Position.Y);
        }

        Assert.Equal(hull.HullPoints, ship.Hull);
        Assert.InRange(fell, 20, Planet.Y - Planet.Radius - 200);
    }

    /// <summary>
    /// Without a touch of the controls the ship falls straight at the planet's middle, wherever its nose points, and lies still
    /// where it lands (hand test of 2026-12-31: it slid toward its nose or tail, and round the planet). The bounce of its landing may
    /// move it by a few pixels.
    /// </summary>
    [Theory]
    [MemberData(nameof(HeadingsAndDrift))]
    public void A_ship_left_alone_falls_straight_and_stays_where_it_lands(string hullId, int degrees, bool drifts)
    {
        var hull = ScriptedFights.Hull(hullId);
        var ship = Above(hull, 300, dives: true, speed: 0);
        ship = ship with { Motion = ship.Motion with { Heading = degrees * Math.PI / 180 } };
        var farthest = 0.0;
        for (var step = 0; step < 20 / Step; step++)
        {
            ship = ship.Step(ShipInput.None with { Drift = drifts }, hull, PlanetAlone, Step);
            farthest = Math.Max(farthest, Math.Abs(ship.Motion.Position.X - Planet.X));
        }

        Assert.InRange(farthest, 0, 5);
        Assert.InRange((ship.Motion.Position - Planet.Shape.Center).Length, Planet.Radius, Planet.Radius + hull.HullShape.Reach + 5);
    }

    public static TheoryData<string, int, bool> HeadingsAndDrift()
    {
        var data = new TheoryData<string, int, bool>();
        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            foreach (var degrees in new[] { 0, 30, 45, 100, 160, 250 })
            {
                data.Add(hull.Id, degrees, false);
                data.Add(hull.Id, degrees, true);
            }
        }

        return data;
    }

    /// <summary>With flight assist on, a fall from the start of the fight, or from the edge of the pull, ends softly enough to cost nothing.</summary>
    [Theory]
    [InlineData(800)]
    [InlineData(1190)]
    public void Falling_onto_the_planet_with_flight_assist_does_not_hurt(double height)
    {
        Assert.All(GameDataFiles.Hulls().Hulls, hull =>
        {
            var ship = Above(hull, height, dives: true, speed: 0);
            for (var step = 0; step < 60 / Step; step++)
            {
                ship = ship.Step(ShipInput.None, hull, PlanetAlone, Step);
            }

            Assert.InRange((ship.Motion.Position - Planet.Shape.Center).Length, Planet.Radius, Planet.Radius + hull.HullShape.Reach + 5);
            Assert.Equal(hull.HullPoints, ship.Hull);
        });
    }

    /// <summary>A pass close by the planet at full thrust leaves the ship faster than its limit for a good while after it has passed it.</summary>
    [Theory]
    [MemberData(nameof(Hulls))]
    public void A_pass_close_by_the_planet_keeps_its_speed_for_a_while(string hullId)
    {
        var hull = ScriptedFights.Hull(hullId);
        var start = Planet.Shape.Center + new Vec2(-Planet.Radius - 250, -1000);
        var ship = Ship.Start(hull) with { Motion = new ShipState(start, new Vec2(0, hull.MaxSpeed), Math.PI / 2) };
        var secondsAfter = 0.0;
        var fastest = 0.0;
        for (var step = 0; step < 8 / Step; step++)
        {
            ship = ship.Step(ShipInput.None with { Thrust = 1 }, hull, PlanetAlone with { Radius = 100_000 }, Step);
            var speed = ship.Motion.Velocity.Length;
            fastest = Math.Max(fastest, speed);
            if (ship.Motion.Position.Y > Planet.Y && speed > hull.MaxSpeed * 1.03)
            {
                secondsAfter += Step;
            }
        }

        Assert.Equal(hull.HullPoints, ship.Hull);
        Assert.True(secondsAfter >= 1.5, $"{hullId}: {fastest:0} px/s at most, above {hull.MaxSpeed:0} for {secondsAfter:0.00} s after the planet.");
    }
}
