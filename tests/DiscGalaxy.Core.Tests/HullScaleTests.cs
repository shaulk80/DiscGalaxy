using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class HullScaleTests
{
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void Ship_hull_and_shield_ring_grow_and_its_flight_stays(double factor)
    {
        var ship = TestShipParameters.Default;

        var scaled = HullScale.Ship(ship, factor);

        Assert.Equal(ship.HullShape.Reach * factor, scaled.HullShape.Reach, precision: 6);
        Assert.Equal(ship.HullShape.Area * factor * factor, scaled.HullShape.Area, precision: 6);
        Assert.Equal(ship.Shield.Radius * factor, scaled.Shield.Radius, precision: 6);
        Assert.Equal(ship.Flight, scaled.Flight);
        Assert.Equal(ship.Shield.EnergyPerSecond, scaled.Shield.EnergyPerSecond);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void Enemy_hulls_and_front_shields_grow_and_their_behavior_stays(double factor)
    {
        var catalog = new EnemyCatalog([TestEnemies.Fighter, TestEnemies.Gunship, TestEnemies.Raider]);

        var scaled = HullScale.Enemies(catalog, factor);

        for (var index = 0; index < catalog.Enemies.Count; index++)
        {
            var kind = catalog.Enemies[index];
            var grown = scaled.Enemies[index];
            Assert.Equal(kind.HullShape.Reach * factor, grown.HullShape.Reach, precision: 6);
            Assert.Equal(kind.FrontShield?.Radius * factor, grown.FrontShield?.Radius);
            Assert.Equal(kind.FrontShield?.HalfAngle, grown.FrontShield?.HalfAngle);
            Assert.Equal(kind.Raid, grown.Raid);
            Assert.Equal(kind.Gun, grown.Gun);
        }
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void Drones_grow_in_place(double factor)
    {
        var arena = TestArenas.OneAsteroid with
        {
            Drones = [new DronePlacement(X: 100, Y: 200, Radius: 16, Hull: 30)],
        };

        var scaled = HullScale.Arena(arena, factor);

        var drone = Assert.Single(scaled.Drones);
        Assert.Equal(16 * factor, drone.Radius, precision: 6);
        Assert.Equal(arena.Drones[0].Start, drone.Start);
        Assert.Equal(arena.Asteroids, scaled.Asteroids);
    }
}
