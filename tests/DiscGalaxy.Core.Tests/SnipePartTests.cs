using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The aimed shot of the <see cref="TestEnemies.Marksman"/> (decision 0060): when it winds up, where its line lies, and what gets the ship out of it.</summary>
public class SnipePartTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    private static readonly PhaseState Sniping = new(1, 0);

    /// <summary>The enemy after one step: its flight, then its gun.</summary>
    private static Enemy Stepped(Enemy enemy, ShipState ship, ArenaLayout? arena = null)
    {
        return (Enemy)enemy.Moved(TestEnemies.Alone(enemy, ship, arena ?? TestArenas.Open), Step).Aimed(ship, Step).Target;
    }

    /// <summary>Its gun reaches 500 px, its cone is 0.1 rad; the asteroid of radius 50 lies at (300, 0).</summary>
    [Theory]
    [InlineData(-400, 0, false, true)]
    [InlineData(-520, 0, false, false)]
    [InlineData(-400, 0.5, false, false)]
    [InlineData(-400, 0, true, false)]
    [InlineData(400, Math.PI, false, false)]
    public void It_winds_up_once_with_the_ship_in_range_ahead_and_no_asteroid_between(double x, double heading, bool fired, bool windsUp)
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(x, 0), heading, Sniping with { Fired = fired });

        Assert.Equal(windsUp, Stepped(enemy, StillShip, TestArenas.OneAsteroid).Gun.Signaling);
    }

    [Theory]
    [InlineData(1.9, "snipe")]
    [InlineData(2.0, "teleport")]
    public void Without_a_shot_it_gives_up_in_time(double seconds, string phase)
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(400, 0), Math.PI, Sniping with { Seconds = seconds });

        Assert.Equal(phase, Stepped(enemy, StillShip, TestArenas.OneAsteroid).CurrentPhase.Name);
    }

    /// <summary>A wind-up that has begun goes on when the ship takes cover, so its shot is spent on the asteroid.</summary>
    [Fact]
    public void Cover_does_not_stop_a_wind_up()
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(400, 0), Math.PI, Sniping, new GunState(0.3, 0));

        Assert.True(Stepped(enemy, StillShip, TestArenas.OneAsteroid).Gun.WindUp > 0.3);
    }

    /// <summary>It turns after the ship until 0.2 s before the shot; its wind-up takes 0.5 s.</summary>
    [Theory]
    [InlineData(0.2, true)]
    [InlineData(0.35, false)]
    public void Its_line_stands_still_before_the_shot(double windUp, bool turns)
    {
        var enemy = TestEnemies.MarksmanAt(new Vec2(-300, 0), 0.5, Sniping, new GunState(windUp, 0));

        var input = enemy.CurrentPhase.Part!.Steer(enemy, TestEnemies.Alone(enemy, StillShip, TestArenas.Open), Step);

        Assert.Equal(turns, input.Turn != 0);
    }

    /// <summary>A ship that flies across at 100 px/s and never changes that is hit; one that stops as the line stands still, or turns back, is not.</summary>
    [Theory]
    [InlineData(100, true)]
    [InlineData(0, false)]
    [InlineData(-100, false)]
    public void The_shot_meets_a_ship_that_flies_straight_on(double speedOnceSteady, bool hits)
    {
        var ship = new ShipState(Vec2.Zero, new Vec2(0, 100), 0);
        var enemy = TestEnemies.MarksmanAt(new Vec2(-250, 0), phase: Sniping);
        Round? round = null;
        var nearest = double.MaxValue;
        for (var step = 0; step < 150; step++)
        {
            var isSteady = round is not null || enemy.Gun.WindUp >= 0.3;
            ship = ship with { Velocity = new Vec2(0, isSteady ? speedOnceSteady : 100) };
            ship = ship with { Position = ship.Position + (ship.Velocity * Step) };
            round = round is { } flying ? flying with { Position = flying.Position + (flying.Velocity * Step) } : null;
            var shot = enemy.Moved(TestEnemies.Alone(enemy, ship, TestArenas.Open), Step).Aimed(ship, Step);
            enemy = (Enemy)shot.Target;
            round ??= shot.Round;
            nearest = round is { } fired ? Math.Min(nearest, (fired.Position - ship.Position).Length) : nearest;
        }

        Assert.NotNull(round);
        Assert.True(hits == nearest < 10, $"The round came within {nearest:0} px of the ship.");
    }

    /// <summary>Recharge, mark, jump, one shot, and again: as many shots as jumps.</summary>
    [Fact]
    public void It_jumps_fires_once_and_starts_over()
    {
        var ship = TestShipParameters.Default with { HullPoints = 10_000 };
        var fight = Fight.Start(ship, [TestWeapons.Cannon], [TestEnemies.MarksmanAt(new Vec2(300, 0))]);
        var jumps = 0;
        var shots = 0;
        var hits = 0;
        while (fight.Seconds < 30)
        {
            var step = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step);
            fight = step.Fight;
            jumps += step.Cues.Count(cue => cue.Kind == CueKind.TeleportIn);
            shots += step.Fired.Count;
            hits += step.ShipHits.Count;
        }

        Assert.InRange(jumps, 10, 16);
        Assert.InRange(jumps - shots, 0, 1);
        Assert.InRange(shots - hits, 0, 1);
    }
}
