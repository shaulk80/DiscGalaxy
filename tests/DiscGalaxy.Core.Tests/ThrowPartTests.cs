using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Verger"/> (decision 0058): when it winds up, how it flies round the ship and holds still
/// for the throw, and where its branch leaves. The ship lies at the origin.
/// </summary>
public class ThrowPartTests
{
    private const double Step = 0.1;

    private static readonly ShipState StillShip = new(Vec2.Zero, Vec2.Zero, 0);

    private static Fight FightWith(Enemy verger, params HostileBranch[] branches)
    {
        return Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [verger]) with { HostileBranches = branches };
    }

    private static FightStep Stepped(Fight fight, ArenaLayout? arena = null)
    {
        return fight.Step(ShipInput.None, WeaponInput.None, TestShipParameters.Default, arena ?? TestArenas.Open, Step);
    }

    private static ShipInput Steered(Enemy verger, ShipState ship)
    {
        return verger.CurrentPhase.Part!.Steer(verger, TestEnemies.Alone(verger, ship, TestArenas.Open), Step);
    }

    /// <summary>Range 300 px, a fire cone of 0.2 rad to each side; the nose of a verger to the right of the ship points at it at half a turn.</summary>
    [Theory]
    [InlineData(300, Math.PI, true)]
    [InlineData(301, Math.PI, false)]
    [InlineData(300, Math.PI - 0.19, true)]
    [InlineData(300, Math.PI - 0.21, false)]
    [InlineData(300, 0, false)]
    public void It_winds_up_at_a_ship_within_range_and_in_its_cone(double distance, double heading, bool windsUp)
    {
        var aimed = (Enemy)TestEnemies.VergerAt(new Vec2(distance, 0), heading).Aimed(StillShip, Step).Target;

        Assert.Equal(windsUp, aimed.Gun.Signaling);
    }

    /// <summary>Only its own branch keeps it waiting.</summary>
    [Theory]
    [InlineData(null, true)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void It_does_not_wind_up_while_its_branch_is_out(int? thrower, bool windsUp)
    {
        HostileBranch[] branches = thrower is null ? [] : [TestEnemies.BranchAt(new Vec2(0, 300), new Vec2(0, 1)) with { Shooter = thrower }];

        var step = Stepped(FightWith(TestEnemies.VergerAt(new Vec2(200, 0), Math.PI), branches));

        Assert.Equal(windsUp, ((Enemy)step.Fight.Targets[0]).Gun.Signaling);
    }

    /// <summary>
    /// The asteroid of radius 50 at (300, 0) lies between them, or beside the line: the branch, 20 px from its middle to its
    /// rim, passes it only when the line keeps 70 px off its middle.
    /// </summary>
    [Theory]
    [InlineData(0, 200, 0, false)]
    [InlineData(60, 200, 60, false)]
    [InlineData(69, 200, 69, false)]
    [InlineData(71, 200, 71, true)]
    [InlineData(0, 300, 200, true)]
    public void It_does_not_wind_up_with_an_asteroid_in_its_way(double vergerY, double shipX, double shipY, bool windsUp)
    {
        var verger = TestEnemies.VergerAt(new Vec2(400, vergerY), new Vec2(shipX - 400, shipY - vergerY).Angle);
        var fight = FightWith(verger);
        fight = fight with { Ship = fight.Ship with { Motion = new ShipState(new Vec2(shipX, shipY), Vec2.Zero, 0) } };

        var step = Stepped(fight, TestArenas.OneAsteroid);

        Assert.Equal(windsUp, ((Enemy)step.Fight.Targets[0]).Gun.Signaling);
    }

    /// <summary>
    /// It slides on a little as the wind-up starts, so what counts is the line from where it comes to rest: here the line
    /// from where it is passes the asteroid by 5 px, and the slide of 20 px takes it onto the asteroid, or away from it.
    /// </summary>
    [Theory]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void It_checks_the_line_from_where_it_comes_to_rest(int side, bool windsUp)
    {
        var speed = Math.Sqrt(2 * TestEnemies.Verger.Flight.StrafeAcceleration * 20);
        var verger = TestEnemies.VergerAt(new Vec2(400, 75), Math.PI, new Vec2(0, side * speed));
        var around = TestEnemies.Alone(verger, StillShip with { Position = new Vec2(200, 75) }, TestArenas.OneAsteroid);

        Assert.Equal(!windsUp, verger.CurrentPhase.Part!.Counted(verger, around, Step).HoldsBack);
    }

    /// <summary>Aiming at a ship that flies across: it turns with it at first, and no longer in the last 0.2 s of its wind-up of 0.5 s.</summary>
    [Theory]
    [InlineData(0.1, true)]
    [InlineData(0.2, true)]
    [InlineData(0.31, false)]
    [InlineData(0.45, false)]
    public void It_no_longer_turns_right_before_the_throw(double windUp, bool turns)
    {
        var verger = TestEnemies.VergerAt(new Vec2(200, 0), Math.PI, gun: new GunState(windUp, 0));

        var input = Steered(verger, StillShip with { Velocity = new Vec2(0, 200) });

        Assert.Equal(turns, input.Turn != 0);
    }

    /// <summary>It slides round the ship between throws and stops for one; the nose stays on the ship.</summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0.3, 0, 0)]
    public void It_slides_between_throws_and_stops_to_throw(double windUp, double cooldown, int slides)
    {
        var verger = TestEnemies.VergerAt(new Vec2(200, 0), Math.PI, gun: new GunState(windUp, cooldown));

        var input = Steered(verger, StillShip);

        Assert.Equal(slides, Math.Sign(Math.Abs(input.Strafe)));
        Assert.Equal(0, input.Turn, 6);
    }

    /// <summary>Within 80 px it turns away from the ship while it could not throw, but not once it only just has time to turn round for the next throw, nor in the wind-up.</summary>
    [Theory]
    [InlineData(70, 0, 1.1, true)]
    [InlineData(70, 0, 0.9, false)]
    [InlineData(70, 0, 0, false)]
    [InlineData(70, 0.1, 0, false)]
    [InlineData(200, 0, 1.1, false)]
    public void It_turns_away_from_a_ship_that_comes_too_near_until_its_next_throw(double distance, double windUp, double halfTurns, bool turnsAway)
    {
        var cooldown = halfTurns * Math.PI / TestEnemies.Verger.Flight.TurnRate;
        var verger = TestEnemies.VergerAt(new Vec2(distance, 0), Math.PI, gun: new GunState(windUp, cooldown));

        Assert.Equal(turnsAway, Math.Abs(Steered(verger, StillShip).Turn) > 0.5);
    }

    /// <summary>However near the ship is, it winds up when its nose is on it.</summary>
    [Theory]
    [InlineData(70)]
    [InlineData(30)]
    public void It_winds_up_at_point_blank(double distance)
    {
        var step = Stepped(FightWith(TestEnemies.VergerAt(new Vec2(distance, 0), Math.PI)));

        Assert.True(((Enemy)step.Fight.Targets[0]).Gun.Signaling);
    }

    /// <summary>The last step of the wind-up: the branch leaves the nose, 10 px ahead, straight along it, whatever the verger's own motion.</summary>
    [Fact]
    public void Its_branch_leaves_the_nose_straight_ahead()
    {
        var verger = TestEnemies.VergerAt(new Vec2(200, 0), Math.PI, new Vec2(0, 50), new GunState(0.45, 0));

        var shot = verger.Aimed(StillShip, Step);

        var branch = Assert.IsType<HostileBranch>(shot.Branch);
        Assert.Equal(190, branch.Position.X, 6);
        Assert.Equal(-1, branch.Direction.X, 6);
        Assert.Equal(0, branch.Direction.Y, 6);
        Assert.Equal(BranchLeg.Out, branch.Leg);
        Assert.True(shot.OpensBurst);
        Assert.Equal(TestEnemies.Branch.Cooldown, ((Enemy)shot.Target).Gun.Cooldown);
    }

    /// <summary>A whole throw in the fight: one branch out at a time, hits on the still ship on both ways, and the next wind-up only once it is back.</summary>
    [Fact]
    public void In_a_fight_it_throws_hits_twice_and_catches_its_branch()
    {
        var fight = FightWith(TestEnemies.VergerAt(new Vec2(200, 0), Math.PI));
        var thrown = 0;
        var hits = 0;
        do
        {
            var step = Stepped(fight);
            fight = step.Fight;
            thrown += step.Fired.Count;
            hits += step.ShipHits.Count;
            Assert.True(fight.HostileBranches.Count <= 1, "Two branches are out.");
            Assert.False(fight.HostileBranches.Count > 0 && ((Enemy)fight.Targets[0]).Gun.Signaling, "It winds up without its branch.");
        }
        while (fight.Seconds < 10 && (thrown == 0 || fight.HostileBranches.Count > 0));

        Assert.Equal(1, thrown);
        Assert.Equal(2, hits);
        Assert.Equal(80, fight.Ship.Hull);
    }

    [Fact]
    public void A_broken_verger_throws_nothing()
    {
        var broken = (Enemy)TestEnemies.VergerAt(new Vec2(200, 0), Math.PI, gun: new GunState(0.45, 0)).Damaged(TestEnemies.Verger.HullPoints);

        Assert.Null(broken.Aimed(StillShip, Step).Branch);
    }

    /// <summary>The branch covers 300 of its 400 px in 0.5 s; with the 0.2 s it holds steady, a ship at 100 px/s flies 70 px, or half of it for an enemy that leads by half.</summary>
    [Theory]
    [InlineData(1, 70)]
    [InlineData(0.5, 35)]
    [InlineData(0, 0)]
    public void It_aims_where_a_ship_that_flies_on_will_be(double lead, double ahead)
    {
        var from = new Vec2(0, 0);
        var ship = new ShipState(new Vec2(300 - ahead, 0), new Vec2(100, 0), 0);

        Assert.Equal(300, TestEnemies.Branch.Target(from, ship, lead).X, 0);
    }
}
