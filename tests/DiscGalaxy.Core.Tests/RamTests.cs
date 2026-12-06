using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/>'s ram (10 damage) against the test ship (diamond hull, 100 hull points, shield
/// ring 15 px, 2 energy per damage): in a bump, and in whole fight steps at 60 per second.
/// </summary>
public class RamTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipParameters Ship = TestShipParameters.Default;

    private static readonly ShipState ShipAtOrigin = new(Vec2.Zero, Vec2.Zero, 0);

    /// <summary>The raider's diamond 15 px east of the ship's, nose on it, overlapping by 5 px.</summary>
    private static TargetBump Bump(RaidPhase phase)
    {
        var raider = TestEnemies.RaiderAt(new Vec2(15, 0), Math.PI, new Vec2(-300, 0), new RaidState(phase, 0.2));
        return TargetCollisions.Bump(ShipAtOrigin, TestHulls.Shape(TestHulls.Diamond), [raider], TestArenas.Open);
    }

    /// <summary>Rushing, the bump is a ram: 10 damage, and the rush turns into a retreat; holding, it is only a bump.</summary>
    [Theory]
    [InlineData(RaidPhase.Rush, 1, RaidPhase.Retreat)]
    [InlineData(RaidPhase.Hold, 0, RaidPhase.Hold)]
    [InlineData(RaidPhase.Retreat, 0, RaidPhase.Retreat)]
    public void Only_a_rushing_raider_rams_and_then_retreats(RaidPhase phase, int rams, RaidPhase after)
    {
        var bump = Bump(phase);

        Assert.Equal(rams, bump.Rams.Count);
        Assert.All(bump.Rams, ram => Assert.Equal(10, ram.Damage));
        Assert.Equal(after, ((Enemy)bump.Targets[0]).Raid.Phase);
        Assert.True(bump.Ship.Velocity.X < 0, $"{bump.Ship.Velocity}");
    }

    /// <summary>
    /// The ram meets the hull with the shield down, at the raider's hull point nearest the ship (5, 0); with the shield
    /// up the bar pays 2 energy per damage and the hit shows on the ring, 15 px toward the ram.
    /// </summary>
    [Theory]
    [InlineData(false, 90, 100, 5)]
    [InlineData(true, 100, 80, 15)]
    public void A_ram_strikes_the_ship_like_a_round(bool shieldUp, double hull, double energy, double hitX)
    {
        var ship = Core.Ship.Start(Ship) with { Shield = new HeldSystem(shieldUp, false) };

        var rammed = Ramming.Strike(ship, [new RamHit(new Vec2(5, 0), 10)], Ship.Shield);

        Assert.Equal(hull, rammed.Ship.Hull, 9);
        Assert.Equal(energy, rammed.Ship.Energy.Amount, 9);
        var hit = Assert.Single(rammed.Hits);
        Assert.Equal(new Vec2(hitX, 0), hit.Position);
        Assert.Equal(shieldUp, hit.IsShielded);
    }

    /// <summary>
    /// A raider 350 px off a still ship: within 12 s it holds, signals (the nose glows before every ram), rushes and rams
    /// it at least twice, each time for 10, retreating in between.
    /// </summary>
    [Fact]
    public void A_raider_rams_a_still_ship_again_and_again_after_a_signal()
    {
        var fight = Fight.Start(Ship, [TestWeapons.Cannon], [Enemy.Start(TestEnemies.Raider, new Vec2(-350, 0))]);
        var rams = new List<ShipHit>();
        var signaled = 0;
        var retreated = false;

        for (var step = 0; step < 12 * 60; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Ship, TestArenas.Open, Step);
            fight = next.Fight;
            var raider = (Enemy)fight.Targets[0];
            signaled += raider.Raid is { Phase: RaidPhase.Signal, Seconds: 0 } ? 1 : 0;
            retreated |= rams.Count > 0 && raider.Raid.Phase == RaidPhase.Retreat;
            rams.AddRange(next.ShipHits);
            Assert.True(signaled >= rams.Count, $"A ram at step {step} came without a signal.");
        }

        Assert.True(rams.Count >= 2, $"{rams.Count} rams");
        Assert.All(rams, ram => Assert.Equal(10, ram.Damage));
        Assert.Equal(Ship.HullPoints - (10 * rams.Count), fight.Ship.Hull, 9);
        Assert.True(retreated);
    }
}
