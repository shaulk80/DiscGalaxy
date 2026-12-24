using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Reflect, the fast hull's signature system (decision 0035). The test Reflect costs 20 energy, runs 0.5 s and cools
/// down 2 s; a round that meets the shield's ring (15 px) while it runs flies back at twice its damage and 1.5 times
/// its speed for 1 s. The ship is the test diamond at the origin; hostile rounds of 10 damage fly west at 500 px/s.
/// </summary>
public class ReflectTests
{
    private const double Step = 0.1;

    private static readonly SignatureParameters Reflect = new(
        SignatureKind.Reflect, "Reflect", Energy: 20, Seconds: 0.5, Cooldown: 2, Reflect: new ReflectParameters(DamageFactor: 2, SpeedFactor: 1.5, RoundSeconds: 1));

    private static readonly ShipParameters Reflector = TestShipParameters.Default with { Signature = Reflect };

    /// <summary>The ship at the origin with Reflect running for 0.3 s more.</summary>
    private static readonly Ship Reflecting = Ship.Start(Reflector) with { Signature = new Signature(0.3, 0, 1.7, false) };

    /// <summary>A still drone 200 px east, target 0, as the shooter.</summary>
    private static readonly ITarget EastDrone = Drone.Start(new DronePlacement(200, 0, 10, 50));

    private static Round FromEast(int? shooter = 0)
    {
        return new Round(new Vec2(30, 0), new Vec2(-500, 0), 1, 10, null, shooter);
    }

    private static HostileFireResolved Fly(Ship ship, IReadOnlyList<ITarget> targets, params Round[] rounds)
    {
        return HostileFire.Step(ship, Vec2.Zero, targets, rounds, Reflector, TestArenas.Open, Step);
    }

    [Fact]
    public void A_press_pays_for_Reflect_and_it_reflects_while_it_runs()
    {
        var stepped = Ship.Start(Reflector).Step(ShipInput.None with { Signature = true }, Reflector, TestArenas.Open, Step);

        Assert.Equal(81, stepped.Energy.Amount, 9);
        Assert.Equal(Reflect.Reflect, stepped.Signature.Reflecting(Reflect));
    }

    [Theory]
    [InlineData(SignatureKind.Reflect, 0.0, false)]
    [InlineData(SignatureKind.Reflect, 0.2, true)]
    [InlineData(SignatureKind.Ram, 0.2, false)]
    public void Only_a_running_Reflect_reflects(SignatureKind kind, double running, bool expected)
    {
        var parameters = Reflect with { Kind = kind, Ram = new RamParameters(600, 30, 0.5) };

        var reflecting = Signature.Ready with { Running = running };

        Assert.Equal(expected, reflecting.Reflecting(parameters) is not null);
    }

    [Fact]
    public void A_round_that_meets_the_ring_flies_back_at_its_shooter_and_the_ship_takes_nothing()
    {
        var resolved = Fly(Reflecting, [EastDrone], FromEast());

        Assert.Empty(resolved.ShipHits);
        Assert.Empty(resolved.Rounds);
        Assert.Equal(Reflecting.Hull, resolved.Ship.Hull);
        Assert.Equal(Reflecting.Energy, resolved.Ship.Energy);
        var back = Assert.Single(resolved.Reflected);
        Assert.Equal(15, back.Position.X, 6);
        Assert.Equal(0, back.Position.Y, 6);
        Assert.Equal(750, back.Velocity.X, 6);
        Assert.Equal(0, back.Velocity.Y, 6);
        Assert.Equal(new Round(back.Position, back.Velocity, 1, 20, null, 0), back);
        Assert.Equal(new RoundReflected(back.Position, 0, 20), Assert.Single(resolved.Reflections));
    }

    /// <summary>A round a target's branch sent back (decision 0058) is as fast and as strong as before, so it does not grow each time it flies between the two.</summary>
    [Fact]
    public void A_round_a_branch_sent_back_does_not_grow()
    {
        var back = Assert.Single(Fly(Reflecting, [EastDrone], FromEast() with { IsMirrored = true }).Reflected);

        Assert.Equal(500, back.Velocity.X, 6);
        Assert.Equal(10, back.Damage);
        Assert.True(back.IsMirrored);
        Assert.Null(back.Source);
    }

    /// <summary>A thrown branch, 20 px to its rim, comes to the ring (decision 0058): on its way out it turns home, on its way back it flies on; the ship takes nothing.</summary>
    [Theory]
    [InlineData(BranchLeg.Out, 90)]
    [InlineData(BranchLeg.Hang, 30)]
    [InlineData(BranchLeg.Back, 10)]
    public void A_thrown_branch_that_meets_the_ring_flies_home_and_the_ship_takes_nothing(BranchLeg leg, double x)
    {
        var branch = TestEnemies.BranchAt(new Vec2(x, 0), new Vec2(-1, 0), leg, 0.1);

        var resolved = HostileBranchFlight.Step(Reflecting, [branch], [TestEnemies.VergerAt(new Vec2(300, 0))], Reflector, TestArenas.Open, Step);

        Assert.Empty(resolved.ShipHits);
        Assert.Equal(Reflecting, resolved.Ship);
        var met = Assert.Single(resolved.Reflections);
        Assert.Equal(15, met.Position.X, 6);
        Assert.Equal(new RoundReflected(met.Position, 0, 10), met);
        Assert.Equal(BranchLeg.Back, Assert.Single(resolved.Branches).Leg);
    }

