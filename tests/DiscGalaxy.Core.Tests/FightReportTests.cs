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
    /// A fight 42 s in, one of two fighters broken (both for a win), a fighter's round that took 100 hull points
    /// counted, then decided each way: the report names the killing blow only when the hull is gone.
    /// </summary>
    [Theory]
    [InlineData(FightOutcome.Lost, 1, true)]
    [InlineData(FightOutcome.GaveUp, 1, false)]
    [InlineData(FightOutcome.Fled, 1, false)]
    [InlineData(FightOutcome.Won, 2, false)]
    public void The_report_gives_the_outcome_the_time_the_kills_the_damage_and_when_the_hull_is_gone_the_killing_blow(FightOutcome outcome, int kills, bool namesKillingBlow)
    {
        var source = new DamageSource(RosterShip.Enemy, TestEnemies.Fighter, ShipAttack.Gun);
        var damage = DamageTaken.None.Add(new ShipHit(Vec2.Zero, 120, 20, 100, true, source));
        var fight = Decided(Fight42sIn(kills) with { Damage = damage }, outcome);

        var report = fight.Report();

        Assert.Equal(new FightReport(outcome, 42, kills, 2, report!.Damage, namesKillingBlow ? source : null), report);
        Assert.Equal([new DamageEntry(source, 20, 100)], report.Damage);
    }

    [Fact]
    public void A_fight_that_goes_on_has_no_report()
    {
        Assert.Null(Fight42sIn(1).Report());
    }

    /// <summary>Two fighters, as many broken as given.</summary>
    private static Fight Fight42sIn(int broken)
    {
        var fighters = new List<ITarget> { TestEnemies.At(new Vec2(300, 0), 0), TestEnemies.At(new Vec2(-300, 0), 0) };
        for (var index = 0; index < broken; index++)
        {
            fighters[index] = fighters[index].Damaged(1000);
        }

        return Fight.Start(Parameters, [TestWeapons.Cannon], fighters) with { Seconds = 42 };
    }

    private static Fight Decided(Fight fight, FightOutcome outcome)
    {
        var portal = new Portal(new Circle(new Vec2(500, 0), 50), 0, 30, 2, 2);
        return outcome switch
        {
            FightOutcome.Lost => fight with { Ship = fight.Ship with { Hull = 0 } },
            FightOutcome.GaveUp => fight.GiveUp(),
            FightOutcome.Fled => fight with { Portal = portal },
            _ => fight,
        };
    }
}
