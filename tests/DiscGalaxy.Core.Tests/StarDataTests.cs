using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The star of game/data/arenas/star.json with the game's hulls, enemies and fights (decision 0072).</summary>
public class StarDataTests
{
    private const double Step = 1.0 / 60;

    /// <summary>The most one push into the heat may take of a big ship's hull (owner, docs/plan.md, M12).</summary>
    private const double MostOfABigHull = 1.0 / 3;

    /// <summary>The most of its hull an enemy may burn away in <see cref="Seconds"/> without a push: it may graze the rim.</summary>
    private const double MostOfItsOwn = 0.2;

    private const double Seconds = 30;

    /// <summary>An enemy that burns this soon after the ship came against it was pushed.</summary>
    private const double PushedSeconds = 1.5;

    /// <summary>Pixels from the middle of the widest group, five pirates, to its last ship; the arena gives the distance of the middle.</summary>
    private const double HalfARow = 200;

    /// <summary>Pixels between the hulls' farthest corners below which the ship may have pushed the enemy.</summary>
    private const double PushRoom = 5;

    private static readonly ArenaLayout Arena = GameDataFiles.Arena("star");

    /// <summary>The rocks would be in the way of the flights below.</summary>
    private static readonly ArenaLayout StarAlone = Arena with { Asteroids = [] };

    private static readonly Star Star = Arena.Star!;

    public static TheoryData<string> Hulls()
    {
        return [.. GameDataFiles.Hulls().Hulls.Select(hull => hull.Id)];
    }

    public static TheoryData<string> Fights()
    {
        return [.. GameDataFiles.Fights().Fights.Where(fight => !fight.Drones && !fight.HasRandomStarts).Select(fight => fight.Id)];
    }

    public static TheoryData<string> SingleEnemyFights()
    {
        return [.. GameDataFiles.Fights().Fights.Where(fight => fight.Group == FightGroup.SingleEnemy).Select(fight => fight.Id)];
    }

    public static TheoryData<string, string> BigShipsAndHulls()
    {
        return EnemyPlanetDataTests.BigShipsAndHulls();
    }

    /// <summary>The widest enemy, turned any way, fits between the heat and any rock.</summary>
    [Fact]
    public void The_heat_leaves_room_for_the_widest_enemy()
    {
        var widest = 2 * GameDataFiles.Enemies().Enemies.Max(kind => kind.HullShape.Reach);

        Assert.All(Arena.Asteroids, rock => Assert.True((rock.Shape.Center - Star.Shape.Center).Length - rock.Radius - Star.HotZone.Radius > widest, $"{rock} is too near to the heat."));
    }

    [Fact]
    public void A_ship_left_alone_at_the_start_stays_there()
    {
        var fight = Flown(GameDataFiles.Ship(), Arena.ShipStart, _ => ShipInput.None, 20);

        Assert.Equal(Arena.ShipStart, fight.Ship.Motion.Position);
        Assert.Empty(fight.Damage.Entries);
    }

    /// <summary>A ship that starts to climb at the surface gets out of the heat alive, on its engine alone.</summary>
    [Theory]
    [MemberData(nameof(Hulls))]
    public void Every_hull_climbs_out_of_the_heat(string hullId)
    {
        var hull = ScriptedFights.Hull(hullId);
        var start = Star.Shape.Center - new Vec2(0, Star.Radius + hull.HullShape.Reach + 1);

        var fight = Flown(hull, start, ship => Turned(ship, new Vec2(0, -1)) with { Thrust = 1 }, 5);

        Assert.Equal(0, Star.DamageAt(fight.Ship.Motion.Position));
        Assert.Null(fight.Outcome);
    }

    /// <summary>A quick pass through the middle of the heat costs a part of the hull; who stays there is lost within ten seconds.</summary>
    [Theory]
    [MemberData(nameof(Hulls))]
    public void A_pass_through_the_heat_costs_a_part_of_the_hull_and_staying_all_of_it(string hullId)
    {
        var hull = ScriptedFights.Hull(hullId);
        var height = Star.Radius + (Star.Heat.Reach / 2);

        var passed = Flown(hull, new Vec2(-1000, -height), _ => ShipInput.None with { Thrust = 1 }, 4, hull.MaxSpeed);
        var stayed = Flown(hull, new Vec2(0, -height), _ => ShipInput.None with { Brake = 1 }, 10);

        Assert.InRange(passed.Ship.Hull / hull.HullPoints, 0.5, 0.95);
        Assert.Equal(FightOutcome.Lost, stayed.Outcome);
        Assert.Equal(DamageSource.StarHeat, stayed.Damage.KillingBlow);
    }

