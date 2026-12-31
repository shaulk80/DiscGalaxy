using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The arenas of game/data/arenas (decision 0067) with the game's fights and enemies: any fight can be flown in any of them.</summary>
public class ArenaDataTests
{
    private const string DebrisField = "debris-field";

    private const string PlanetArena = "planet";

    private const double Step = 1.0 / 60;

    private const double Seconds = 40;

    /// <summary>The longest an enemy may lie against a rock before it counts as caught on it.</summary>
    private const double MaxSecondsAtARock = 2;

    /// <summary>Nearer to a rock than this, in pixels, a hull lies against it.</summary>
    private const double Touch = 2;

    /// <summary>An enemy that gets this far, in pixels, while it touches a rock is not caught: it slides along it or pushes a heavy piece away.</summary>
    private const double GetsAlong = 30;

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

    /// <summary>Loose debris moves only when something bumps it, so none may lie on fixed debris, the ship or another piece at the start; nor on a drone's lane, a pickup or the portal.</summary>
    [Fact]
    public void Loose_debris_starts_clear_of_everything()
    {
        var arena = GameDataFiles.Arena(DebrisField);
        var pieces = arena.LoosePieces.Select(CirclesOf).ToList();
        var spots = arena.Pickups!.Spots.Select(spot => new Circle(new Vec2(spot.X, spot.Y), arena.Pickups.Radius))
            .Append(new Circle(new Vec2(arena.Portal!.X, arena.Portal.Y), arena.Portal.Radius))
            .Append(new Circle(Vec2.Zero, GameDataFiles.Hulls().Hulls.Max(hull => hull.HullShape.Reach)));
        List<Circle> still = [.. arena.Fixed, .. spots];

        Assert.NotEmpty(pieces);
        Assert.All(pieces.Index(), entry => Assert.All(entry.Item, circle => Assert.All(
            still.Concat(pieces.Skip(entry.Index + 1).SelectMany(other => other)),
            other => Assert.True(Gap(circle, other) > 0, $"{circle} lies on {other}."))));
        Assert.All(pieces.SelectMany(circles => circles), circle => Assert.All(arena.Drones, drone => Assert.True((drone.Lane.NearestPoint(circle.Center) - circle.Center).Length > drone.Radius + circle.Radius, $"{circle} lies on the lane of {drone}.")));
    }

    /// <summary>
    /// A ship that thrusts against the last circle of a long heavy piece, from rest, swings it round within two seconds
    /// (it hardly did in the hand test of 2026-12-30); against its middle one it pushes it straight ahead.
    /// </summary>
    [Theory]
    [InlineData("debris-shard", 5, 30, 180)]
    [InlineData("debris-container", 2, 30, 180)]
    [InlineData("debris-tank", 2, 30, 180)]
    [InlineData("debris-container", 1, 0, 1)]
    [InlineData("debris-tank", 1, 0, 1)]
    public void Thrust_turns_a_long_heavy_piece_by_where_it_is_pushed(string kindId, int circle, double leastDegrees, double mostDegrees)
    {
        var ship = GameDataFiles.Ship();
        var field = GameDataFiles.Arena(DebrisField);
        var piece = field.LoosePieces.First(loose => loose.IsLong && loose.Kind.Id == kindId) with { Position = Vec2.Zero, Heading = Math.PI / 2 };
        var pushed = piece.CircleAt(circle);
        var fight = Fight.Start(ship, [], [], loose: [piece]);
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(pushed.Center - new Vec2(pushed.Radius + ship.HullShape.Reach + 1, 0), Vec2.Zero, 0) } };
        for (var step = 0; step < 120; step++)
        {
            fight = fight.Step(ShipInput.None with { Thrust = 1 }, WeaponInput.None, ship, field with { Asteroids = [], Pieces = [] }, Step).Fight;
        }

        Assert.InRange((piece.Heading - fight.Loose[0].Heading) * 180 / Math.PI, leastDegrees, mostDegrees);
        Assert.True(fight.Loose[0].Position.X > 0);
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

    /// <summary>
    /// The planet is no place where a ship is safe either: left alone on any side of it, where it falls onto the surface, every
    /// enemy finds it, and none gets caught on the planet, whose pull presses it down.
    /// </summary>
    [Theory]
    [MemberData(nameof(SingleEnemyFights))]
    public void The_planet_hides_no_ship_and_catches_no_enemy(string fightId)
    {
        var planet = GameDataFiles.Arena(PlanetArena).Planet!;
        var sides = Enumerable.Range(0, 4).Select(quarter => planet.Shape.Center + (Vec2.FromAngle(quarter * Math.PI / 2) * (planet.Radius + BesideAWreck)));

        Assert.All(sides, side => Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            var (fight, atARock) = FlownAtAStillShip(fightId, difficulty, side, PlanetArena);
            Assert.Contains(fight.Damage.Entries, entry => entry.Source.Ship == RosterShip.Enemy);
            Assert.InRange(atARock, 0, MaxSecondsAtARock);
        }));
    }

    /// <summary>The fight in the arena after a while, with a ship that does nothing at the spot, and the longest time an enemy lay against a rock without a break and without getting along.</summary>
    private static (Fight Fight, double SecondsAtARock) FlownAtAStillShip(string fightId, Difficulty difficulty, Vec2 spot, string arenaId = DebrisField)
    {
        var arena = GameDataFiles.Arena(arenaId);
        var ship = GameDataFiles.Ship() with { HullPoints = 10_000 };
        var plan = GameDataFiles.Fights().Find(fightId);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!, loose: arena.LoosePieces);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Position = spot } } };
        var atARock = new double[fight.Targets.Count];
        var since = fight.Targets.Select(target => target.Position).ToArray();
        var longest = 0.0;
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, arena, Step).Fight;
            var grown = Grown(arena with { Adrift = fight.Loose });
            foreach (var (index, enemy) in fight.Targets.Cast<Enemy>().Index())
            {
                var isFree = ArenaCollisions.IsClear(enemy.Motion, enemy.Kind.HullShape, grown) || (enemy.Position - since[index]).Length > GetsAlong;
                atARock[index] = isFree ? 0 : atARock[index] + Step;
                since[index] = isFree ? enemy.Position : since[index];
                longest = Math.Max(longest, atARock[index]);
            }
        }

        return (fight, longest);
    }

    private static List<Circle> CirclesOf(LoosePiece piece)
    {
        return [.. Enumerable.Range(0, piece.CircleCount).Select(piece.CircleAt)];
    }

    /// <summary>The arena with every obstacle a little larger, so a hull that lies against one overlaps it.</summary>
    private static ArenaLayout Grown(ArenaLayout arena)
    {
        return arena with
        {
            Pieces = [],
            Adrift = [],
            Asteroids = [.. arena.Obstacles.Select(rock => new Asteroid(rock.Center.X, rock.Center.Y, rock.Radius + Touch))],
        };
    }

    private static double Gap(Circle one, Circle other)
    {
        return (one.Center - other.Center).Length - one.Radius - other.Radius;
    }
}
