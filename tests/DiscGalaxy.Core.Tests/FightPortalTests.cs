using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Whole fight steps at 60 per second with the exit portal of radius 50 at (500, 0), closed for 1 s, 0.5 s of charge,
/// and a still drone far away, so the fight is not won by itself; and giving a fight up.
/// </summary>
public class FightPortalTests
{
    private const double Step = 1.0 / 60;

    private static readonly ShipParameters Parameters = TestShipParameters.Default;

    private static readonly ArenaLayout Arena = TestArenas.Open with
    {
        Drones = [new DronePlacement(-5000, 0, 10, 20)],
        Portal = new PortalRules(X: 500, Y: 0, Radius: 50, OpensAfter: 1, Charge: 0.5),
    };

    /// <summary>The fight with the ship at rest at that x.</summary>
    private static Fight StartAt(double x)
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], TestArenas.Targets(Arena), Arena.Pickups, Arena.Portal);
        return fight with { Ship = fight.Ship with { Motion = new ShipState(new Vec2(x, 0), Vec2.Zero, 0) } };
    }

    /// <summary>Steps the fight for that long, or until it is decided; returns every cue.</summary>
    private static Fight Run(Fight fight, double seconds, List<CueKind> cues)
    {
        for (var step = 0; step < Math.Round(seconds / Step) && fight.Outcome is null; step++)
        {
            var next = fight.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step);
            cues.AddRange(next.Cues.Select(cue => cue.Kind));
            fight = next.Fight;
        }

        return fight;
    }

    [Fact]
    public void A_ship_that_waits_in_the_portal_leaves_once_it_opened_and_charged()
    {
        var cues = new List<CueKind>();

        var waiting = Run(StartAt(500), 1.4, cues);
        var left = Run(waiting, 0.2, cues);

        Assert.Null(waiting.Outcome);
        Assert.True(waiting.Portal!.Value.IsCharging);
        Assert.Equal(FightOutcome.Fled, left.Outcome);
        Assert.Equal([CueKind.PortalOpen, CueKind.PortalChargeStart, CueKind.PortalJump], cues);
        Assert.Equal(FightOutcome.Fled, left.Report()!.Outcome);
    }

    [Fact]
    public void A_ship_away_from_the_portal_stays_in_the_fight()
    {
        var fight = Run(StartAt(0), 3, []);

        Assert.True(fight.Portal!.Value.IsOpen);
        Assert.Null(fight.Outcome);
    }

    [Fact]
    public void A_fight_in_an_arena_without_a_portal_has_none()
    {
        var fight = Fight.Start(Parameters, [TestWeapons.Cannon], TestArenas.Targets(Arena));

        Assert.Null(fight.Portal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Giving_up_ends_the_fight_as_given_up_and_ends_the_pause(bool paused)
    {
        var fight = StartAt(0) with { Paused = paused };

        var given = fight.GiveUp();

        Assert.Equal(FightOutcome.GaveUp, given.Outcome);
        Assert.False(given.Paused);
        Assert.Same(given, given.Step(ShipInput.None, WeaponInput.None, Parameters, Arena, Step).Fight);
    }

    [Fact]
    public void A_decided_fight_is_not_given_up()
    {
        var lost = StartAt(0) with { Ship = StartAt(0).Ship with { Hull = 0 } };

        Assert.Same(lost, lost.GiveUp());
        Assert.Equal(FightOutcome.Lost, lost.GiveUp().Outcome);
    }
}
