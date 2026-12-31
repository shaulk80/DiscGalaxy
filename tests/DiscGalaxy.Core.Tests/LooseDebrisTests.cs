using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Debris that moves when it is bumped, shot or caught in a blast (decision 0069).</summary>
public class LooseDebrisTests
{
    private const double Step = 1.0 / 60;

    /// <summary>A piece of radius 20 is the largest loose one and as heavy as the ship; one of radius 10 weighs a quarter.</summary>
    private static readonly LooseRules Rules = new(Radius: 20, Mass: 1, Drag: 1, MaxSpeed: 500, Spin: 5, HitPush: 10, BlastPush: 100, BranchPush: 0.5);

    /// <summary>The same with heavy pieces up to radius 40: one of 40 weighs four ships, one of 30 two and a quarter.</summary>
    private static readonly LooseRules WithHeavy = Rules with { Heavy = new HeavyLooseRules(Radius: 40, Mass: 4) };

    private static readonly ShipParameters Ship = TestShipParameters.NoDrag;

    /// <summary>The rocks and the wall of <see cref="TestArenas.OneAsteroid"/>: radius 50 at (300, 0), the wall at 1000, bounce 0.5.</summary>
    private static ArenaLayout Arena(params LoosePiece[] pieces)
    {
        return TestArenas.OneAsteroid with { Loose = Rules, Adrift = pieces };
    }

    private static LoosePiece Piece(double x, double y, double radius = 10, Vec2 velocity = default)
    {
        return new LoosePiece(TestDebris.Lump, new Vec2(x, y), radius, 0, radius / 10, 1, velocity);
    }

    private static ArenaLayout HeavyArena(params LoosePiece[] pieces)
    {
        return Arena(pieces) with { Loose = WithHeavy };
    }

    private static LoosePiece Heavy(double x, double y, double radius, Vec2 velocity = default)
    {
        return Piece(x, y, radius, velocity) with { IsHeavy = true };
    }

    /// <summary>A long heavy piece across the ship's way, of radius 30: circles of radius 10, 20 above and 20 below its middle.</summary>
    private static LoosePiece Bar(double x, double y)
    {
        return new LoosePiece(TestDebris.Beam, new Vec2(x, y), 30, Math.PI / 2, 1, 1, IsHeavy: true);
    }

    private static ShipState Flying(double x, double speed)
    {
        return new ShipState(new Vec2(x, 0), new Vec2(speed, 0), 0);
    }

    private static LooseStep Stepped(ShipState ship, ArenaLayout arena, ShipParameters? parameters = null, params ITarget[] targets)
    {
        return LooseDebris.Step(ship, parameters ?? Ship, targets, arena, Step);
    }

    /// <summary>A ship far from everything the test looks at.</summary>
    private static readonly ShipState Away = new(new Vec2(-800, 0), Vec2.Zero, 0);

    [Fact]
    public void A_piece_lies_still_until_something_bumps_it()
    {
        var piece = Piece(0, 100);

        var after = Stepped(Away, Arena(piece));

        Assert.Equal([piece], after.Pieces);
        Assert.Equal(Away, after.Ship);
    }

    [Fact]
    public void A_moving_piece_turns_slows_down_and_comes_to_rest()
    {
        var piece = Piece(0, 100, velocity: new Vec2(100, 0));
        var arena = Arena(piece);

        var first = Stepped(Away, arena).Pieces[0];
        var last = first;
        for (var step = 0; step < 600; step++)
        {
            last = Stepped(Away, arena with { Adrift = [last] }).Pieces[0];
        }

        Assert.InRange(first.Velocity.X, 1, 99.9);
        Assert.True(first.Heading > 0);
        Assert.Equal(Vec2.Zero, last.Velocity);
        Assert.InRange(last.Position.X, 80, 105);
    }

