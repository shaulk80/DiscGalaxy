using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The arenas of game/data/arenas (decision 0067) with the game's fights and enemies: any fight can be flown in any of them.</summary>
public class ArenaDataTests
{
    private const string DebrisField = "debris-field";

    private const double Step = 1.0 / 60;

    private const double Seconds = 40;

    /// <summary>The longest an enemy may lie against a rock before it counts as caught on it.</summary>
    private const double MaxSecondsAtARock = 2;

    /// <summary>Nearer to a rock than this, in pixels, a hull lies against it.</summary>
    private const double Touch = 2;

    public static TheoryData<string> Arenas()
    {
        return [.. GameDataFiles.Arenas().Arenas.Select(arena => arena.Id)];
    }

    public static TheoryData<string> SingleEnemyFights()
    {
        return [.. GameDataFiles.Fights().Fights.Where(fight => fight.Group == FightGroup.SingleEnemy).Select(fight => fight.Id)];
    }

    /// <summary>The files' names decide the order, so a new one must not become the arena a session starts with.</summary>
    [Fact]
    public void A_session_starts_with_the_asteroid_field()
    {
        Assert.Equal("asteroid-field", GameDataFiles.Arena().Id);
    }

    /// <summary>The session screen shows what a fight brings without asking for the arena.</summary>
    [Theory]
    [MemberData(nameof(Arenas))]
    public void Every_fight_brings_the_same_in_every_arena(string arenaId)
    {
        var arena = GameDataFiles.Arena(arenaId);
        var enemies = GameDataFiles.Enemies();

        Assert.All(GameDataFiles.Fights().Fights, fight => Assert.Equal(Counts(fight, GameDataFiles.Arena()), Counts(fight, arena)));

        IEnumerable<(RosterShip Ship, string? Kind, int Count)> Counts(FightPlan fight, ArenaLayout where)
        {
            return fight.Roster(where, enemies).Select(line => (line.Ship, line.Kind?.Id, line.Count));
        }
    }

    [Theory]
    [MemberData(nameof(Arenas))]
    public void Drawn_fights_find_clear_starts_in_every_arena(string arenaId)
    {
        var arena = GameDataFiles.Arena(arenaId);
        var enemies = GameDataFiles.Enemies();
        var drawn = GameDataFiles.Fights().Fights.Where(fight => fight.HasRandomStarts);

        Assert.All(drawn, fight => Assert.All(Enumerable.Range(1, 300), seed => Assert.Null(fight.Targets(arena, enemies, seed).Error)));
    }

    /// <summary>The widest enemy, turned any way, fits between any two rocks and between a rock and the wall.</summary>
    [Fact]
    public void The_debris_leaves_room_for_the_widest_enemy()
    {
        var arena = GameDataFiles.Arena(DebrisField);
        var widest = 2 * GameDataFiles.Enemies().Enemies.Max(kind => kind.HullShape.Reach);

        Assert.All(arena.Asteroids, rock => Assert.True(arena.Radius - rock.Shape.Center.Length - rock.Radius > widest, $"{rock} is too near to the wall."));
        Assert.All(arena.Asteroids.Index(), entry => Assert.All(
            arena.Asteroids.Skip(entry.Index + 1),
            other => Assert.True(Gap(entry.Item, other) > widest, $"{entry.Item} and {other} are too near to each other.")));
    }

    /// <summary>The rocks keep no enemy from its attack, and none gets caught on them.</summary>
    [Theory]
    [MemberData(nameof(SingleEnemyFights))]
    public void Every_enemy_finds_its_way_through_the_debris(string fightId)
    {
        Assert.All(Enum.GetValues<Difficulty>(), difficulty => ExpectItHurtsAStillShip(fightId, difficulty));
    }

    private static void ExpectItHurtsAStillShip(string fightId, Difficulty difficulty)
    {
        var arena = GameDataFiles.Arena(DebrisField);
        var grown = arena with { Asteroids = [.. arena.Asteroids.Select(rock => rock with { Radius = rock.Radius + Touch })] };
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var plan = GameDataFiles.Fights().Find(fightId);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!);
        var atARock = new double[fight.Targets.Count];
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, arena, Step).Fight;
            foreach (var (index, enemy) in fight.Targets.Cast<Enemy>().Index())
            {
                atARock[index] = ArenaCollisions.IsClear(enemy.Motion, enemy.Kind.HullShape, grown) ? 0 : atARock[index] + Step;
                Assert.True(atARock[index] < MaxSecondsAtARock, $"{enemy.Kind.Id} at {difficulty} is caught on a rock at {enemy.Position}.");
            }
        }

        Assert.NotEmpty(fight.Damage.Entries);
    }

    private static double Gap(Asteroid one, Asteroid other)
    {
        return (one.Shape.Center - other.Shape.Center).Length - one.Radius - other.Radius;
    }
}
