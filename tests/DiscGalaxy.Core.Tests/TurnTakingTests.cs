using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How enemies of different kinds take turns in a mixed fight (decision 0076). The enemies here wait 1 s at most; one step
/// lasts 0.1 s. All have the ship within reach, so each would attack at once if it were alone.
/// </summary>
public class TurnTakingTests
{
    private const double Step = 0.1;

    private const double Wait = 1;

    /// <summary>The ship at rest, 200 px ahead of an enemy at the origin: in the gunship's range and cone, and within the raider's ship range.</summary>
    private static readonly ShipState Ship = new(new Vec2(200, 0), Vec2.Zero, 0);

    private static readonly GunState WindingUp = new(0.1, 0);

    private static readonly GunState Bursting = new(0, 0, ShotsLeft: 1, NextShot: 0.2);

    private static readonly GunState CoolingDown = new(0, 2);

    private static readonly Enemy Gunship = Waits(TestEnemies.GunshipAtOrigin());

    /// <summary>A raider whose hold is over, so its signal is due.</summary>
    private static readonly Enemy DueRaider = Waits(TestEnemies.RaiderAt(Vec2.Zero, 0, phase: TestEnemies.InRaidPhase("hold", 5)));

    private static Enemy Waits(Enemy enemy, double heldSeconds = 0)
    {
        return enemy with { Kind = enemy.Kind with { TurnWait = Wait }, Turn = new TurnState(false, heldSeconds > 0, heldSeconds) };
    }

    private static Enemy Fighter(GunState gun)
    {
        return TestEnemies.At(new Vec2(200, 300), 0) with { Gun = gun };
    }

    /// <summary>One step of flight and weapon of the enemy, among the others, which stay as they are.</summary>
    /// <param name="self">Its place in the order of the fight.</param>
    private static Enemy Stepped(Enemy enemy, int self, params Enemy[] others)
    {
        List<ITarget> targets = [.. others];
        targets.Insert(self, enemy);
        var around = new Surroundings(Ship, targets, self, TestArenas.Open, 0);
        return (Enemy)((Enemy)enemy.Moved(around, Step)).Aimed(Ship, Step).Target;
    }

    public static TheoryData<string, Enemy, bool> Others()
    {
        return new TheoryData<string, Enemy, bool>
        {
            { "warns", Fighter(WindingUp), false },
            { "fires its burst", Fighter(Bursting), false },
            { "cools down", Fighter(CoolingDown), true },
            { "broken", Fighter(WindingUp) with { Hull = 0 }, true },
            { "rushes", TestEnemies.RaiderAt(new Vec2(200, 300), 0, phase: TestEnemies.InRaidPhase("rush")), false },
            { "of its own kind", Gunship with { Gun = WindingUp }, true },
            { "lays mines", TestEnemies.MinelayerAt(new Vec2(200, 300), gun: WindingUp), true },
        };
    }

    [Theory]
    [MemberData(nameof(Others))]
    public void A_gun_waits_while_another_kind_attacks(string other, Enemy mate, bool windsUp)
    {
        Assert.True(windsUp == Stepped(Gunship, 0, mate).Gun.Signaling, other);
    }

    /// <summary>A raider warns without a gun, with a phase of its own; that waits too, and the raider holds its place meanwhile.</summary>
    [Fact]
    public void A_raider_holds_its_signal_back_and_gives_it_when_the_other_is_done()
    {
        var waiting = Stepped(DueRaider, 0, Fighter(WindingUp));

        Assert.NotNull(waiting.CurrentPhase.Hold);
        Assert.True(waiting.Turn.Waiting);
        Assert.NotNull(Stepped(waiting, 0, Fighter(CoolingDown)).CurrentPhase.Signal);
    }

