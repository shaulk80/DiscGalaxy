using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Branch"/> (400 px out in 1 s, 0.2 s of hanging, 20 px to its rim, 10 damage) against the
/// test ship (a diamond reaching 10 px on each axis, 100 hull points, a shield ring at 15 px) in steps of 0.1 s
/// (decision 0058). Its thrower, target 0, reaches 10 px around its center.
/// </summary>
public class HostileBranchFlightTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Vec2 Right = new(1, 0);

    /// <summary>Far from every branch of these tests.</summary>
    private static readonly Vec2 Away = new(0, 5000);

    private static Ship ShipAt(Vec2 position)
    {
        return Ship.Start(Parameters) with { Motion = new ShipState(position, Vec2.Zero, 0) };
    }

    private static HostileBranchesResolved Stepped(Ship ship, HostileBranch branch, Vec2 thrower = default, ArenaLayout? arena = null)
    {
        return HostileBranchFlight.Step(ship, [branch], [TestEnemies.VergerAt(thrower)], Parameters, arena ?? TestArenas.Open, Step);
    }

    /// <summary>Steps until the branch is back, or for 5 s; gives every step's result.</summary>
    private static List<HostileBranchesResolved> Flown(Ship ship, HostileBranch thrown, Vec2 thrower = default, ArenaLayout? arena = null)
    {
        var steps = new List<HostileBranchesResolved>();
        IReadOnlyList<HostileBranch> branches = [thrown];
        while (branches.Count > 0 && steps.Count < 50)
        {
            steps.Add(Stepped(ship, branches[0], thrower, arena));
            ship = steps[^1].Ship;
            branches = steps[^1].Branches;
        }

        return steps;
    }

    /// <summary>It leaves at 800 px/s and slows down evenly: 400 * (1 - (1 - t)^2) px after t seconds.</summary>
    [Theory]
    [InlineData(1, 76)]
    [InlineData(5, 300)]
    [InlineData(9, 396)]
    [InlineData(10, 400)]
    [InlineData(11, 400)]
    public void It_flies_out_ever_slower_and_hangs_at_its_reach(int steps, double x)
    {
        var flown = Flown(ShipAt(Away), TestEnemies.BranchAt(Vec2.Zero, Right));

        Assert.Equal(x, flown[steps - 1].Branches[0].Position.X, 6);
    }

    /// <summary>1 s out, 0.2 s of hanging, and as long back as out, give or take a step.</summary>
    [Fact]
    public void It_is_caught_by_its_thrower_after_the_way_back()
    {
        var flown = Flown(ShipAt(Away), TestEnemies.BranchAt(Vec2.Zero, Right));

        Assert.InRange(flown.Count, 21, 23);
        Assert.Empty(flown[^1].Branches);
    }

    /// <summary>It is thrown from the origin; its thrower is somewhere else when it turns back.</summary>
    [Fact]
    public void It_flies_back_to_where_its_thrower_is_now()
    {
        var back = Stepped(ShipAt(Away), TestEnemies.BranchAt(new Vec2(400, 0), Right, BranchLeg.Back, 0.4), thrower: new Vec2(400, 300)).Branches[0];

        Assert.Equal(400, back.Position.X, 6);
        Assert.Equal(40, back.Position.Y, 6);
    }

    /// <summary>The asteroid of radius 50 at (300, 0) and the wall at 1000 px: it stops with its rim on them, 20 px off, and starts back.</summary>
    [Theory]
    [InlineData(200, 0, 1, 230, HitTarget.Asteroid)]
    [InlineData(-950, 0, -1, -980, HitTarget.Wall)]
    public void An_asteroid_and_the_wall_turn_it_back_early(double x, double y, double directionX, double turnsAtX, HitTarget surface)
    {
        var step = Stepped(ShipAt(Away), TestEnemies.BranchAt(new Vec2(x, y), new Vec2(directionX, 0)), arena: TestArenas.OneAsteroid);

        var turned = Assert.Single(step.Branches);
        Assert.Equal(BranchLeg.Back, turned.Leg);
        Assert.Equal(turnsAtX, turned.Position.X, 6);
        var bounce = Assert.Single(step.Bounces);
        Assert.Equal(surface, bounce.Target);
        Assert.Equal(turnsAtX + (20 * directionX), bounce.Position.X, 6);
    }

    /// <summary>Thrown with its rim inside the asteroid already: away from it it flies on, deeper into it it turns at once.</summary>
    [Theory]
    [InlineData(-1, BranchLeg.Out)]
    [InlineData(1, BranchLeg.Back)]
    public void Thrown_beside_an_asteroid_it_can_leave_it(double directionX, BranchLeg leg)
    {
        var step = Stepped(ShipAt(Away), TestEnemies.BranchAt(new Vec2(240, 0), new Vec2(directionX, 0)), arena: TestArenas.OneAsteroid);

        Assert.Equal(leg, Assert.Single(step.Branches).Leg);
    }

    /// <summary>The asteroid lies right between the branch and its thrower.</summary>
    [Fact]
    public void On_its_way_back_it_slides_round_an_asteroid()
    {
        var flown = Flown(ShipAt(Away), TestEnemies.BranchAt(new Vec2(450, 5), Right, BranchLeg.Back), arena: TestArenas.OneAsteroid);

        Assert.Empty(flown[^1].Branches);
        Assert.All(flown.SelectMany(step => step.Branches), branch => Assert.True((branch.Position - new Vec2(300, 0)).Length >= 70 - 1e-6, $"It is inside the asteroid at {branch.Position}."));
    }

    /// <summary>
    /// The ship lies on its path: one hit on each way. At the end of its reach, where the branch hangs on it, only one, since
    /// it does not come to the ship again.
    /// </summary>
    [Theory]
    [InlineData(200, 0, 2)]
    [InlineData(400, 0, 1)]
    [InlineData(200, 40, 0)]
    [InlineData(440, 0, 0)]
    public void It_hits_a_still_ship_at_most_once_on_each_way(double x, double y, int hits)
    {
        var flown = Flown(ShipAt(new Vec2(x, y)), TestEnemies.BranchAt(Vec2.Zero, Right));

        Assert.Equal(hits, flown.Sum(step => step.ShipHits.Count));
        Assert.Equal(100 - (hits * 10), flown[^1].Ship.Hull);
    }

    [Fact]
    public void A_hit_counts_as_its_throwers_branch()
    {
        var hit = Assert.Single(Stepped(ShipAt(new Vec2(80, 0)), TestEnemies.BranchAt(Vec2.Zero, Right)).ShipHits);

        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Verger, ShipAttack.Branch), hit.Source);
    }

    /// <summary>The raised ring, 15 px around the ship, meets it 5 px earlier than the hull and pays for the hit; the branch flies on.</summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void The_raised_shield_takes_the_hit_and_the_branch_flies_on(bool shielded, int hits)
    {
        var ship = ShipAt(new Vec2(76, 33)) with { Shield = new Shield(shielded) };

        var step = Stepped(ship, TestEnemies.BranchAt(Vec2.Zero, Right));

        Assert.Equal(hits, step.ShipHits.Count);
        Assert.Equal(100, step.Ship.Hull);
        Assert.Equal(shielded, step.Ship.Energy.Amount < ship.Energy.Amount);
        Assert.Equal(BranchLeg.Out, Assert.Single(step.Branches).Leg);
    }

    /// <summary>A destroyed ship takes nothing more.</summary>
    [Fact]
    public void It_passes_over_a_destroyed_ship()
    {
        Assert.Empty(Stepped(ShipAt(new Vec2(80, 0)) with { Hull = 0 }, TestEnemies.BranchAt(Vec2.Zero, Right)).ShipHits);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    public void A_branch_without_a_thrower_is_gone(int? shooter)
    {
        var broken = TestEnemies.VergerAt(Vec2.Zero).Damaged(TestEnemies.Verger.HullPoints);

        var step = HostileBranchFlight.Step(ShipAt(new Vec2(80, 0)), [TestEnemies.BranchAt(Vec2.Zero, Right) with { Shooter = shooter }], [broken], Parameters, TestArenas.Open, Step);

        Assert.Empty(step.Branches);
        Assert.Empty(step.ShipHits);
    }
}
