using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Raider"/>'s strike (10 damage, the ship's hull within 30 px of its center) against the
/// test ship (diamond hull reaching 10 px along +X, 100 hull points, shield ring 15 px, 2 energy per damage): one
/// step's strikes, and whole fight steps at 60 per second.
/// </summary>
public class StrikeTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipParameters Ship = TestShipParameters.Default;

    private static readonly Polygon Hull = TestHulls.Shape(TestHulls.Diamond);

    /// <summary>The raider on the X axis east of the ship at the origin, nose on it, in the phase.</summary>
    private static Enemy RaiderEast(double x, string phase)
    {
        return TestEnemies.RaiderAt(new Vec2(x, 0), Math.PI, new Vec2(-300, 0), TestEnemies.InRaidPhase(phase, 0.2));
    }

    private static StrikesResolved Resolve(Enemy raider, bool shieldUp = false)
    {
        var ship = Core.Ship.Start(Ship) with { Shield = new HeldSystem(shieldUp, false) };
        return Striking.Resolve(ship, Hull, [raider], Ship.Shield, TestArenas.Open, 0);
    }

    /// <summary>
    /// Rushing, it strikes once the ship's hull (its nose at x = 10) is within 30 px of its center, and the rush turns
    /// into a retreat; farther off, or holding or retreating, nothing happens.
    /// </summary>
    [Theory]
    [InlineData("rush", 35, 1, "retreat")]
    [InlineData("rush", 40, 1, "retreat")]
    [InlineData("rush", 45, 0, "rush")]
    [InlineData("hold", 35, 0, "hold")]
    [InlineData("signal", 35, 0, "signal")]
    [InlineData("retreat", 35, 0, "retreat")]
    public void Only_a_rushing_raider_within_its_strike_radius_strikes_and_then_retreats(string phase, double x, int strikes, string after)
    {
        var resolved = Resolve(RaiderEast(x, phase));

        Assert.Equal(strikes, resolved.Hits.Count);
        Assert.Equal(strikes, resolved.Strikers.Count);
        Assert.Equal(after, ((Enemy)resolved.Targets[0]).CurrentPhase?.Name);
    }

    /// <summary>A broken raider and an enemy without a rush never strike.</summary>
    [Fact]
    public void A_broken_raider_or_a_fighter_does_not_strike()
    {
        var broken = RaiderEast(35, "rush") with { Hull = 0 };
        var fighter = TestEnemies.At(new Vec2(-35, 0), 0);
        var ship = Core.Ship.Start(Ship);

        var resolved = Striking.Resolve(ship, Hull, [broken, fighter], Ship.Shield, TestArenas.Open, 0);

        Assert.Empty(resolved.Hits);
        Assert.Equal(ship.Hull, resolved.Ship.Hull);
    }

    /// <summary>
    /// With the shield down the strike meets the hull at its point nearest the raider (10, 0); with the shield up the
    /// bar pays 2 energy per damage and the hit shows on the ring, 15 px toward the raider.
    /// </summary>
    [Theory]
    [InlineData(false, 90, 100, 10)]
    [InlineData(true, 100, 80, 15)]
    public void A_strike_hits_the_ship_like_a_round(bool shieldUp, double hull, double energy, double hitX)
    {
        var resolved = Resolve(RaiderEast(35, "rush"), shieldUp);

        Assert.Equal(hull, resolved.Ship.Hull, 9);
        Assert.Equal(energy, resolved.Ship.Energy.Amount, 9);
        var hit = Assert.Single(resolved.Hits);
        Assert.Equal(new Vec2(hitX, 0), hit.Position);
        Assert.Equal(shieldUp, hit.IsShielded);
        Assert.Equal([0], resolved.Strikers);
    }

    /// <summary>
    /// A raider 350 px off a still ship: within 12 s it holds, signals (the nose glows before every strike), rushes
    /// and strikes it at least twice, each time for 10 and before the hulls touch, retreating in between; the fight
    /// step names it as the striker.
    /// </summary>
    [Fact]
    public void A_raider_strikes_a_still_ship_again_and_again_after_a_signal()
    {
        var fight = Fight.Start(Ship, [TestWeapons.Cannon], [Enemy.Start(TestEnemies.Raider, new Vec2(-350, 0))]);
        var strikes = new List<ShipHit>();
        var signaled = 0;
        var retreated = false;

        for (var step = 0; step < 12 * 60; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Ship, TestArenas.Open, Step);
            fight = next.Fight;
            var raider = (Enemy)fight.Targets[0];
            signaled += raider.CurrentPhase?.Signal is not null && raider.Phase.Seconds == 0 ? 1 : 0;
            retreated |= strikes.Count > 0 && raider.CurrentPhase?.Retreat is not null;
            strikes.AddRange(next.ShipHits);
            Assert.Equal(next.ShipHits.Count, next.Strikers.Count);
            Assert.True(signaled >= strikes.Count, $"A strike at step {step} came without a signal: {signaled} signals, {strikes.Count} strikes, {raider.Phase}, at {raider.Position}.");
            Assert.True(next.ShipHits.Count == 0 || raider.Contact(fight.Ship.Motion, Ship.HullShape) is null, $"The strike at step {step} came only on contact.");
        }

        Assert.True(strikes.Count >= 2, $"{strikes.Count} strikes");
        Assert.All(strikes, strike => Assert.Equal(10, strike.Damage));
        Assert.Equal(Ship.HullPoints - (10 * strikes.Count), fight.Ship.Hull, 9);
        Assert.True(retreated);
    }
}