    /// <summary>Against one that never stops warning it attacks after ten steps of 0.1 s; its next attack has a whole wait again.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void It_attacks_anyway_when_the_wait_is_used_up(bool hasGun)
    {
        var enemy = hasGun ? Gunship : DueRaider;
        var steps = 0;
        while (enemy.WindUpFraction <= 0 && enemy.CurrentPhase.Signal is null && steps < 100)
        {
            enemy = Stepped(enemy, 0, Fighter(WindingUp));
            steps++;
        }

        Assert.InRange(steps, 11, 12);
        Assert.Equal(0, Stepped(enemy, 0, Fighter(WindingUp)).Turn.HeldSeconds);
    }

    [Fact]
    public void A_signal_that_has_begun_goes_on()
    {
        var begun = Stepped(Gunship with { Gun = WindingUp }, 0, Fighter(WindingUp));

        Assert.True(begun.Gun.WindUp > WindingUp.WindUp);
        Assert.False(begun.Turn.Waiting);
    }

    /// <summary>Two that waited for the same attack do not start together: the longer wait goes first, and the first in the fight when they are equal.</summary>
    [Theory]
    [InlineData(0.5, 0.3, 1, true)]
    [InlineData(0.3, 0.5, 0, false)]
    [InlineData(0.3, 0.3, 0, true)]
    [InlineData(0.3, 0.3, 1, false)]
    public void Of_two_that_wait_one_goes_first(double ownHeld, double otherHeld, int self, bool windsUp)
    {
        var other = Waits(Fighter(default), otherHeld);

        Assert.Equal(windsUp, Stepped(Waits(TestEnemies.GunshipAtOrigin(), ownHeld), self, other).Gun.Signaling);
    }

    [Fact]
    public void Without_a_wait_it_attacks_at_any_time()
    {
        Assert.True(Stepped(TestEnemies.GunshipAtOrigin(), 0, Fighter(WindingUp)).Gun.Signaling);
    }

    /// <summary>The game's own levels: they take turns on Easy only; a pirate held back would lose its pass, and the minelayer lays all the time.</summary>
    [Fact]
    public void The_games_enemies_take_turns_on_easy_only()
    {
        string[] never = ["pirate", "choir-minelayer"];

        Assert.All(GameDataFiles.Enemies().Enemies, enemy =>
        {
            Assert.Equal(!never.Contains(enemy.Id), ScriptedFights.EnemyAt(enemy.Id, Difficulty.Easy).TurnWait > 0);
            Assert.Equal(0, ScriptedFights.EnemyAt(enemy.Id, Difficulty.Normal).TurnWait);
            Assert.Equal(0, ScriptedFights.EnemyAt(enemy.Id, Difficulty.Hard).TurnWait);
        });
    }

    /// <summary>In the game's fights two kinds warn at once for a much smaller part of the time on Easy than the same enemies would without the wait.</summary>
    [Theory]
    [InlineData("brakk-rustborn")]
    [InlineData("raider-menders")]
    [InlineData("siege-party")]
    public void Two_kinds_rarely_warn_at_once_on_easy(string fightId)
    {
        var enemies = GameDataFiles.Enemies().At(Difficulty.Easy).Value!;
        var without = new EnemyCatalog([.. enemies.Enemies.Select(enemy => enemy with { TurnWait = 0 })]);

        var now = SecondsOfTwoKindsAtOnce(fightId, enemies);
        var before = SecondsOfTwoKindsAtOnce(fightId, without);

        Assert.True(now < before / 2, $"{now:0.0} s, without the wait {before:0.0} s");
    }

    /// <summary>A fight of 60 s against a ship that flies in a circle and cannot be lost.</summary>
    private static double SecondsOfTwoKindsAtOnce(string fightId, EnemyCatalog enemies)
    {
        const double Seconds = 60;
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == fightId);
        var fight = Fight.Start(ship, [], plan.Targets(arena, enemies).Value!);
        var steps = 0;
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(ShipInput.None with { Thrust = 1, Turn = 0.4 }, WeaponInput.None, ship, arena, ScriptedFights.Step).Fight;
            steps += fight.Targets.OfType<Enemy>().Where(enemy => enemy.WindUpFraction > 0).Select(enemy => enemy.Kind.Id).Distinct().Count() > 1 ? 1 : 0;
        }

        return steps * ScriptedFights.Step;
    }
}