    [Fact]
    public void Reflect_takes_nothing_from_the_bar_even_with_the_shield_raised()
    {
        var shielded = Reflecting with { Shield = new Shield(true) };

        var resolved = Fly(shielded, [EastDrone], FromEast());

        Assert.Empty(resolved.ShipHits);
        Assert.Single(resolved.Reflected);
        Assert.Equal(shielded.Energy, resolved.Ship.Energy);
    }

    [Fact]
    public void Without_Reflect_running_the_round_strikes_the_hull()
    {
        var cooling = Reflecting with { Signature = new Signature(0, 0, 1, false) };

        var resolved = Fly(cooling, [EastDrone], FromEast());

        Assert.Equal(90, resolved.Ship.Hull);
        Assert.Empty(resolved.Reflected);
        Assert.Empty(resolved.Reflections);
    }

    /// <summary>
    /// A shooter 200 px south of where the round meets the ring, round from the east: a known shooter that is not
    /// broken draws the round back toward it; a broken or unknown one sends it back the way it came.
    /// </summary>
    [Theory]
    [InlineData(0, false, 0, 750)]
    [InlineData(0, true, 750, 0)]
    [InlineData(null, false, 750, 0)]
    [InlineData(5, false, 750, 0)]
    public void The_round_flies_at_its_shooter_or_back_the_way_it_came(int? shooter, bool broken, double expectedX, double expectedY)
    {
        var south = Drone.Start(new DronePlacement(15, 200, 10, 50));
        ITarget target = broken ? south.Damaged(50) : south;

        var resolved = Fly(Reflecting, [target], FromEast(shooter));

        var back = Assert.Single(resolved.Reflected);
        Assert.Equal(expectedX, back.Velocity.X, 6);
        Assert.Equal(expectedY, back.Velocity.Y, 6);
    }

    [Fact]
    public void The_round_leads_a_moving_shooter()
    {
        // From (15, 0) to the shooter at (300, 0) takes 285 / 750 = 0.38 s, in which it moves 38 px south.
        var shooter = new Enemy(TestEnemies.Fighter, new ShipState(new Vec2(300, 0), new Vec2(0, 100), Math.PI), TestEnemies.Fighter.HullPoints);

        var resolved = Fly(Reflecting, [shooter], FromEast());

        var back = Assert.Single(resolved.Reflected);
        Assert.Equal(Math.Atan2(38, 285), back.Velocity.Angle, 6);
        Assert.Equal(750, back.Velocity.Length, 6);
    }

    /// <summary>A reflected round of 10 damage from 200 px ahead of the test gunship (target 0) passes its own shooter's front shield only.</summary>
    [Theory]
    [InlineData(0, HitTarget.Target, 90)]
    [InlineData(1, HitTarget.Shield, 100)]
    [InlineData(null, HitTarget.Shield, 100)]
    public void A_reflected_round_passes_its_own_shooters_shield(int? shooter, HitTarget expected, double hull)
    {
        var round = new Round(new Vec2(200, 0), new Vec2(-3000, 0), 1, 10, null, shooter);

        var resolved = RoundFlight.Step([round], [TestEnemies.GunshipAtOrigin()], TestArenas.Open, Step);

        Assert.Equal(expected, Assert.Single(resolved.Hits).Target);
        Assert.Equal(hull, resolved.Targets[0].Hull);
    }

    [Fact]
    public void In_a_fight_a_turrets_round_reflected_breaks_into_its_hull()
    {
        // The turret 200 px east fires 0.05 s after the start; F goes down as its round appears, 0.37 s before it meets the ring.
        const double frame = 1.0 / 60;
        var turret = Drone.Start(new DronePlacement(200, 0, 10, 50, Gun: TestGuns.Gun with { WindUp = 0.05 }));
        var fight = Fight.Start(Reflector, [TestWeapons.Cannon, TestWeapons.Cannon], [turret]);
        var reflections = new List<RoundReflected>();
        for (var step = 0; step < 60; step++)
        {
            var input = ShipInput.None with { Signature = fight.HostileRounds.Count > 0 };
            var next = fight.Step(input, WeaponInput.None, Reflector, TestArenas.Open, frame);
            reflections.AddRange(next.Reflections);
            fight = next.Fight;
        }

        Assert.Single(reflections);
        Assert.Equal(100, fight.Ship.Hull);
        Assert.Equal(30, fight.Targets[0].Hull);
        Assert.Empty(fight.Rounds);
    }
}
