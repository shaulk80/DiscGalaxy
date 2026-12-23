using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's Choir minelayer against the game's hulls, with the values of game/data (decision 0056).</summary>
public class MinelayerTests
{
    private const double Step = 1.0 / 60;

    private const string Id = "choir-minelayer";

    public static TheoryData<string, Difficulty> HullsAndLevels()
    {
        var data = new TheoryData<string, Difficulty>();
        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                data.Add(hull.Id, difficulty);
            }
        }

        return data;
    }

    private static ShipParameters Hull(string id)
    {
        return GameDataFiles.Hulls().Hulls.Single(hull => hull.Id == id);
    }

    private static EnemyKind LayerAt(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find(Id)!;
    }

    /// <summary>The layer's own fight for some seconds, with the ship firing its autocannon where the pilot aims it; null holds its fire.</summary>
    private static Fight Flown(ShipParameters ship, Difficulty difficulty, double seconds, Func<Fight, ShipInput> input, Func<Fight, Vec2?> aim)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == Id);
        var gun = GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "autocannon");
        var targets = plan.Targets(GameDataFiles.Arena(), GameDataFiles.Enemies().At(difficulty).Value!).Value!;
        var fight = Fight.Start(ship, [gun], targets);
        for (var time = 0.0; time < seconds && fight.Outcome is null; time += Step)
        {
            var at = aim(fight);
            fight = fight.Step(input(fight), new WeaponInput(at is not null, at ?? Vec2.Zero), ship, GameDataFiles.Arena(), Step).Fight;
        }

        return fight;
    }

    private static HostileMine? Nearest(Fight fight)
    {
        return fight.HostileMines.Count == 0 ? null : fight.HostileMines.MinBy(mine => (mine.Position - fight.Ship.Motion.Position).Length);
    }

    /// <summary>Staying still is no answer: within 30 s the mines that creep in take the whole hull, at every level, of every hull.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void Its_mines_break_a_still_ship(string hullId, Difficulty difficulty)
    {
        var fight = Flown(Hull(hullId), difficulty, 30, _ => ShipInput.None, _ => null);

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.Equal(ShipAttack.Mine, Assert.Single(fight.Damage.Entries).Source.Attack);
    }

    /// <summary>Nor is the shield alone, raised only as an armed mine comes near.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void The_shield_alone_does_not_cover_a_still_ship(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        var reach = ship.Shield.Radius + LayerAt(difficulty).Layer!.TriggerRadius + 4;

        var fight = Flown(ship, difficulty, 45, flown => ShipInput.None with { Shield = Nearest(flown) is { IsArmed: true } mine && (mine.Position - flown.Ship.Motion.Position).Length < reach }, _ => null);

        Assert.Equal(FightOutcome.Lost, fight.Outcome);
        Assert.True(fight.Damage.Entries.Sum(entry => entry.Shield) > 0, "The shield took nothing.");
    }

    /// <summary>
    /// Staying right behind it is not safe (owner's hand tests): its mines are armed as they are laid, so its first string
    /// of three goes off around a ship that follows it, near or a little farther back.
    /// </summary>
    [Theory]
    [InlineData(80, 3)]
    [InlineData(110, 3)]
    [InlineData(140, 3)]
    public void A_string_goes_off_around_a_ship_that_hugs_it(double gap, int blasts)
    {
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var mine = LayerAt(difficulty).Layer!;
            foreach (var hull in GameDataFiles.Hulls().Hulls)
            {
                var fight = Hugged(hull, difficulty, gap, mine.WindUp + (mine.Shots * mine.ShotInterval));

                Assert.Equal(hull.HullPoints - (blasts * mine.Damage), fight.Ship.Hull);
            }
        }
    }

    /// <summary>The layer's own fight with the ship held at the gap right behind it, at its speed.</summary>
    private static Fight Hugged(ShipParameters ship, Difficulty difficulty, double gap, double seconds)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == Id);
        var targets = plan.Targets(GameDataFiles.Arena(), GameDataFiles.Enemies().At(difficulty).Value!).Value!;
        var fight = Fight.Start(ship, [GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "autocannon")], targets);
        for (var time = 0.0; time < seconds; time += Step)
        {
            var layer = (Enemy)fight.Targets[0];
            var behind = new ShipState(layer.Position - (Vec2.FromAngle(layer.Motion.Heading) * gap), layer.Velocity, layer.Motion.Heading);
            fight = (fight with { Ship = fight.Ship with { Motion = behind } }).Step(ShipInput.None, WeaponInput.None, ship, GameDataFiles.Arena(), Step).Fight;
        }

        return fight;
    }

    /// <summary>One answer: the ship's gun keeps the mines away.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_gun_that_shoots_the_nearest_mine_keeps_the_ship_whole(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);

        var fight = Flown(ship, difficulty, 20, _ => ShipInput.None, flown => Nearest(flown)?.Position);

        Assert.Equal(ship.HullPoints, fight.Ship.Hull);
    }

    /// <summary>The other: every hull catches it, the heavy one with its afterburner, and it has nothing else to defend itself with.</summary>
    [Fact]
    public void Every_hull_can_catch_it_and_it_has_no_other_weapon()
    {
        var layer = LayerAt(Difficulty.Hard);

        Assert.All(GameDataFiles.Hulls().Hulls, hull => Assert.True(Math.Max(hull.MaxSpeed, hull.Afterburner.MaxSpeed) > layer.Flight.MaxSpeed, $"{hull.Id} is slower."));
        Assert.Null(layer.Gun);
        Assert.Null(layer.FrontShield);
    }

    /// <summary>What warns the pilot is the same at every level: the time to arm, the trigger ring and the wind-up; and one autocannon round shoots a mine.</summary>
    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void The_warnings_are_the_same_at_every_level(Difficulty difficulty)
    {
        var easy = LayerAt(Difficulty.Easy).Layer!;
        var layer = LayerAt(difficulty).Layer!;
        var round = GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "autocannon").Cannon!.Damage;

        Assert.Equal(easy with { Cooldown = layer.Cooldown, CreepSpeed = layer.CreepSpeed, Cap = layer.Cap }, layer);
        Assert.True(layer.MineHull <= round, "One round does not shoot a mine.");
    }
}