    /// <summary>By mass shares with a bounce of 0.5: a piece as heavy as the ship takes 3/4 of its speed, a lighter one less, a heavier ship loses less.</summary>
    [Theory]
    [InlineData(20, 1, 0.25)]
    [InlineData(10, 1, 0.7)]
    [InlineData(20, 4, 0.7)]
    public void A_bump_sends_the_piece_off_and_slows_the_ship_by_mass(double radius, double shipMass, double speedKept)
    {
        const double Speed = 100;
        var ship = Flying(0, Speed);
        var arena = Arena(Piece(Ship.HullShape.Reach + radius - 1, 0, radius));

        var after = Stepped(ship, arena, Ship with { Mass = shipMass });

        Assert.Equal(Speed * speedKept, after.Ship.Velocity.X, 6);
        Assert.Equal(Speed * 0.5, after.Pieces[0].Velocity.X - after.Ship.Velocity.X, 6);
    }

    /// <summary>With the test's bounce of 0.5 a piece of four ships throws the ship back at a fifth of its speed and drifts off at 0.3 of it.</summary>
    [Fact]
    public void A_heavy_piece_stops_the_ship_and_drifts_off_slowly()
    {
        const double Speed = 100;
        var start = Flying(0, Speed);
        var piece = Heavy(Ship.HullShape.Reach + 39, 0, 40);

        var after = Stepped(start, HeavyArena(piece));

        Assert.Equal(-0.2 * Speed, after.Ship.Velocity.X, 6);
        Assert.Equal(0.3 * Speed, after.Pieces[0].Velocity.X, 6);
        Assert.Equal(-0.8, after.Ship.Position.X, 6);
        Assert.Equal(0.2, after.Pieces[0].Position.X - piece.Position.X, 6);
    }

    /// <summary>A heavy piece gets less than a light one's rest speed from a step of thrust, and must move all the same.</summary>
    [Fact]
    public void A_ship_that_keeps_its_thrust_on_pushes_a_heavy_piece_along()
    {
        var piece = Heavy(-500, 0, 40);
        var fight = Flown(piece, Flying(-500 - 41 - Ship.HullShape.Reach, 0), 180);

        Assert.True(fight.Loose[0].Position.X > piece.Position.X + 20, $"{fight.Loose[0]}");
    }

    [Fact]
    public void A_heavy_piece_pressed_against_a_rock_holds_the_ship_off()
    {
        var fight = Flown(Heavy(209, 0, 40), Flying(100, 0), 600);

        var hull = Ship.HullShape.Placed(fight.Ship.Motion.Position, fight.Ship.Motion.Heading);
        var piece = fight.Loose[0];
        Assert.InRange((hull.NearestPoint(piece.Position) - piece.Position).Length - piece.Radius, -1, 5);
        Assert.InRange(piece.Position.X, 200, 211);
    }

    private static Fight Flown(LoosePiece piece, ShipState start, int steps)
    {
        var fight = Fight.Start(Ship, [], [], loose: [piece]);
        fight = fight with { Ship = fight.Ship with { Motion = start } };
        for (var step = 0; step < steps; step++)
        {
            fight = fight.Step(ShipInput.None with { Thrust = 1 }, WeaponInput.None, Ship, HeavyArena(), Step).Fight;
        }

        return fight;
    }

    /// <summary>Hit from the left: at its lower end it turns against the clock, at its upper end with it, and through its middle there is nothing to hit.</summary>
    [Theory]
    [InlineData(20, 1)]
    [InlineData(-20, -1)]
    [InlineData(0, 0)]
    public void A_long_heavy_piece_is_bumped_by_its_own_shape_and_turns_as_it_is_hit(double middleBelowShip, int way)
    {
        var light = Piece(0, 0, 5, new Vec2(100, 0));

        var bar = Stepped(Away, HeavyArena(light, Bar(14, middleBelowShip))).Pieces[1];

        Assert.Equal(way != 0, bar.Velocity.X > 0);
        Assert.Equal(way, way == 0 ? 0 : Math.Sign(bar.TurnSpeed));
    }

    [Fact]
    public void A_light_piece_does_not_shove_a_heavy_one()
    {
        var after = Stepped(Away, HeavyArena(Piece(0, 100, 5, new Vec2(400, 0)), Heavy(44, 100, 40))).Pieces;

        Assert.InRange(after[1].Position.X, 44, 44.2);
        Assert.True(after[0].Velocity.X < 0);
    }

