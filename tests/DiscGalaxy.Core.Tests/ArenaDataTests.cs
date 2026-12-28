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

    /// <summary>Debris larger than this is a big wreck, a ship can hide behind it.</summary>
    private const double WreckRadius = 100;

    /// <summary>Pixels from a wreck's middle line to a ship close beside it.</summary>
    private const double BesideAWreck = 100;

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

    /// <summary>The widest enemy, turned any way, fits between any two pieces, whichever way a long one lies, and between a piece and the wall.</summary>
    [Fact]
    public void The_debris_leaves_room_for_the_widest_enemy()
    {
        var arena = GameDataFiles.Arena(DebrisField);
        var widest = 2 * GameDataFiles.Enemies().Enemies.Max(kind => kind.HullShape.Reach);

        Assert.All(arena.Detours, piece => Assert.True(arena.Radius - piece.Center.Length - piece.Radius > widest, $"{piece} is too near to the wall."));
        Assert.All(arena.Detours.Index(), entry => Assert.All(
            arena.Detours.Skip(entry.Index + 1),
            other => Assert.True(Gap(entry.Item, other) > widest, $"{entry.Item} and {other} are too near to each other.")));
    }

    /// <summary>The debris keeps no enemy from its attack, and none gets caught on it.</summary>
    [Theory]
    [MemberData(nameof(SingleEnemyFights))]
    public void Every_enemy_finds_its_way_through_the_debris(string fightId)
    {
        Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            var (fight, atARock) = FlownAtAStillShip(fightId, difficulty, Vec2.Zero);
            Assert.NotEmpty(fight.Damage.Entries);
            Assert.InRange(atARock, 0, MaxSecondsAtARock);
        });
    }

    /// <summary>
    /// A big wreck is cover, but no place where a ship is safe: every enemy finds its way around it, whichever side the ship
    /// is on. One may lie against a piece there, such as a gunship that has its place and fires from it.
    /// </summary>
    [Theory]
    [MemberData(nameof(SingleEnemyFights))]
    public void No_wreck_hides_a_ship_from_an_enemy(string fightId)
    {
        var wrecks = GameDataFiles.Arena(DebrisField).Pieces.Where(piece => piece.Around.Radius > WreckRadius).ToList();
        double[] sides = [-BesideAWreck, BesideAWreck];

        Assert.NotEmpty(wrecks);
        Assert.All(wrecks, wreck => Assert.All(sides, side =>
        {
            var spot = wreck.Position + new Vec2(0, side).Rotated(wreck.Heading);
            Assert.NotEmpty(FlownAtAStillShip(fightId, Difficulty.Normal, spot).Fight.Damage.Entries);
        }));
    }

    /// <summary>The fight in the debris field after a while, with a ship that does nothing at the spot, and the longest time an enemy lay against a rock without a break.</summary>
    private static (Fight Fight, double SecondsAtARock) FlownAtAStillShip(string fightId, Difficulty difficulty, Vec2 spot)
    {
        var arena = GameDataFiles.Arena(DebrisField);
        var grown = arena with
        {
            Pieces = [],
            Asteroids = [.. arena.Obstacles.Select(rock => new Asteroid(rock.Center.X, rock.Center.Y, rock.Radius + Touch))],
        };
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var plan = GameDataFiles.Fights().Find(fightId);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Position = spot } } };
        var atARock = new double[fight.Targets.Count];
        var longest = 0.0;
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, arena, Step).Fight;
            foreach (var (index, enemy) in fight.Targets.Cast<Enemy>().Index())
            {
                atARock[index] = ArenaCollisions.IsClear(enemy.Motion, enemy.Kind.HullShape, grown) ? 0 : atARock[index] + Step;
                longest = Math.Max(longest, atARock[index]);
            }
        }

        return (fight, longest);
    }

    private static double Gap(Circle one, Circle other)
    {
        return (one.Center - other.Center).Length - one.Radius - other.Radius;
    }
}
