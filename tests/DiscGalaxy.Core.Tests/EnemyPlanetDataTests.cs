using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's enemies in the arena with the planet of game/data/arenas/planet.json (decision 0071).</summary>
public class EnemyPlanetDataTests
{
    private const double Step = 1.0 / 60;

    private const double Seconds = 30;

    /// <summary>An enemy that crashes this soon after the ship came against it was pushed.</summary>
    private const double PushedSeconds = 0.5;

    /// <summary>Pixels between the hulls' farthest corners below which the ship may have pushed the enemy.</summary>
    private const double PushRoom = 5;

    /// <summary>The most one push into the planet may take of a big ship's hull (owner, docs/plan.md, M12).</summary>
    private const double MostOfABigHull = 1.0 / 3;

    private static readonly ArenaLayout Arena = GameDataFiles.Arena("planet");

    private static readonly Planet Planet = Arena.Planet!;

    public static TheoryData<string> Fights()
    {
        return [.. GameDataFiles.Fights().Fights.Where(fight => !fight.Drones && !fight.HasRandomStarts).Select(fight => fight.Id)];
    }

    public static TheoryData<string, string> BigShipsAndHulls()
    {
        var data = new TheoryData<string, string>();
        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            data.Add("brakk-gunship", hull.Id);
            data.Add("brakk-mortar", hull.Id);
        }