    [Fact]
    public void An_enemy_sweeps_a_piece_aside_and_a_broken_one_does_not()
    {
        var enemy = Enemy.Start(TestEnemies.Fighter, new Vec2(-300, 0)) with { Motion = new ShipState(new Vec2(-300, 0), new Vec2(100, 0), 0) };
        var arena = Arena(Piece(-300 + TestEnemies.Fighter.HullShape.Reach + 9, 0));

        var swept = Stepped(Away, arena, null, enemy);
        var broken = Stepped(Away, arena, null, enemy with { Hull = 0 });

        Assert.True(swept.Pieces[0].Velocity.X > 100);
        Assert.InRange(swept.Targets[0].Velocity.X, 50, 99);
        Assert.Equal(Vec2.Zero, broken.Pieces[0].Velocity);
    }

    [Fact]
    public void A_moving_piece_sets_another_one_moving()
    {
        var after = Stepped(Away, Arena(Piece(0, 100, velocity: new Vec2(120, 0)), Piece(19, 100))).Pieces;

        Assert.True(after[1].Velocity.X > after[0].Velocity.X);
        Assert.True(after[1].Velocity.X > 50);
    }

    [Theory]
    [InlineData(239, 0, 1, 0)]
    [InlineData(-989, 0, -1, 0)]
    public void A_piece_bounces_off_fixed_debris_and_the_wall(double x, double y, double alongX, double alongY)
    {
        var way = new Vec2(alongX, alongY);

        var after = Stepped(new ShipState(new Vec2(0, 500), Vec2.Zero, 0), Arena(Piece(x, y, velocity: way * 300))).Pieces[0];

        Assert.True(after.Velocity.Dot(way) < 0, $"{after}");
        Assert.True((after.Position - new Vec2(300, 0)).Length >= 60 - 1e-6);
        Assert.True(after.Position.Length <= 990 + 1e-6);
    }

    /// <summary>A piece between the ship and the rock gives no hold: a ship that keeps its thrust on gets to the rock all the same.</summary>
    [Fact]
    public void A_ship_does_not_hang_on_a_piece_pressed_against_a_rock()
    {
        var input = ShipInput.None with { Thrust = 1 };
        var rock = TestArenas.OneAsteroid.Asteroids[0].Shape;
        var fight = Fight.Start(Ship, [], [], loose: [Piece(238, 0)]);
        fight = fight with { Ship = fight.Ship with { Motion = Flying(200, 0) } };
        var nearest = double.MaxValue;
        for (var step = 0; step < 900; step++)
        {
            fight = fight.Step(input, WeaponInput.None, Ship, Arena(), Step).Fight;
            var hull = Ship.HullShape.Placed(fight.Ship.Motion.Position, fight.Ship.Motion.Heading);
            nearest = Math.Min(nearest, (hull.NearestPoint(rock.Center) - rock.Center).Length - rock.Radius);
        }

        Assert.InRange(nearest, -0.01, 0.5);
    }

    [Theory]
    [InlineData(20, 50)]
    [InlineData(10, 200)]
    [InlineData(5, 500)]
    public void A_hit_pushes_the_piece_it_stopped_on_a_light_one_harder_up_to_the_top_speed(double radius, double speed)
    {
        LoosePiece[] pieces = [Piece(0, 0, radius), Piece(100, 0)];
        var hit = new ShotHit(new Vec2(-radius, 0), HitTarget.Asteroid, null, false, WeaponKind.Cannon, 5);

        var after = LooseDebris.Struck(pieces, Rules, [hit], []);

        Assert.Equal(speed, after[0].Velocity.X, 6);
        Assert.Equal(pieces[1], after[1]);
    }

    [Theory]
    [InlineData(HitTarget.Asteroid, 50)]
    [InlineData(HitTarget.Target, 10)]
    public void A_hit_on_something_else_moves_no_piece(HitTarget target, double away)
    {
        LoosePiece[] pieces = [Piece(0, 0)];
        var hit = new ShotHit(new Vec2(-away, 0), target, null, false, WeaponKind.Cannon, 5);

        Assert.Equal(pieces, LooseDebris.Struck(pieces, Rules, [hit], []));
    }

