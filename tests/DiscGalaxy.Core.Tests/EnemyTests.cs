using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The <see cref="TestEnemies.Fighter"/> on its own and in whole fight steps at 60 per second.</summary>
public class EnemyTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipParameters Ship = TestShipParameters.Default;

    [Theory]
    [InlineData(0, -500, Math.PI / 2)]
    [InlineData(300, 0, Math.PI)]
    [InlineData(-300, 0, 0)]
    public void An_enemy_starts_at_rest_with_its_nose_toward_the_arena_center(double x, double y, double heading)
    {
        var enemy = Enemy.Start(TestEnemies.Fighter, new Vec2(x, y));

        Assert.Equal(heading, Math.Abs(enemy.Motion.Heading), 9);
        Assert.Equal(Vec2.Zero, enemy.Velocity);
        Assert.Equal(1, enemy.Condition);
        Assert.Equal(new Circle(new Vec2(x, y), 10), enemy.Shape);
    }

    [Fact]
    public void An_enemy_flies_by_the_flight_model_on_its_own_values()
    {
        var enemy = TestEnemies.At(new Vec2(-400, 0), 0);

        var moved = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, new ShipState(Vec2.Zero, Vec2.Zero, 0), TestArenas.Open), 1);

        Assert.Equal(new Vec2(100, 0), moved.Velocity);
        Assert.Equal(new Vec2(-300, 0), moved.Position);
    }

    [Fact]
    public void An_enemy_bounces_off_an_asteroid_like_the_ship()
    {
        var enemy = TestEnemies.At(new Vec2(235, 0), 0, new Vec2(100, 0));

        var moved = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, new ShipState(new Vec2(-400, 0), Vec2.Zero, 0), TestArenas.OneAsteroid), 0.1);

        Assert.True(moved.Velocity.X < 0, $"{moved.Velocity}");
        Assert.True(ArenaCollisions.IsClear(moved.Motion, TestEnemies.Fighter.HullShape, TestArenas.OneAsteroid), $"{moved.Position}");
    }

    /// <summary>The nose glows through the wind-up and stays lit through the burst; the round flies along the nose with the enemy's velocity.</summary>
    [Fact]
    public void The_fixed_gun_glows_then_fires_along_the_nose_carrying_the_enemys_velocity()
    {
        var ship = new ShipState(new Vec2(300, 0), Vec2.Zero, 0);
        var enemy = TestEnemies.At(Vec2.Zero, 0, new Vec2(50, 0));

        var winding = (Enemy)enemy.Aimed(ship, 0.25).Target;
        var firing = winding.Aimed(ship, 0.25);

        Assert.Equal(0.5, winding.WindUpFraction, 9);
        Assert.Equal(1, firing.Target.WindUpFraction);
        Assert.Equal(new Vec2(550, 0), firing.Round?.Velocity);
    }

    [Fact]
    public void A_broken_enemy_neither_moves_nor_fires()
    {
        var ship = new ShipState(new Vec2(300, 0), Vec2.Zero, 0);
        var broken = (Enemy)TestEnemies.At(Vec2.Zero, 0, new Vec2(50, 0)).Damaged(20);

        Assert.True(broken.IsBroken);
        Assert.Equal(broken, broken.Moved(TestEnemies.Alone(broken, ship, TestArenas.Open), 0.5));
        Assert.Null(broken.Aimed(ship, 1).Round);
    }

    [Fact]
    public void Cannon_rounds_break_an_enemy_and_win_the_fight()
    {
        var fight = Fight.Start(Ship, [TestWeapons.Cannon, TestWeapons.Cannon], [TestEnemies.At(new Vec2(300, 0), Math.PI)]);
        var hits = new List<ShotHit>();

        for (var step = 0; step < 300 && fight.Outcome is null; step++)
        {
            var aim = new WeaponInput(true, fight.Targets[0].Position);
            var next = fight.Step(ShipInput.None, aim, Ship, TestArenas.Open, Step);
            hits.AddRange(next.Hits);
            fight = next.Fight;
        }

        Assert.Equal(FightOutcome.Won, fight.Outcome);
        Assert.Contains(hits, hit => hit.Target == HitTarget.Target && hit.BrokeTarget);
    }

    [Fact]
    public void An_enemy_closes_in_and_its_burst_hits_a_still_ship()
    {
        var fight = Fight.Start(Ship, [TestWeapons.Cannon, TestWeapons.Cannon], [Enemy.Start(TestEnemies.Fighter, new Vec2(-450, 0))]);
        var shipHits = new List<ShipHit>();

        for (var step = 0; step < 150; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Ship, TestArenas.Open, Step);
            shipHits.AddRange(next.ShipHits);
            fight = next.Fight;
        }

        Assert.True(fight.Targets[0].Position.X > -450, $"{fight.Targets[0].Position}");
        Assert.Equal(2, shipHits.Count);
        Assert.Equal(Ship.HullPoints - 10, fight.Ship.Hull);
    }
}
