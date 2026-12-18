using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The pass of the <see cref="TestEnemies.Fighter"/>, one part a phase (passes from 400 px, break at 100 px, gathering 300 px
/// behind the ship within 50 px, phases of at most 4 s) around a still ship at the origin, nose east, so the
/// gathering point is (-300, 0).
/// </summary>
public class PassPartsTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipState Ship = new(Vec2.Zero, Vec2.Zero, 0);

    private static Enemy InPhase(double x, double y, string phase, double seconds = 0, double bearing = 0)
    {
        return TestEnemies.At(new Vec2(x, y), 0, phase: TestEnemies.InPhase(phase, seconds, bearing));
    }

    /// <summary>The target after one step of its phases, before it flies.</summary>
    private static Enemy Next(IReadOnlyList<ITarget> targets, int self)
    {
        var enemy = (Enemy)targets[self];
        return enemy.Kind.Behavior!.Advanced(enemy, new Surroundings(Ship, targets, self, TestArenas.Open, 0), Step);
    }

    /// <summary>
    /// Bearings: a break-away from the side it came from (west, pi), a flank to its own (east, 0).
    /// A run-in ends after its burst, unless the gun still winds up, or nearer than 100 px, or after 4 s; a
    /// break-away ends past the ship and 100 px beyond; a flank at its bearing point (400, 0).
    /// </summary>
    [Theory]
    [InlineData("run-in", -200, 0, true, 0, 1, "break-away")]
    [InlineData("run-in", -200, 0, true, 0.1, 1, "run-in")]
    [InlineData("run-in", -200, 0, false, 0, 1, "run-in")]
    [InlineData("run-in", -80, 0, false, 0, 1, "break-away")]
    [InlineData("run-in", -200, 0, false, 0, 4, "break-away")]
    [InlineData("break-away", 150, 0, false, 0, 1, "regroup")]
    [InlineData("break-away", 50, 0, false, 0, 1, "break-away")]
    [InlineData("break-away", -150, 0, false, 0, 1, "break-away")]
    [InlineData("break-away", -150, 0, false, 0, 4, "regroup")]
    [InlineData("flank", 380, 0, false, 0, 1, "run-in")]
    [InlineData("flank", 0, 300, false, 0, 1, "flank")]
    [InlineData("flank", 0, 300, false, 0, 4, "run-in")]
    public void Each_phase_moves_on_when_its_part_of_the_pass_is_done(
        string phase, double x, double y, bool fired, double windUp, double seconds, string expected)
    {
        var bearing = phase == "break-away" ? Math.PI : 0;
        var enemy = InPhase(x, y, phase, seconds, bearing) with { Gun = new GunState(windUp, 0) };
        enemy = enemy with { Phase = enemy.Phase with { Fired = fired } };

        var next = Next([enemy], 0);

        Assert.Equal(expected, next.CurrentPhase?.Name);
    }

    [Fact]
    public void A_run_in_breaks_away_toward_the_side_it_came_from_and_starts_its_phase_clock()
    {
        var enemy = TestEnemies.At(new Vec2(0, -200), 0, phase: TestEnemies.InPhase("run-in", 2, fired: true));

        var next = Next([enemy], 0);

        Assert.Equal(TestEnemies.InPhase("break-away", bearing: -Math.PI / 2), next.Phase);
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
        ITarget[] swarm = [.. ys.Select(y => (ITarget)InPhase(-300, y, "regroup", 0.5))];

        var left = Enumerable.Range(0, swarm.Length).Select(index => Next(swarm, index)).ToList();

        Assert.All(left, enemy => Assert.Equal("flank", enemy.CurrentPhase?.Name));
        for (var index = 0; index < ys.Length; index++)
        {
            var expected = Math.PI - (ys[index] / 20 * Math.Tau / 5);
            Assert.Equal(0, Math.IEEERemainder(left[index].Phase.Bearing - expected, Math.Tau), 9);
        }
    }

    /// <summary>
    /// An enemy alone flanks to the point straight behind the ship, here west, wherever it is as the flank begins: after
    /// a regroup on its own, or as the first phase of a fight.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_enemy_alone_flanks_to_the_point_behind_the_ship(bool startsWithFlank)
    {
        var enemy = InPhase(-300, 40, "regroup", 1);
        if (startsWithFlank)
        {
            var kind = TestEnemies.Fighter with { Phases = [new EnemyPhase("flank", Flank: TestEnemies.Flank)] };
            enemy = TestEnemies.At(new Vec2(200, 300), 0) with { Kind = kind };
        }

        var next = Next([enemy], 0);

        Assert.NotNull(next.CurrentPhase?.Flank);
        Assert.Equal(Math.PI, next.Phase.Bearing, 9);
    }

    /// <summary>
    /// The outcome of each way a phase ends, which names the phase that follows: a run-in succeeds with its burst and
    /// misses without one; the others succeed where they were to go and miss when their time is up.
    /// </summary>
    [Theory]
    [InlineData("run-in", -200, true, 1, PhaseOutcome.Success)]
    [InlineData("run-in", -80, true, 4, PhaseOutcome.Success)]
    [InlineData("run-in", -80, false, 1, PhaseOutcome.Miss)]
    [InlineData("run-in", -200, false, 4, PhaseOutcome.Miss)]
    [InlineData("break-away", 150, false, 4, PhaseOutcome.Success)]
    [InlineData("break-away", -150, false, 4, PhaseOutcome.Miss)]
    [InlineData("regroup", -300, false, 4, PhaseOutcome.Success)]
    [InlineData("regroup", 500, false, 4, PhaseOutcome.Miss)]
    [InlineData("flank", -380, false, 4, PhaseOutcome.Success)]
    [InlineData("flank", 300, false, 4, PhaseOutcome.Miss)]
    public void A_phase_succeeds_when_it_did_its_part_and_misses_when_it_did_not(string phase, double x, bool fired, double seconds, PhaseOutcome expected)
    {
        var enemy = TestEnemies.At(new Vec2(x, 0), 0, phase: TestEnemies.InPhase(phase, seconds, Math.PI, fired));

        var outcome = enemy.CurrentPhase!.Part!.Outcome(enemy, TestEnemies.Alone(enemy, Ship, TestArenas.Open));

        Assert.Equal(expected, outcome);
    }

    /// <summary>
    /// A swarm of two at (-300, 0) and a mate: they wait while the mate is still on its pass, or not yet at the
    /// gathering point, until the last one to arrive has waited 4 s. A broken mate, or an enemy of another kind,
    /// does not hold the swarm.
    /// </summary>
    [Theory]
    [InlineData("break-away", -300, 10, false, false, false)]
    [InlineData("regroup", 500, 1, false, false, false)]
    [InlineData("regroup", 500, 4, false, false, true)]
    [InlineData("regroup", -320, 0, false, false, true)]
    [InlineData("break-away", 500, 0, true, false, true)]
    [InlineData("break-away", 500, 0, false, true, true)]
    public void The_regroup_waits_for_the_whole_swarm_or_until_the_last_one_has_waited_long_enough(
        string matePhase, double mateX, double seconds, bool mateBroken, bool otherKind, bool leaves)
    {
        var mate = InPhase(mateX, 0, matePhase, seconds) with { Hull = mateBroken ? 0 : 20 };
        mate = otherKind ? mate with { Kind = TestEnemies.Agile with { Id = "other" } } : mate;
        ITarget[] targets = [InPhase(-300, 0, "regroup", Math.Max(seconds, 1)), mate];

        var next = Next(targets, 0);

        Assert.Equal(leaves ? "flank" : "regroup", next.CurrentPhase?.Name);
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
        var phases = fight.Targets.Select(_ => new HashSet<int>()).ToList();
        var sectors = new HashSet<int>();

        for (var step = 0; step < 3600; step++)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
            for (var index = 0; index < fight.Targets.Count; index++)
            {
                phases[index].Add(((Enemy)fight.Targets[index]).Phase.Index);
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
    /// An agile fighter flanks east past an asteroid of radius 50 at (300, 0) that lies on its straight way to
    /// its bearing point (400, 0) from the ship at the origin: it never touches the asteroid and reaches the point within 4 s.
    /// </summary>
    [Fact]
    public void A_fighter_steers_around_an_asteroid_on_its_way()
    {
        var shipState = new ShipState(Vec2.Zero, Vec2.Zero, 0);
        var enemy = new Enemy(TestEnemies.Agile, new ShipState(new Vec2(50, 0), new Vec2(150, 0), 0), 20, Phase: TestEnemies.InPhase("flank"));
        var nearest = double.PositiveInfinity;
        var step = 0;

        for (; step < 240 && enemy.CurrentPhase?.Name == "flank"; step++)
        {
            enemy = (Enemy)enemy.Moved(TestEnemies.Alone(enemy, shipState, TestArenas.OneAsteroid), Step);
            nearest = Math.Min(nearest, (enemy.Position - new Vec2(300, 0)).Length);
        }

        Assert.Equal("run-in", enemy.CurrentPhase?.Name);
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
        var fighter = TestEnemies.At(new Vec2(-600, 0), 0, phase: TestEnemies.InPhase("regroup"));
        var spot = new ShipState(new Vec2(-280, 0), Vec2.Zero, 0);
        ITarget there = other == "gunship" ? TestEnemies.GunshipAtOrigin() with { Motion = spot } : TestEnemies.At(spot.Position, 0);
        var around = new Surroundings(new ShipState(Vec2.Zero, Vec2.Zero, 0), [fighter, there], 0, TestArenas.Open, 0);

        var point = TestEnemies.Regroup.GatheringPoint(fighter, around);

        Assert.Equal(expectedX, point.X, 6);
    }
}
