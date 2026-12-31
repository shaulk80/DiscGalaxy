using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Ram, the heavy hull's signature system (decision 0034). The test Ram costs 30 energy, runs 0.5 s and cools down 2 s;
/// it sends the ship at the aim point at 600 px/s and deals 30 damage to a target whose center lies within 0.5 rad of
/// the direction of flight (of the nose at rest) when the hull touches it. The ship is the test diamond (reach 10)
/// without drag, nose east.
/// </summary>
public class RamTests
{
    private const double Step = 0.25;

    private static readonly SignatureParameters Ram = new(
        SignatureKind.Ram, "Ram", Energy: 30, Seconds: 0.5, Cooldown: 2, Ram: new RamParameters(Speed: 600, Damage: 30, HalfAngle: 0.5));

    private static readonly ShipParameters Rammer = TestShipParameters.NoDrag with { Signature = Ram };

    /// <summary>The ship at the origin, nose east, with Ram running for 0.25 s more.</summary>
    private static readonly Ship Ramming = Ship.Start(Rammer) with { Signature = new Signature(0.25, 0, 1.75, false) };

    /// <summary>The ship starts at the origin; a moving one loses what it had across the line to the aim point.</summary>
    [Theory]
    [InlineData(0, 100, 0, 0, 0, 600)]
    [InlineData(-100, 0, 0, 0, -600, 0)]
    [InlineData(0, 100, 300, 0, 0, 600)]
    [InlineData(0, 100, 0, 800, 0, 800)]
    [InlineData(0, 0, 0, 0, 600, 0)]
    public void A_press_pays_for_the_lunge_and_sends_the_ship_at_the_aim_point_whatever_its_nose(double aimX, double aimY, double vx, double vy, double expectedX, double expectedY)
    {
        var ship = Ship.Start(Rammer) with { Motion = new ShipState(Vec2.Zero, new Vec2(vx, vy), 0) };

        var stepped = ship.Step(ShipInput.None with { Signature = true }, Rammer, TestArenas.Open, Step, new Vec2(aimX, aimY));

        Assert.Equal(expectedX, stepped.Motion.Velocity.X, 9);
        Assert.Equal(expectedY, stepped.Motion.Velocity.Y, 9);
        Assert.Equal(72.5, stepped.Energy.Amount, 9);
        Assert.True(stepped.IsRamming(Rammer));
    }

    [Theory]
    [InlineData(0.5, 600)]
    [InlineData(0, 575)]
    public void The_lunge_keeps_its_speed_while_it_runs_and_fades_as_the_afterburners_after(double running, double expected)
    {
        var ship = Ship.Start(Rammer) with
        {
            Motion = new ShipState(Vec2.Zero, new Vec2(600, 0), 0),
            Signature = new Signature(running, 0, 1, false),
        };

        var stepped = ship.Step(ShipInput.None, Rammer, TestArenas.Open, Step);

        Assert.Equal(expected, stepped.Motion.Velocity.X, 9);
    }

    [Fact]
    public void Another_signature_kind_gives_no_kick()
    {
        var overcharged = TestShipParameters.NoDrag with
        {
            Signature = new SignatureParameters(SignatureKind.Overcharge, "Overcharge", 25, 0.5, 2, new OverchargeParameters(3, 0.5)),
        };

        var stepped = Ship.Start(overcharged).Step(ShipInput.None with { Signature = true }, overcharged, TestArenas.Open, Step);

        Assert.Equal(Vec2.Zero, stepped.Motion.Velocity);
        Assert.False(stepped.IsRamming(overcharged));
    }

    /// <summary>A fighter (diamond, reach 10, 20 hull points) 12 px from the ship's center overlaps its hull from any side.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(0.45, true)]
    [InlineData(-0.45, true)]
    [InlineData(0.8, false)]
    [InlineData(Math.PI, false)]
    public void The_ram_hits_a_touching_target_ahead_and_only_ahead(double angle, bool expected)
    {
        ITarget[] targets = [TestEnemies.At(Vec2.FromAngle(angle) * 12, Math.PI)];

        var resolved = Core.Ramming.Resolve(Ramming, Rammer, targets);

        Assert.Equal(expected, resolved.Hits.Count == 1);
        Assert.Equal(expected, resolved.Targets[0].IsBroken);
        Assert.Equal(!expected, resolved.Ship.Signature.IsRunning);
        Assert.Equal(1.75, resolved.Ship.Signature.Cooldown);
    }

