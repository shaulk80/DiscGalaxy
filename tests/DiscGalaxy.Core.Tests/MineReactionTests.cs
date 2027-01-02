using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How enemies that avoid mines steer around the ship's armed ones, but not on the way of an attack (decision 0078). The mines
/// here are the test mine layer's: armed after 0.5 s, set off within 30 px of a hull.
/// </summary>
public class MineReactionTests
{
    private const double Step = 1.0 / 60;

    private const double Armed = 1;

    private const double Unarmed = 0.2;

    /// <summary>The ship at rest at the origin, nose east, so the fighter's flank point lies 400 px west of it.</summary>
    private static readonly ShipState Ship = new(Vec2.Zero, Vec2.Zero, 0);

    private static readonly EnemyKind Agile = TestEnemies.Agile with { AvoidsMines = true };

    private static readonly EnemyKind Raider = TestEnemies.Raider with { AvoidsMines = true };

    private static Mine MineAt(Vec2 position, double age)
    {
        return new Mine(position, age, 0, TestWeapons.MineLayer.Mine!);
    }

    /// <summary>A fighter 1000 px west of the ship on its way east to its flank point.</summary>
    private static Enemy Flanking(EnemyKind kind)
    {
        return TestEnemies.At(new Vec2(-1000, 0), 0, phase: TestEnemies.InPhase("flank", bearing: Math.PI)) with { Kind = kind };
    }

    /// <summary>A fighter 1000 px west of the ship in its run-in.</summary>
    private static Enemy RunningIn()
    {
        return TestEnemies.At(new Vec2(-1000, 0), 0, phase: TestEnemies.InPhase("run-in")) with { Kind = Agile };
    }

    /// <summary>A raider 1000 px west of the ship in its rush.</summary>
    private static Enemy Rushing()
    {
        return TestEnemies.RaiderAt(new Vec2(-1000, 0), 0, phase: TestEnemies.InRaidPhase("rush")) with { Kind = Raider };
    }

    /// <summary>Everywhere the enemy is during two seconds of flight, with mines that stay as they are.</summary>
    private static List<Enemy> Flown(Enemy enemy, params Mine[] mines)
    {
        var flown = new List<Enemy> { enemy };
        for (var step = 0; step < 120; step++)
        {
            var around = TestEnemies.Alone(flown[^1], Ship, TestArenas.Open) with { Mines = mines };
            flown.Add((Enemy)flown[^1].Moved(around, Step));
        }

        return flown;
    }

    /// <summary>A mine lies straight on the way to the flank point; whatever the fighter does, it goes on past it.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void An_enemy_that_avoids_mines_flies_round_an_armed_one(bool avoids, bool setsOff)
    {
        var mine = MineAt(new Vec2(-750, 0), Armed);

        var flown = Flown(Flanking(Agile with { AvoidsMines = avoids }), mine);

        Assert.Equal(setsOff, flown.Any(enemy => mine.IsTriggeredBy(enemy)));
        Assert.True(flown[^1].Position.X > -700, $"It came only to {flown[^1].Position.X:0}.");
    }

    /// <summary>A mine just laid is no reason to turn, so one laid close in front of an enemy still catches it.</summary>
    [Fact]
    public void A_mine_that_is_not_armed_yet_is_not_noticed()
    {
        Assert.Equal(Flown(Flanking(Agile)), Flown(Flanking(Agile), MineAt(new Vec2(-750, 0), Unarmed)));
    }

    public static TheoryData<string, Enemy> Attackers()
    {
        return new TheoryData<string, Enemy> { { "run-in", RunningIn() }, { "rush", Rushing() } };
    }

    /// <summary>The answer to an attack stays: an enemy on its way to strike flies into the mine as if it were not there.</summary>
    [Theory]
    [MemberData(nameof(Attackers))]
    public void In_an_attack_it_flies_straight_through_mines(string attack, Enemy enemy)
    {
        var mine = MineAt(new Vec2(-750, 0), Armed);

        var flown = Flown(enemy, mine);

        Assert.Equal(attack, flown[^1].CurrentPhase.Name);
        Assert.Equal(Flown(enemy), flown);
        Assert.Contains(flown, moved => mine.IsTriggeredBy(moved));
    }

    /// <summary>The swarm gathers 300 px behind the ship; a mine 10 px before the point moves it as far off the mine as the mine reaches, the hull is long and the phase keeps clear: 30 + 10 + 20 px.</summary>
    [Fact]
    public void A_goal_does_not_lie_on_an_armed_mine()
    {
        var fighter = TestEnemies.At(new Vec2(-500, 0), 0) with { Kind = Agile };
        var around = TestEnemies.Alone(fighter, Ship, TestArenas.Open) with { Mines = [MineAt(new Vec2(-290, 0), Armed)] };

        var point = TestEnemies.Regroup.GatheringPoint(fighter, around);

        Assert.Equal(-350, point.X, 6);
        Assert.Equal(0, point.Y, 6);
    }