        return data;
    }

    /// <summary>In every arena, the pull it feels is at most half its engine, so it can always climb out, and less than its brake.</summary>
    [Fact]
    public void Every_enemy_can_climb_off_every_planet_and_star()
    {
        var hazards = GameDataFiles.Arenas().Arenas.Select(arena => arena.Hazard).OfType<Hazard>().ToList();

        Assert.Equal(2, hazards.Count);
        Assert.All(hazards, hazard => Assert.All(Enum.GetValues<Difficulty>(), difficulty => Assert.All(GameDataFiles.Enemies().At(difficulty).Value!.Enemies, kind =>
        {
            var pull = hazard.Gravity.Surface * kind.GravityShare;
            Assert.InRange(pull, 1, kind.Flight.Acceleration / 2);
            Assert.True(pull < kind.Flight.BrakeDeceleration, $"{kind.Id} cannot brake against the pull.");
        })));
    }

    /// <summary>
    /// No enemy is hurt by the planet unless the ship pushed it there: not while the ship stays above it, flies round it low or
    /// high, or circles between it and the start, with and without missiles that make a swarm scatter.
    /// </summary>
    [Theory]
    [MemberData(nameof(Fights))]
    public void No_enemy_flies_itself_into_the_planet(string fightId)
    {
        double[] heights = [90, 350];

        Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            Assert.All(heights, height => Assert.Equal(0, CrashesOfItsOwn(fightId, difficulty, height, fight => RoundThePlanet(fight.Ship.Motion, height))));
            Assert.Equal(0, CrashesOfItsOwn(fightId, difficulty, 200, _ => ShipInput.None with { Brake = 1 }));
            Assert.Equal(0, CrashesOfItsOwn(fightId, difficulty, 800, _ => ShipInput.None with { Thrust = 1, Turn = 0.3 }));
        });
    }

    /// <summary>The marksman never lands on the planet, wherever the ship is near it.</summary>
    [Fact]
    public void The_marksman_teleports_clear_of_the_planet()
    {
        var kind = GameDataFiles.Enemy("skarn-marksman");
        var room = Planet.Radius + kind.HullShape.Reach + kind.Phases.Select(phase => phase.Teleport).OfType<TeleportPart>().First().Clearance;
        var marks = new List<Vec2>();
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            Fly("skarn-marksman", difficulty, 100, _ => ShipInput.None with { Brake = 1 }, step => marks.AddRange(step.Fight.Targets.OfType<Enemy>().Select(enemy => enemy.Mark?.Shape.Center).OfType<Vec2>()));
        }

        Assert.NotEmpty(marks);
        Assert.All(marks.Distinct(), mark => Assert.True((mark - Planet.Shape.Center).Length >= room - 1e-6, $"{mark} is too near to the planet."));
    }

    /// <summary>
    /// The ship flies at full thrust, with its afterburner or its Ram at a big ship that stands above the planet, at many heights and
    /// with its nose either way: one push costs it at most a third of its hull.
    /// </summary>
    [Theory]
    [MemberData(nameof(BigShipsAndHulls))]
    public void One_push_into_the_planet_does_not_break_a_big_ship(string enemyId, string hullId)
    {
        double[] heights = [10, 40, 80, 160, 300];
        double[] headings = [-Math.PI / 2, Math.PI / 2];
        ShipInput[] pushes = [ShipInput.None with { Thrust = 1 }, ShipInput.None with { Thrust = 1, Afterburner = true }, ShipInput.None with { Thrust = 1, Signature = true }];

        Assert.All(Enum.GetValues<Difficulty>(), difficulty =>
        {
            var kind = ScriptedFights.EnemyAt(enemyId, difficulty);
            Assert.All(heights, height => Assert.All(headings, heading => Assert.All(pushes, push =>
                Assert.InRange(LostToAPush(kind, ScriptedFights.Hull(hullId), height, heading, push), 0, kind.HullPoints * MostOfABigHull))));
        });
    }

    /// <summary>The same push does hurt a light ship, so the planet is worth using against it.</summary>
    [Fact]
    public void A_push_into_the_planet_hurts_a_light_ship()
    {
        var kind = GameDataFiles.Enemy("pirate-rocket-boat");

        var lost = LostToAPush(kind, GameDataFiles.Ship(), 120, -Math.PI / 2, ShipInput.None with { Thrust = 1, Afterburner = true });

        Assert.InRange(lost / kind.HullPoints, 0.1, 0.6);
    }

    /// <summary>Hull points the planet takes of the enemy that rests that far above it as the ship comes down on it from 330 px higher.</summary>
    private static double LostToAPush(EnemyKind kind, ShipParameters hull, double height, double heading, ShipInput push)
    {
        var ship = hull with { HullPoints = 1e9 };
        var down = new Vec2(0, 1);
        var spot = Planet.Shape.Center - (down * (Planet.Radius + kind.HullShape.Reach + height));
        var fight = Fight.Start(ship, [], [new Enemy(kind, new ShipState(spot, Vec2.Zero, heading), kind.HullPoints)]);
        var speed = push.Afterburner ? ship.Afterburner.MaxSpeed : ship.MaxSpeed;
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(spot - (down * 330), down * speed, down.Angle) } };
        var lost = 0.0;
        while (fight.Seconds < 3 && fight.Outcome is null)
        {
            var step = fight.Step(push, new WeaponInput(false, spot), ship, Arena with { Asteroids = [] }, Step);
            fight = step.Fight;
            lost += step.Crashes.Where(crash => !crash.Shielded).Sum(crash => crash.Damage);
        }

        return lost;
    }

    /// <summary>The enemies' impacts on the planet in the fight that no push of the ship explains.</summary>
    private static int CrashesOfItsOwn(string fightId, Difficulty difficulty, double height, Func<Fight, ShipInput> input)
    {
        var crashes = 0;
        var pushedAt = new Dictionary<int, double>();
        Fly(fightId, difficulty, height, input, step =>
        {
            var ship = step.Fight.Ship.Motion.Position;
            var reach = GameDataFiles.Ship().HullShape.Reach + PushRoom;
            foreach (var (index, enemy) in step.Fight.Targets.Index().Where(entry => (entry.Item.Position - ship).Length < reach + entry.Item.Shape.Radius))
            {
                pushedAt[index] = step.Fight.Seconds;
            }

            crashes += step.Crashes.Count(crash => step.Fight.Seconds - pushedAt.GetValueOrDefault(crash.TargetIndex, double.NegativeInfinity) > PushedSeconds);
        });
        return crashes;
    }

    /// <summary>Flies the fight with a ship that starts west of the planet, at that height, cannot be lost and fires its missiles, which are too weak to break anything.</summary>
    private static void Fly(string fightId, Difficulty difficulty, double height, Func<Fight, ShipInput> input, Action<FightStep> watch)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var missile = GameDataFiles.Weapons().Weapons.First(weapon => weapon.Missile is not null);
        var harmless = missile with { Missile = missile.Missile! with { Damage = 1e-6 } };
        var targets = GameDataFiles.Fights().Find(fightId).Targets(Arena, GameDataFiles.Enemies().At(difficulty).Value!).Value!;
        var fight = Fight.Start(ship, [harmless], targets);
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(Planet.Shape.Center - new Vec2(Planet.Radius + height, 0), Vec2.Zero, -Math.PI / 2) } };
        while (fight.Seconds < Seconds && fight.Outcome is null)
        {
            var step = fight.Step(input(fight), new WeaponInput(true, fight.Targets[0].Position), ship, Arena, Step);
            fight = step.Fight;
            watch(step);
        }
    }

    /// <summary>Full thrust clockwise round the planet, back to the height when it is off it.</summary>
    private static ShipInput RoundThePlanet(ShipState ship, double height)
    {
        var fromCenter = ship.Position - Planet.Shape.Center;
        var up = fromCenter * (1 / fromCenter.Length);
        var climb = Math.Clamp(((Planet.Radius + height - fromCenter.Length) / 150) + 0.3, -1, 1);
        var way = up.Rotated(Math.PI / 2) + (up * climb);
        var gap = Math.IEEERemainder(way.Angle - ship.Heading, Math.Tau);
        return ShipInput.None with { Turn = Math.Clamp(gap * 6, -1, 1), Thrust = Math.Abs(gap) < 1.2 ? 1 : 0 };
    }
}
