using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The ship's shots against the <see cref="TestEnemies.Guard"/>'s branch (decision 0058): 20 px to its rim, sends rounds
/// back up to 0.4 rad off the way they came, for 2 s. The guard is at (200, 0) with its nose to the west, so the branch it
/// holds spins about (190, 0) and its rim is 170 px east of the origin. Steps of 0.1 s.
/// </summary>
public class BranchScreenTests
{
    private const double Step = 0.1;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly Enemy Guard = TestEnemies.GuardAt(new Vec2(200, 0), Math.PI);

    private static readonly BranchScreen Held = BranchScreen.Held(Guard, 0, [])!.Value;

    private static readonly MissileParameters Warhead = new(1, 0, Damage: 6, BlastRadius: 50, Speed: 1000, TurnRate: 0, Range: 1000, LockRadius: 200);

    private static readonly ShellParameters Charge = new(1, 0, Damage: 6, BlastRadius: 50, Speed: 1000, Range: 1000, ArmSeconds: 0);

    private static readonly MineParameters Layer = new(Reload: 1, EnergyPerShot: 0, Damage: 6, BlastRadius: 50, ArmSeconds: 0.5, TriggerRadius: 30, LifeSeconds: 10, Cap: 3);

    private static ShotsResolved Fly(Round round, params BranchScreen[] branches)
    {
        return RoundFlight.Step([round], [Guard], TestArenas.Open, Step, branches);
    }

    private static Round East(double y, double x = 150)
    {
        return new Round(new Vec2(x, y), new Vec2(1000, 0), 1, 5);
    }

    [Fact]
    public void It_is_held_at_the_nose_while_it_is_not_out()
    {
        var thrown = TestEnemies.GuardBranchAt(new Vec2(100, 0), new Vec2(-1, 0));

        Assert.Equal(190, Held.Shape.Center.X, 6);
        Assert.Equal(20, Held.Shape.Radius);
        Assert.Null(BranchScreen.Held(Guard, 0, [thrown]));
        Assert.Equal(thrown.Shape, Assert.Single(BranchScreen.Of([Guard], [thrown])).Shape);
    }

    [Fact]
    public void A_broken_guard_and_a_verger_without_a_mirror_have_none()
    {
        var broken = Guard.Damaged(Guard.Kind.HullPoints);
        var plain = TestEnemies.VergerAt(new Vec2(200, 0), Math.PI);

        Assert.Empty(BranchScreen.Of([broken, plain], []));
        Assert.Empty(BranchScreen.Of([broken], [TestEnemies.GuardBranchAt(Vec2.Zero, new Vec2(1, 0))]));
    }