    /// <summary>Mines lie on the whole ring of spots but for its southern quarter: the marksman lands there.</summary>
    [Fact]
    public void A_teleporting_enemy_marks_no_spot_on_an_armed_mine()
    {
        var marksman = TestEnemies.MarksmanAt(new Vec2(0, -300), phase: new PhaseState(0, 0.95));
        var mines = Enumerable.Range(0, 28).Select(index => MineAt(Vec2.FromAngle((Math.PI * 0.75) + (index * Math.PI * 1.5 / 27)) * 300, Armed)).ToArray();

        var spots = Enumerable.Range(0, 20).Select(second =>
        {
            var around = TestEnemies.Alone(marksman, Ship, TestArenas.Open) with { Mines = mines, Seconds = second };
            return ((Enemy)(marksman with { Kind = marksman.Kind with { AvoidsMines = true } }).Moved(around, 0.1)).Mark!.Value.Shape.Center;
        }).ToList();

        Assert.All(spots, spot => Assert.True(spot.Y > 0 && Math.Abs(spot.X) < 212, $"{spot}"));
    }

    /// <summary>The game's own levels: only on Hard do enemies see mines (M13 plan); the gunship never does, since its front shield stops them (owner's hand test).</summary>
    [Theory]
    [InlineData(Difficulty.Easy, false)]
    [InlineData(Difficulty.Normal, false)]
    [InlineData(Difficulty.Hard, true)]
    public void The_games_enemies_avoid_mines_on_hard_only(Difficulty difficulty, bool avoid)
    {
        Assert.All(GameDataFiles.Enemies().At(difficulty).Value!.Enemies, enemy => Assert.Equal(avoid && enemy.Id != "brakk-gunship", enemy.AvoidsMines));
    }

    /// <summary>Why the gunship need not avoid mines: on its way in on Hard, one dead ahead or to a side of its way takes nothing off its hull.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(-100)]
    public void The_gunships_front_shield_stops_a_mine_on_its_way(double aside)
    {
        var kind = ScriptedFights.EnemyAt("brakk-gunship", Difficulty.Hard);
        var laid = new Mine(new Vec2(-700, aside), 0, 0, GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "mine-layer").Mine!);
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var fight = Fight.Start(ship, [], [Enemy.Start(kind, new Vec2(-1100, 0))]) with { Mines = [laid] };
        var shielded = 0;
        while (fight.Mines.Count > 0 && fight.Seconds < 8)
        {
            var step = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step);
            fight = step.Fight;
            shielded += step.Hits.Count(hit => hit.Weapon == WeaponKind.Mine && hit.Target == HitTarget.Shield);
        }

        Assert.Equal(1, shielded);
        Assert.Equal(kind.HullPoints, fight.Targets[0].Hull);
    }

    /// <summary>
    /// In whole fights on Hard, with a ship that flies in a circle and lays mines all the time: the swarm, which also gathers
    /// and flanks, sets off far fewer than one that does not see them, but still some in its attacks.
    /// </summary>
    [Fact]
    public void On_hard_a_swarm_takes_less_from_mines_but_not_nothing()
    {
        var enemies = GameDataFiles.Enemies().At(Difficulty.Hard).Value!;
        var blind = new EnemyCatalog([.. enemies.Enemies.Select(enemy => enemy with { AvoidsMines = false })]);

        var now = MineHits(enemies);
        var before = MineHits(blind);

        Assert.InRange(now, 1, before * 2 / 3);
    }

    /// <summary>Hits of the ship's mines on a pirate swarm that cannot be broken, in 60 s.</summary>
    private static int MineHits(EnemyCatalog enemies)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == "pirate-swarm");
        var sturdy = plan.Targets(arena, enemies).Value!.Select(target => (ITarget)((Enemy)target with { Hull = 1e9 })).ToList();
        var fight = Fight.Start(ship, [GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "mine-layer")], sturdy);
        var hits = 0;
        while (fight.Seconds < 60)
        {
            var step = fight.Step(ShipInput.None with { Thrust = 1, Turn = 0.4 }, new WeaponInput(true, Vec2.Zero), ship, arena, Step);
            fight = step.Fight;
            hits += step.Hits.Count(hit => hit.Weapon == WeaponKind.Mine && hit.Target == HitTarget.Target);
        }

        return hits;
    }
}