    /// <summary>
    /// No enemy flies itself to death in the heat: not while the ship waits at the rim, just inside it or deep in it, flies round it near
    /// or in it, or circles before it. It may graze the rim now and then.
    /// </summary>
    [Theory]
    [MemberData(nameof(Fights))]
    public void No_enemy_burns_itself(string fightId)
    {
        var rim = Star.HotZone.Radius;
        double[] still = [rim + 60, rim - 60, rim - 200];
        double[] round = [rim + 60, rim - 60];

        Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            Assert.All(still, distance => AssertUnburned(fightId, difficulty, distance, _ => ShipInput.None with { Brake = 1 }));
            Assert.All(round, distance => AssertUnburned(fightId, difficulty, distance, ship => RoundTheStar(ship, distance)));
            AssertUnburned(fightId, difficulty, -Arena.ShipStart.X, _ => ShipInput.None with { Thrust = 1, Turn = 0.3 });
        });
    }

    /// <summary>A ship that waits just outside the heat, or just inside it, is in reach of every enemy.</summary>
    [Theory]
    [MemberData(nameof(SingleEnemyFights))]
    public void The_rim_of_the_heat_is_no_safe_place(string fightId)
    {
        double[] distances = [Star.HotZone.Radius + 60, Star.HotZone.Radius - 60];

        Assert.All(distances, distance => Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            var fight = Fly(fightId, difficulty, distance, _ => ShipInput.None with { Brake = 1 }, _ => { });
            Assert.Contains(fight.Damage.Entries, entry => entry.Source.Ship == RosterShip.Enemy);
        }));
    }

    /// <summary>The ship flies at full thrust, with its afterburner or its Ram at a big ship near the rim: one push costs it at most a third of its hull.</summary>
    [Theory]
    [MemberData(nameof(BigShipsAndHulls))]
    public void One_push_into_the_heat_does_not_break_a_big_ship(string enemyId, string hullId)
    {
        double[] distances = [5, 40, 100, 200];
        double[] headings = [Math.PI, 0];
        ShipInput[] pushes = [ShipInput.None with { Thrust = 1 }, ShipInput.None with { Thrust = 1, Afterburner = true }, ShipInput.None with { Thrust = 1, Signature = true }];

        Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            var kind = ScriptedFights.EnemyAt(enemyId, difficulty);
            Assert.All(distances, distance => Assert.All(headings, heading => Assert.All(pushes, push =>
                Assert.InRange(LostToAPush(kind, ScriptedFights.Hull(hullId), distance, heading, push), 0, kind.HullPoints * MostOfABigHull))));
        });
    }

    /// <summary>The same push takes much of a light ship's hull, so the heat is worth using.</summary>
    [Fact]
    public void A_push_into_the_heat_hurts_a_light_ship()
    {
        var kind = GameDataFiles.Enemy("pirate-rocket-boat");

        var lost = LostToAPush(kind, GameDataFiles.Ship(), 40, Math.PI, ShipInput.None with { Thrust = 1, Afterburner = true });

        Assert.InRange(lost / kind.HullPoints, 0.2, 1.2);
    }

    /// <summary>The marksman never lands in the heat, wherever the ship is near it.</summary>
    [Fact]
    public void The_marksman_teleports_clear_of_the_heat()
    {
        var kind = GameDataFiles.Enemy("skarn-marksman");
        var marks = new List<Vec2>();
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            Fly("skarn-marksman", difficulty, Star.HotZone.Radius + 60, _ => ShipInput.None with { Brake = 1 }, step => marks.AddRange(step.Fight.Targets.OfType<Enemy>().Select(enemy => enemy.Mark?.Shape.Center).OfType<Vec2>()));
        }

        Assert.NotEmpty(marks);
        Assert.All(marks.Distinct(), mark => Assert.True((mark - Star.Shape.Center).Length >= Star.HotZone.Radius + kind.HullShape.Reach, $"{mark} is too near to the heat."));
    }

    /// <summary>Fixed fights are drawn around the ship here: within the arena's distances, clear of the heat, noses at the ship, and another way with another seed.</summary>
    [Theory]
    [MemberData(nameof(Fights))]
    public void A_fixed_fight_is_drawn_around_the_ship(string fightId)
    {
        var plan = GameDataFiles.Fights().Find(fightId);

        Assert.True(plan.NeedsSeed(Arena));
        Assert.False(plan.NeedsSeed(GameDataFiles.Arena()));
        Assert.NotEqual(Drawn(plan, 1).Select(enemy => enemy.Position), Drawn(plan, 2).Select(enemy => enemy.Position));
        Assert.Equal(Drawn(plan, 1).Select(enemy => enemy.Position), Drawn(plan, 1).Select(enemy => enemy.Position));
        Assert.All(Enumerable.Range(1, 100).SelectMany(seed => Drawn(plan, seed)), enemy =>
        {
            var toShip = Arena.ShipStart - enemy.Position;
            Assert.InRange(toShip.Length, Arena.Start!.Nearest - HalfARow, Arena.Start.Farthest + HalfARow);
            Assert.Equal(0, Star.DamageAt(enemy.Position));
            Assert.Equal(0, Math.IEEERemainder(toShip.Angle - enemy.Motion.Heading, Math.Tau), precision: 6);
        });
    }

    private static List<Enemy> Drawn(FightPlan plan, int seed)
    {
        var targets = plan.Targets(Arena, GameDataFiles.Enemies(), seed);
        Assert.True(targets.IsSuccess, targets.Error);
        return [.. targets.Value!.Cast<Enemy>()];
    }

    private static void AssertUnburned(string fightId, Difficulty difficulty, double distance, Func<ShipState, ShipInput> input)
    {
        var pushedAt = new Dictionary<int, double>();
        var burned = new Dictionary<int, double>();
        var shipReach = GameDataFiles.Ship().HullShape.Reach + PushRoom;
        Fly(fightId, difficulty, distance, input, step =>
        {
            var fight = step.Fight;
            foreach (var (index, _) in fight.Targets.Index().Where(entry => (entry.Item.Position - fight.Ship.Motion.Position).Length < shipReach + entry.Item.Shape.Radius))
            {
                pushedAt[index] = fight.Seconds;
            }

            foreach (var burn in step.Burns.Where(burn => fight.Seconds - pushedAt.GetValueOrDefault(burn.TargetIndex, double.NegativeInfinity) > PushedSeconds))
            {
                burned[burn.TargetIndex] = burned.GetValueOrDefault(burn.TargetIndex) + (burn.Damage / fight.Targets[burn.TargetIndex].FullHull);
            }
        });
        Assert.All(burned, entry => Assert.InRange(entry.Value, 0, MostOfItsOwn));
    }

    /// <summary>Flies the fight with a ship that starts west of the star, that far from its middle, cannot be lost and does not shoot.</summary>
    private static Fight Fly(string fightId, Difficulty difficulty, double distance, Func<ShipState, ShipInput> input, Action<FightStep> watch)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var targets = GameDataFiles.Fights().Find(fightId).Targets(Arena, GameDataFiles.Enemies().At(difficulty).Value!, seed: 1).Value!;
        var fight = Fight.Start(ship, [], targets);
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(Star.Shape.Center - new Vec2(distance, 0), Vec2.Zero, -Math.PI / 2) } };
        while (fight.Seconds < Seconds && fight.Outcome is null)
        {
            var step = fight.Step(input(fight.Ship.Motion), WeaponInput.None, ship, Arena, Step);
            fight = step.Fight;
            watch(step);
        }

        return fight;
    }

    /// <summary>The ship alone with the star, from the start with that speed to the right, until the time is up or it is lost.</summary>
    private static Fight Flown(ShipParameters hull, Vec2 start, Func<ShipState, ShipInput> input, double seconds, double speed = 0)
    {
        var fight = Fight.Start(hull, [], [], shipStart: start);
        fight = fight with { Ship = fight.Ship with { Motion = fight.Ship.Motion with { Velocity = new Vec2(speed, 0) } } };
        while (fight.Seconds < seconds && fight.Outcome is null)
        {
            fight = fight.Step(input(fight.Ship.Motion), WeaponInput.None, hull, StarAlone, Step).Fight;
        }

        return fight;
    }

    /// <summary>Hull points the heat takes of the enemy that rests that far off its rim as the ship comes at it from 330 px farther out.</summary>
    private static double LostToAPush(EnemyKind kind, ShipParameters hull, double distance, double heading, ShipInput push)
    {
        var inward = new Vec2(1, 0);
        var spot = Star.Shape.Center - (inward * (Star.HotZone.Radius + distance));
        var fight = Fight.Start(hull, [], [new Enemy(kind, new ShipState(spot, Vec2.Zero, heading), kind.HullPoints)]);
        var speed = push.Afterburner ? hull.Afterburner.MaxSpeed : hull.MaxSpeed;
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(spot - (inward * 330), inward * speed, inward.Angle) } };
        var lost = 0.0;
        while (fight.Seconds < 8 && fight.Outcome is null)
        {
            var step = fight.Step(fight.Seconds < 1.5 ? push : ShipInput.None with { Brake = 1 }, new WeaponInput(false, spot), hull, StarAlone, Step);
            fight = step.Fight;
            lost += step.Burns.Where(burn => !burn.Shielded).Sum(burn => burn.Damage);
        }

        return lost;
    }

    /// <summary>Full thrust clockwise round the star, back to the distance from its middle when it is off it.</summary>
    private static ShipInput RoundTheStar(ShipState ship, double distance)
    {
        var fromCenter = ship.Position - Star.Shape.Center;
        var up = fromCenter * (1 / fromCenter.Length);
        var climb = Math.Clamp(((distance - fromCenter.Length) / 150) + 0.3, -1, 1);
        return Turned(ship, up.Rotated(Math.PI / 2) + (up * climb)) with { Thrust = 1 };
    }

    private static ShipInput Turned(ShipState ship, Vec2 way)
    {
        var gap = Math.IEEERemainder(way.Angle - ship.Heading, Math.Tau);
        return ShipInput.None with { Turn = Math.Clamp(gap * 6, -1, 1) };
    }
}
