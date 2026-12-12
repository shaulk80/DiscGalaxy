using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The damage a fight counts by source as it steps (60 steps a second, the test ship at the origin), and its report
/// for the result screen.
/// </summary>
public class FightReportTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static Fight Run(Fight fight, ArenaLayout arena, double seconds, bool shield = false)
    {
        for (var step = 0; step < Math.Round(seconds / Step); step++)
        {
            fight = fight.Step(ShipInput.None with { Shield = shield }, WeaponInput.None, Parameters, arena, Step).Fight;
        }

        return fight;
    }

    /// <summary>The turret 200 px east hits once for 10 within 1.5 s: on the hull, or on the raised shield.</summary>
    [Theory]
    [InlineData(false, 0.0, 10.0)]
    [InlineData(true, 10.0, 0.0)]
    public void A_turrets_round_counts_for_the_practice_turrets_gun(bool shield, double expectedShield, double expectedHull)
    {
        var arena = TestArenas.Open with { Drones = [new DronePlacement(200, 0, 10, 50, Gun: TestGuns.Gun)] };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], TestArenas.Targets(arena));

        var after = Run(fight, arena, 1.5, shield);

        var source = new DamageSource(RosterShip.Turret, null, ShipAttack.Gun);
        Assert.Equal([new DamageEntry(source, expectedShield, expectedHull)], after.Damage.Entries);
    }

    /// <summary>A raider 350 px off a still ship strikes it at least twice in 12 s; every strike counts for the raider's strike.</summary>
    [Fact]
    public void A_raiders_strikes_count_for_its_kind_and_its_strike()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], [Enemy.Start(TestEnemies.Raider, new Vec2(-350, 0))]);

        var after = Run(fight, TestArenas.Open, 12);

        var entry = Assert.Single(after.Damage.Entries);
        Assert.Equal(new DamageSource(RosterShip.Enemy, TestEnemies.Raider, ShipAttack.Strike), entry.Source);
        Assert.Equal(Parameters.HullPoints - after.Ship.Hull, entry.Hull, 6);
        Assert.True(entry.Hull >= 20, $"{entry.Hull} hull taken");
    }

    /// <summary>
    /// A fight 42 s in, one of two fighters broken, a fighter's round that destroyed the ship counted: the report
    /// names the killing blow only on a loss.
    /// </summary>
    [Theory]
    [InlineData(FightOutcome.Lost, true)]
    [InlineData(FightOutcome.Fled, false)]
    [InlineData(FightOutcome.Won, false)]
    public void The_report_gives_the_time_the_kills_the_damage_and_on_a_loss_the_killing_blow(FightOutcome outcome, bool namesKillingBlow)
    {
        var source = new DamageSource(RosterShip.Enemy, TestEnemies.Fighter, ShipAttack.Gun);
        var damage = DamageTaken.None.Add(new ShipHit(Vec2.Zero, 120, 20, 100, true, source));
        var fighters = new List<ITarget> { TestEnemies.At(new Vec2(300, 0), 0), TestEnemies.At(new Vec2(-300, 0), 0).Damaged(100) };
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], fighters) with { Seconds = 42, Damage = damage };

        var report = fight.Report(outcome);

        Assert.Equal(new FightReport(outcome, 42, 1, 2, report.Damage, namesKillingBlow ? source : null), report);
        Assert.Equal([new DamageEntry(source, 20, 100)], report.Damage);
    }
}