    [Theory]
    [InlineData(20, 100)]
    [InlineData(70, 50)]
    [InlineData(120, 0)]
    public void A_blast_pushes_pieces_away_less_toward_its_edge(double distance, double speed)
    {
        var after = LooseDebris.Struck([Piece(distance, 0, 20)], Rules, [], [new Blast(Vec2.Zero, 100)]);

        Assert.Equal(speed, after[0].Velocity.X, 6);
    }

    /// <summary>A branch of radius 40 at (0, 0) that flies along X; the piece of radius 10 lies ahead of it, beside it, behind it or clear of it.</summary>
    [Theory]
    [InlineData(45, 0, 200, 50, 100, 0)]
    [InlineData(0, 45, 200, 0, 0, 50)]
    [InlineData(-45, 0, 200, -50, 0, 0)]
    [InlineData(45, 0, 0, 50, 0, 0)]
    [InlineData(51, 0, 200, 51, 0, 0)]
    public void A_branch_sweeps_a_light_piece_out_of_its_way(double x, double y, double branchSpeed, double sweptX, double speed, double sweptY)
    {
        var after = LooseDebris.Swept([Piece(x, y)], [new BranchSweep(new Circle(Vec2.Zero, 40), new Vec2(branchSpeed, 0))], Arena())[0];

        Assert.Equal(sweptX, after.Position.X, 6);
        Assert.Equal(sweptY, after.Position.Y, 6);
        Assert.Equal(speed, after.Velocity.X, 6);
        Assert.Equal(0, after.Velocity.Y, 6);
    }

    [Fact]
    public void A_branch_does_not_move_a_heavy_piece()
    {
        LoosePiece[] pieces = [Heavy(45, 0, 30)];

        Assert.Equal(pieces, LooseDebris.Swept(pieces, [new BranchSweep(new Circle(Vec2.Zero, 40), new Vec2(200, 0))], HeavyArena()));
    }

    /// <summary>In a fight the branch flies as if the bits on its way were not there, and they are gone from it.</summary>
    [Fact]
    public void Light_pieces_do_not_change_the_flight_of_a_branch()
    {
        LoosePiece[] bits = [Piece(-740, 125), Piece(-710, 95), Piece(-680, 110)];

        var free = WithBranch([]);
        var littered = WithBranch(bits);

        Assert.Equal(free.HostileBranches, littered.HostileBranches);
        Assert.NotEmpty(littered.HostileBranches);
        Assert.All(littered.Loose.Zip(bits), pair => Assert.True((pair.First.Position - pair.Second.Position).Length > 10, $"{pair.First}"));
    }

    private static Fight WithBranch(LoosePiece[] pieces)
    {
        var fight = Fight.Start(Ship, [], [TestEnemies.VergerAt(new Vec2(-900, 100))], loose: pieces) with { HostileBranches = [TestEnemies.BranchAt(new Vec2(-800, 100), new Vec2(1, 0))] };
        for (var step = 0; step < 40; step++)
        {
            fight = fight.Step(ShipInput.None, WeaponInput.None, Ship, Arena(), Step).Fight;
        }

        return fight;
    }

    /// <summary>In a fight a round of the ship stops on the piece and knocks it away.</summary>
    [Fact]
    public void A_round_stops_on_a_piece_and_moves_it()
    {
        var fight = Fight.Start(Ship, [TestWeapons.Cannon], [], loose: [Piece(100, 0, 20)]);
        var hits = new List<ShotHit>();
        for (var step = 0; step < 60; step++)
        {
            var next = fight.Step(ShipInput.None, new WeaponInput(step == 0, new Vec2(500, 0)), Ship, Arena(), Step);
            hits.AddRange(next.Hits);
            fight = next.Fight;
        }

        Assert.Equal(HitTarget.Asteroid, Assert.Single(hits).Target);
        Assert.True(fight.Loose[0].Position.X > 100);
        Assert.Empty(fight.Rounds);
    }
}
