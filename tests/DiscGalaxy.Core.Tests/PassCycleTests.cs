using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The pass cycle of the <see cref="TestEnemies.Fighter"/> (passes from 400 px, break at 100 px, gathering 300 px
/// behind the ship within 50 px, phases of at most 4 s) around a still ship at the origin, nose east, so the
/// gathering point is (-300, 0).
/// </summary>
public class PassCycleTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipState Ship = new(Vec2.Zero, Vec2.Zero, 0);

    private static Enemy InPhase(double x, double y, PassPhase phase, double seconds = 0, double bearing = 0)
    {
        return TestEnemies.At(new Vec2(x, y), 0, pass: new PassState(phase, seconds, bearing));
    }

    private static PassState Next(IReadOnlyList<ITarget> targets, int self)
    {
        return PassCycle.Next((Enemy)targets[self], TestEnemies.Passes, new Surroundings(Ship, targets, self, TestArenas.Open, 0), Step);
    }

    /// <summary>
    /// Bearings: RunIn toward the ship, BreakAway from the side it came from (west, pi), SwingOut to its own (east, 0).
    /// A run-in ends after its burst, unless the gun still winds up, or nearer than 100 px, or after 4 s; a
    /// break-away ends past the ship and 100 px beyond; a swing-out at its bearing point (400, 0).
    /// </summary>
    [Theory]
    [InlineData(PassPhase.RunIn, -200, 0, true, 0, 1, PassPhase.BreakAway)]
    [InlineData(PassPhase.RunIn, -200, 0, true, 0.1, 1, PassPhase.RunIn)]
    [InlineData(PassPhase.RunIn, -200, 0, false, 0, 1, PassPhase.RunIn)]
    [InlineData(PassPhase.RunIn, -80, 0, false, 0, 1, PassPhase.BreakAway)]
    [InlineData(PassPhase.RunIn, -200, 0, false, 0, 4, PassPhase.BreakAway)]
    [InlineData(PassPhase.BreakAway, 150, 0, false, 0, 1, PassPhase.Regroup)]
    [InlineData(PassPhase.BreakAway, 50, 0, false, 0, 1, PassPhase.BreakAway)]
    [InlineData(PassPhase.BreakAway, -150, 0, false, 0, 1, PassPhase.BreakAway)]
    [InlineData(PassPhase.BreakAway, -150, 0, false, 0, 4, PassPhase.Regroup)]
    [InlineData(PassPhase.SwingOut, 380, 0, false, 0, 1, PassPhase.RunIn)]
    [InlineData(PassPhase.SwingOut, 0, 300, false, 0, 1, PassPhase.SwingOut)]
    [InlineData(PassPhase.SwingOut, 0, 300, false, 0, 4, PassPhase.RunIn)]
    public void Each_phase_moves_on_when_its_part_of_the_pass_is_done(
        PassPhase phase, double x, double y, bool fired, double windUp, double seconds, PassPhase expected)
    {
        var bearing = phase == PassPhase.BreakAway ? Math.PI : 0;
        var enemy = InPhase(x, y, phase, seconds, bearing) with { Gun = new GunState(windUp, 0) };
        enemy = enemy with { Pass = enemy.Pass with { Fired = fired } };

        var next = Next([enemy], 0);

        Assert.Equal(expected, next.Phase);
    }

    [Fact]
    public void A_run_in_breaks_away_toward_the_side_it_came_from_and_starts_its_phase_clock()
    {
        var enemy = TestEnemies.At(new Vec2(0, -200), 0, pass: new PassState(PassPhase.RunIn, 2, 0, true));

        var next = Next([enemy], 0);

        Assert.Equal(PassState.Begin(PassPhase.BreakAway, -Math.PI / 2), next);
    }

    /// <summary>
    /// Five gathered fighters leave together. Seen from behind the ship they sit in the order south to north, so the
    /// southmost takes the bearing 144 degrees counter-clockwise from straight behind (through the south), the
    /// middle one straight behind, and each next one 72 degrees further clockwise.
    /// </summary>
    [Fact]
    public void A_gathered_swarm_leaves_together_with_its_bearings_spread_evenly_around_the_ship()
    {
        double[] ys = [-40, -20, 0, 20, 40];
        ITarget[] swarm = [.. ys.Select(y => (ITarget)InPhase(-300, y, PassPhase.Regroup, 0.5))];

        var bearings = Enumerable.Range(0, swarm.Length).Select(index => Next(swarm, index)).ToList();

        Assert.All(bearings, pass => Assert.Equal(PassPhase.SwingOut, pass.Phase));
        for (var index = 0; index < ys.Length; index++)
        {
            var expected = Math.PI - (ys[index] / 20 * Math.Tau / 5);
            Assert.Equal(0, Math.IEEERemainder(bearings[index].Bearing - expected, Math.Tau), 9);
        }
    }

    /// <summary>
    /// A swarm of two at (-300, 0) and a mate: they wait while the mate is still on its pass, or not yet at the
    /// gathering point, until the last one to arrive has waited 4 s. A broken mate, or an enemy of another kind,
    /// does not hold the swarm.
    /// </summary>
    [Theory]
    [InlineData(PassPhase.BreakAway, -300, 10, false, false, false)]
    [InlineData(PassPhase.Regroup, 500, 1, false, false, false)]
    [InlineData(PassPhase.Regroup, 500, 4, false, false, true)]
    [InlineData(PassPhase.Regroup, -320, 0, false, false, true)]
    [InlineData(PassPhase.BreakAway, 500, 0, true, false, true)]
    [InlineData(PassPhase.BreakAway, 500, 0, false, true, true)]
    public void The_regroup_waits_for_the_whole_swarm_or_until_the_last_one_has_waited_long_enough(
        PassPhase matePhase, double mateX, double seconds, bool mateBroken, bool otherKind, bool leaves)
    {
        var mate = InPhase(mateX, 0, matePhase, seconds) with { Hull = mateBroken ? 0 : 20 };
        mate = otherKind ? mate with { Kind = TestEnemies.Agile with { Id = "other" } } : mate;
        ITarget[] targets = [InPhase(-300, 0, PassPhase.Regroup, Math.Max(seconds, 1)), mate];

        var next = Next(targets, 0);

        Assert.Equal(leaves ? PassPhase.SwingOut : PassPhase.Regroup, next.Phase);
    }

    /// <summary>
    /// Five fighters start in a row 600 px north of a still ship that cannot be destroyed, and fly their passes for
    /// 60 s: each goes through every phase, and their rounds come from at least three of eight compass sectors.
    /// </summary>
    [Fact]
    public void A_swarm_attacks_a_still_ship_in_passes_from_several_sides()
    {
        var ship = TestShipParameters.Default with { HullPoints = 1_000_000 };
        var placement = new EnemyPlacement("fighter", 0, -600, 5, 40);
        var fight = Fight.Start(ship, [TestWeapons.Cannon, TestWeapons.Cannon], [.. placement.Starts.Select(start => (ITarget)Enemy.Start(TestEnemies.Fighter, start))]);
        var phases = fight.Targets.Select(_ => new HashSet<PassPhase>()).ToList();
        var sectors = new HashSet<int>();

        for (var step = 0; step < 3600; step++)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
            for (var index = 0; index < fight.Targets.Count; index++)
            {
                phases[index].Add(((Enemy)fight.Targets[index]).Pass.Phase);
            }

            foreach (var round in fight.HostileRounds)
            {
                var from = (round.Velocity * -1).Angle;
                sectors.Add((int)Math.Floor((from + Math.PI) / (Math.Tau / 8)) % 8);
            }
        }

        Assert.All(phases, seen => Assert.Equal(4, seen.Count));
        Assert.True(sectors.Count >= 3, $"Rounds came from sectors {string.Join(", ", sectors)}.");
    }

    /// <summary>
    /// An agile fighter swings out east past an asteroid of radius 50 at (300, 0) that lies on its straight way to
    /// its bearing point (400, 0) from the ship at the origin: it never touches the asteroid and reaches the point within 4 s.
    /// </summary>
    [Fact]
    public void A_fighter_steers_around_an_asteroid_on_its_way()
    {
        var shipState = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        var enemy = new Enemy(TestEnemies.Agile, new ShipState(new Vec2(50, 0), new Vec2(150, 0), 0), 20, default, PassState.Begin(PassPhase.SwingOut, 0));
        var nearest = double.PositiveInfinity;
        var step = 0;

        for (; step < 240 && enemy.Pass.Phase == PassPhase.SwingOut; step++)
        {
            enemy = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, shipState, TestArenas.OneAsteroid), Step);
            nearest = Math.Min(nearest, (enemy.Position - new Vec2(300, 0)).Length);
        }

        Assert.Equal(PassPhase.RunIn, enemy.Pass.Phase);
        Assert.True(step < 240 && nearest > 50 + 10 + 5, $"Nearest {nearest:0.0} px, {step} steps, at {enemy.Position}.");
    }

    /// <summary>
    /// The ship at the origin, nose east, puts the gathering point 300 px behind it, at (-300, 0). A swarm mate 20 px
    /// east of it leaves it (the swarm gathers together); a gunship there moves it straight out of the gunship's hull
    /// circle (44.7 px, grown by the fighter's 10 and its 20 px clearance), west.
    /// </summary>
    [Theory]
    [InlineData("fighter", -300)]
    [InlineData("gunship", -354.72135955)]
    public void The_gathering_point_moves_off_other_kinds_of_enemy_only(string other, double expectedX)
    {
        var fighter = TestEnemies.At(new Vec2(-600, 0), 0, pass: PassState.Begin(PassPhase.Regroup, 0));
        var spot = new ShipState(new Vec2(-280, 0), Vec2.Zero, 0);
        ITarget there = other == "gunship" ? TestEnemies.GunshipAtOrigin() with { Motion = spot } : TestEnemies.At(spot.Position, 0);
        var around = new Surroundings(new ShipState(Vec2.Zero, Vec2.Zero, 0), [fighter, there], 0, TestArenas.Open, 0);

        var point = PassCycle.GatheringPoint(fighter, TestEnemies.Passes, around);

        Assert.Equal(expectedX, point.X, 6);
    }
}