    /// <summary>The middle sends a round back the way it came; 10 of the 20 px beside it, it leaves by half the rim's 0.4 rad to that side.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0.2)]
    [InlineData(-10, -0.2)]
    [InlineData(19, 0.38)]
    public void A_round_comes_back_and_glances_off_to_the_side_it_met(double y, double angle)
    {
        var resolved = Fly(East(y), Held);

        var back = Assert.Single(resolved.Mirrored);
        Assert.Empty(resolved.Rounds);
        Assert.Equal(-1000 * Math.Cos(angle), back.Velocity.X, 6);
        Assert.Equal(1000 * Math.Sin(angle), back.Velocity.Y, 6);
        Assert.Equal(y, back.Position.Y, 6);
        Assert.Equal(20, (back.Position - Held.Shape.Center).Length, 6);
        Assert.Equal(2, back.SecondsLeft);
        Assert.Equal(5, back.Damage);
        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Guard, ShipAttack.OwnRounds), back.Source);
        Assert.Equal(HitTarget.Branch, Assert.Single(resolved.Hits).Target);
        Assert.Equal(Guard.Hull, resolved.Targets[0].Hull);
    }

    [Fact]
    public void A_round_past_the_rim_or_one_that_leaves_it_flies_on()
    {
        Assert.Empty(Fly(East(21), Held).Mirrored);
        Assert.Empty(Fly(new Round(new Vec2(180, 0), new Vec2(-1000, 0), 1, 5), Held).Mirrored);
    }

    /// <summary>With a branch of 8 px, which leaves the hull behind 198 px bare: a round from the side hits it, and a mine beside it goes off.</summary>
    [Fact]
    public void Its_flank_is_open()
    {
        var narrow = Held with { Shape = Held.Shape with { Radius = 8 } };

        var shots = Fly(new Round(new Vec2(204, 60), new Vec2(0, -1000), 1, 5), narrow);
        var mines = MineField.Step([new Mine(new Vec2(204, 30), 1, 0, Layer)], [Guard], Step, [narrow]);

        Assert.Empty(shots.Mirrored);
        Assert.Equal(Guard.Hull - 5, shots.Targets[0].Hull);
        Assert.Single(mines.Blasts);
        Assert.Equal(Guard.Hull - 6, mines.Targets[0].Hull);
    }

    [Theory]
    [InlineData(0, 170)]
    [InlineData(40, 170)]
    public void A_beam_stops_at_it(double width, double end)
    {
        var shot = new BeamShot(new Segment(Vec2.Zero, new Vec2(400, 0)), 5, width);

        var resolved = BeamStrike.Resolve([shot], [Guard], TestArenas.Open, [Held]);

        Assert.Equal(end, Assert.Single(resolved.Beams).Ray.To.X, 6);
        Assert.Equal(Guard.Hull, resolved.Targets[0].Hull);
        Assert.Equal(HitTarget.Branch, Assert.Single(resolved.Hits).Target);
    }

    [Fact]
    public void A_missile_and_a_shell_are_gone_without_a_blast()
    {
        var missiles = MissileFlight.Step([new Missile(new Vec2(150, 0), 0, 1, null, Warhead)], [Guard], TestArenas.Open, Step, [Held]);
        var shells = ShellFlight.Step([new Shell(new Vec2(150, 0), new Vec2(1000, 0), 0.5, 0, Charge)], [Guard], TestArenas.Open, [], Step, [Held]);

        Assert.Empty(missiles.Missiles);
        Assert.Empty(missiles.Blasts);
        Assert.Equal(Guard.Hull, missiles.Targets[0].Hull);
        Assert.Equal(HitTarget.Branch, Assert.Single(missiles.Hits).Target);
        Assert.Empty(shells.Shells);
        Assert.Empty(shells.Blasts);
        Assert.Equal(Guard.Hull, shells.Targets[0].Hull);
        Assert.Equal(HitTarget.Branch, Assert.Single(shells.Hits).Target);
    }

    /// <summary>The pilot's answer with the siege cannon: the shell goes off beside the branch, and the blast passes it.</summary>
    [Fact]
    public void A_shell_detonated_beside_it_reaches_the_ship_behind_it()
    {
        var resolved = ShellFlight.Step([new Shell(new Vec2(165, 0), new Vec2(1000, 0), 0.5, 0, Charge)], [Guard], TestArenas.Open, [0], Step, [Held]);

        Assert.Single(resolved.Blasts);
        Assert.Equal(Guard.Hull - 6, resolved.Targets[0].Hull);
    }

    /// <summary>A mine the branch touches is gone; one ahead of it is not set off by the ship behind the branch.</summary>
    [Theory]
    [InlineData(175, 0)]
    [InlineData(165, 1)]
    public void It_keeps_mines_off_its_front(double x, int left)
    {
        var resolved = MineField.Step([new Mine(new Vec2(x, 0), 1, 0, Layer)], [Guard], Step, [Held]);

        Assert.Equal(left, resolved.Mines.Count);
        Assert.Empty(resolved.Blasts);
        Assert.Equal(Guard.Hull, resolved.Targets[0].Hull);
    }

    /// <summary>In a whole fight: the round comes back, hurts the ship, and the damage counts as its own rounds; a branch in flight does the same.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_reflected_round_hurts_the_ship(bool isThrown)
    {
        IReadOnlyList<HostileBranch> thrown = isThrown ? [TestEnemies.GuardBranchAt(new Vec2(190, 0), new Vec2(0, 1), BranchLeg.Hang)] : [];
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [Guard]) with { Rounds = [East(0)], HostileBranches = thrown };

        var hits = new List<ShipHit>();
        for (var step = 0; step < 4; step++)
        {
            var stepped = fight.Step(ShipInput.None, WeaponInput.None, Parameters, TestArenas.Open, Step);
            fight = stepped.Fight;
            hits.AddRange(stepped.ShipHits);
        }

        Assert.Equal(5, Assert.Single(hits).Damage);
        Assert.Equal(ShipAttack.OwnRounds, Assert.Single(fight.Damage.Entries).Source.Attack);
        Assert.Empty(fight.Rounds);
        Assert.Empty(fight.HostileRounds);
        Assert.Equal(Guard.Hull, fight.Targets[0].Hull);
    }

    [Theory]
    [InlineData("\"rimAngle\": 0.44", "\"rimAngle\": -0.1", "'thrower.mirror.rimAngle' must be zero or a positive number")]
    [InlineData("\"rimAngle\": 0.44", "\"rimAngle\": 1.6", "'thrower.mirror.rimAngle' must be less than half of pi")]
    [InlineData("\"roundSeconds\": 1.3", "\"roundSeconds\": 0", "'thrower.mirror.roundSeconds' must be a positive number")]
    public void A_bad_mirror_in_the_data_is_refused(string good, string bad, string expected)
    {
        var files = GameDataFiles.Folder("enemies").Select(file => file with { Text = file.Text.Replace(good, bad) }).ToList();

        Assert.Contains(expected, EnemyCatalog.Parse(files).Error);
    }
}