    /// <summary>The ship flies north (+Y) with its nose east: a fighter 12 px north is ahead of the ram, one east is not.</summary>
    [Theory]
    [InlineData(Math.PI / 2, true)]
    [InlineData(0, false)]
    public void The_ram_faces_the_direction_of_flight_not_the_nose(double angle, bool expected)
    {
        var flying = Ramming with { Motion = new ShipState(Vec2.Zero, new Vec2(0, 600), 0) };
        ITarget[] targets = [TestEnemies.At(Vec2.FromAngle(angle) * 12, Math.PI)];

        var resolved = Core.Ramming.Resolve(flying, Rammer, targets);

        Assert.Equal(expected, resolved.Hits.Count == 1);
    }

    [Theory]
    [InlineData(40, true)]
    [InlineData(15, false)]
    public void A_target_out_of_touch_or_a_ship_that_does_not_ram_is_left_alone(double distance, bool ramming)
    {
        var ship = ramming ? Ramming : Ship.Start(Rammer);
        ITarget[] targets = [TestEnemies.At(new Vec2(distance, 0), Math.PI)];

        var resolved = Core.Ramming.Resolve(ship, Rammer, targets);

        Assert.Empty(resolved.Hits);
        Assert.Same(targets, resolved.Targets);
        Assert.Equal(ship, resolved.Ship);
    }

    /// <summary>
    /// The test gunship (a box 80 by 40, shielded within 1 rad of its nose) 49 px ahead: its short side at x = 9 meets
    /// the ship's nose at x = 10, the ship at rest. Facing the ship, its shield takes the ram; facing away, its open back takes 30.
    /// </summary>
    [Theory]
    [InlineData(Math.PI, true, 100)]
    [InlineData(0, false, 70)]
    public void A_shield_takes_the_ram_without_damage_and_the_ram_stops_all_the_same(double heading, bool shielded, double hull)
    {
        ITarget[] targets = [new Enemy(TestEnemies.Gunship, new ShipState(new Vec2(49, 0), Vec2.Zero, heading), TestEnemies.Gunship.HullPoints)];

        var resolved = Core.Ramming.Resolve(Ramming, Rammer, targets);

        var hit = Assert.Single(resolved.Hits);
        Assert.Equal(new BodyHit(new Vec2(9, 0), 0, shielded, false, 30), hit);
        Assert.Equal(hull, resolved.Targets[0].Hull, 9);
        Assert.False(resolved.Ship.Signature.IsRunning);
    }

    /// <summary>
    /// The fighter is 60 px off the ship's flank (nose east, fighter south) with the mouse on it: at the game's 60 steps
    /// a second the lunge covers 10 px a step and meets it in the fifth.
    /// </summary>
    [Fact]
    public void Ramming_a_fighter_off_the_flank_in_a_fight_breaks_it_and_the_ship_takes_no_damage()
    {
        var fighterAt = new Vec2(0, 60);
        var fight = Fight.Start(Rammer, [TestWeapons.Cannon, TestWeapons.Cannon], [TestEnemies.At(fighterAt, -Math.PI / 2)]);
        var cues = new List<CueKind>();
        var rams = new List<BodyHit>();
        for (var frame = 0; frame < 10; frame++)
        {
            var step = fight.Step(ShipInput.None with { Signature = frame == 0 }, new WeaponInput(false, fighterAt), Rammer, TestArenas.Open, 1.0 / 60);
            fight = step.Fight;
            cues.AddRange(step.Cues.Select(cue => cue.Kind));
            rams.AddRange(step.Rams);
        }

        var hit = Assert.Single(rams);
        Assert.True(hit.BrokeTarget);
        Assert.Equal([CueKind.RamStart], cues);
        Assert.Equal(FightOutcome.Won, fight.Outcome);
        Assert.Equal(Rammer.HullPoints, fight.Ship.Hull);
        Assert.Equal(SignaturePhase.Cooling, fight.Ship.Signature.Phase);
    }
}
