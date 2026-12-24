using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>How the <see cref="TestEnemies.Cantor"/>s find a partner, take the ship between them and go through their phases together (decision 0057).</summary>
public class SidesPartTests
{
    private const double Step = 0.1;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    private static Fight FightWith(params ITarget[] targets)
    {
        return Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], targets);
    }

    private static Fight Stepped(Fight fight, int steps = 1)
    {
        for (var step = 0; step < steps; step++)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, TestArenas.Open, Step).Fight;
        }

        return fight;
    }

    private static string PhaseOf(Fight fight, int index)
    {
        return ((Enemy)fight.Targets[index]).CurrentPhase.Name;
    }

    /// <summary>They pair up in the order of the fight, past a fighter and one that broke; an odd one is left alone with its gun.</summary>
    [Fact]
    public void Those_without_a_partner_pair_up_in_the_order_of_the_fight()
    {
        ITarget Cantor(double x) => TestEnemies.CantorAt(new Vec2(x, 400), seconds: 0);
        var fight = Stepped(FightWith(Cantor(0), TestEnemies.At(new Vec2(900, 900), 0), Cantor(50), Cantor(100).Damaged(1000), Cantor(150), Cantor(200), Cantor(250)));

        var partners = fight.Targets.Select(target => ((Enemy)target).Phase.Partner);

        Assert.Equal([2, null, 0, null, 5, 4, null], partners);
        Assert.Equal("alone", PhaseOf(fight, 6));
    }

    [Theory]
    [InlineData("sides")]
    [InlineData("beam")]
    public void One_that_loses_its_partner_goes_on_alone(string phase)
    {
        var fight = FightWith(TestEnemies.CantorAt(new Vec2(0, -200), phase, partner: 1), TestEnemies.CantorAt(new Vec2(0, 200), phase, partner: 0).Damaged(1000));

        Assert.Equal("alone", PhaseOf(Stepped(fight), 0));
    }

    /// <summary>At 200 px from the ship, within 50 px, with the ship within 50 px of the line between them, after a rest of 1 s.</summary>
    [Theory]
    [InlineData(-200, 200, 0, 1, true)]
    [InlineData(-200, 200, 0, 0.5, false)]
    [InlineData(-240, 160, 0, 1, true)]
    [InlineData(-260, 200, 0, 1, false)]
    [InlineData(-200, 200, 40, 1, true)]
    [InlineData(-190, 190, 60, 1, false)]
    [InlineData(200, 200, 0, 1, false)]
    public void The_beam_follows_once_the_ship_is_between_them(double firstY, double secondY, double shipX, double seconds, bool follows)
    {
        var fight = FightWith(TestEnemies.CantorAt(new Vec2(-shipX, firstY), seconds: seconds, partner: 1), TestEnemies.CantorAt(new Vec2(-shipX, secondY), seconds: seconds, partner: 0));

        var stepped = Stepped(fight);

        var expected = follows ? "beam" : "sides";
        Assert.Equal([expected, expected], [PhaseOf(stepped, 0), PhaseOf(stepped, 1)]);
    }

    /// <summary>From one side of the ship they part to two, and from then on both are always in the same phase.</summary>
    [Fact]
    public void They_part_to_two_sides_and_stay_in_step()
    {
        var fight = FightWith(TestEnemies.CantorAt(new Vec2(600, -40), seconds: 0), TestEnemies.CantorAt(new Vec2(600, 40), seconds: 0));
        var beams = 0;
        for (var step = 0; step < 200; step++)
        {
            var before = PhaseOf(fight, 0);
            fight = Stepped(fight);
            Assert.Equal(PhaseOf(fight, 0), PhaseOf(fight, 1));
            beams += before == "sides" && PhaseOf(fight, 0) == "beam" ? 1 : 0;
        }

        Assert.True(beams >= 2, $"Only {beams} beams in 20 s.");
        Assert.True(fight.Ship.Hull < 100, "The still ship was not burned.");
    }

    /// <summary>In place at rest beside a ship that flies on, they keep pace with it while they take sides, and only partly while the beam is on.</summary>
    [Theory]
    [InlineData("sides", 100)]
    [InlineData("beam", 50)]
    public void They_follow_the_ship_with_less_than_its_speed_while_the_beam_is_on(string phase, double wanted)
    {
        var ship = StillShip with { Velocity = new Vec2(100, 0) };
        Enemy At(double speed) => TestEnemies.CantorAt(new Vec2(0, -200), phase, 0.2, 1) with { Motion = new ShipState(new Vec2(0, -200), new Vec2(speed, 0), 0) };
        ShipInput Steered(double speed)
        {
            var enemy = At(speed);
            var around = new Surroundings(ship, [enemy, TestEnemies.CantorAt(new Vec2(0, 200), phase, 0.2, 0) with { Motion = new ShipState(new Vec2(0, 200), new Vec2(speed, 0), 0) }], 0, TestArenas.Open, 0);
            return enemy.CurrentPhase.Part!.Steer(enemy, around, Step);
        }

        Assert.Equal(1, Steered(wanted - 5).Thrust);
        Assert.Equal(1, Steered(wanted + 5).Brake);
    }
}
