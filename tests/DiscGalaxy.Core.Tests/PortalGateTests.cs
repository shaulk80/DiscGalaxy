using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The exit portal of radius 50 at (500, 0): closed for 10 s, then 2 s in it take the ship out. Steps of 0.5 s keep
/// the sums exact.
/// </summary>
public class PortalGateTests
{
    private const double Step = 0.5;

    private static readonly PortalRules Rules = new(X: 500, Y: 0, Radius: 50, OpensAfter: 10, Charge: 2);

    private static readonly Vec2 Inside = new(530, 0);

    private static readonly Vec2 Outside = new(551, 0);

    private static Portal Open => PortalGate.Start(Rules)!.Value with { Wait = 0 };

    /// <summary>Steps the portal as often as given with the ship always at the same place; returns every cue.</summary>
    private static PortalStep Run(Portal portal, Vec2 ship, int steps, List<CueKind> cues, bool hit = false, bool hitResets = false)
    {
        var step = new PortalStep(portal, []);
        for (var index = 0; index < steps; index++)
        {
            step = PortalGate.Step(step.Portal, ship, hit, hitResets, false, Step);
            cues.AddRange(step.Cues.Select(cue => cue.Kind));
        }

        return step;
    }

    [Fact]
    public void The_portal_starts_closed_with_its_countdown_full_and_there_is_none_without_data()
    {
        var portal = PortalGate.Start(Rules);

        Assert.Equal(new Portal(new Circle(new Vec2(500, 0), 50), 10, 10, 0, 2), portal);
        Assert.False(portal!.Value.IsOpen);
        Assert.Equal(0, portal.Value.Opening);
        Assert.Null(PortalGate.Start(null));
    }

    [Fact]
    public void The_portal_opens_after_its_countdown_and_does_not_charge_while_closed()
    {
        var cues = new List<CueKind>();

        var closed = Run(PortalGate.Start(Rules)!.Value, Inside, 19, cues).Portal;
        var opened = Run(closed, Inside, 1, cues).Portal;

        Assert.False(closed.IsOpen);
        Assert.Equal(0.95, closed.Opening, 9);
        Assert.Equal(0, closed.Charged);
        Assert.True(opened.IsOpen);
        Assert.Equal([CueKind.PortalOpen, CueKind.PortalChargeStart], cues);
    }

    [Fact]
    public void Staying_in_the_open_portal_for_the_charge_time_jumps()
    {
        var cues = new List<CueKind>();

        var charging = Run(Open, Inside, 3, cues).Portal;
        var jumped = Run(charging, Inside, 1, cues).Portal;

        Assert.True(charging.IsCharging);
        Assert.Equal(0.75, charging.ChargeFraction, 9);
        Assert.False(charging.Jumped);
        Assert.True(jumped.Jumped);
        Assert.False(jumped.IsCharging);
        Assert.Equal([CueKind.PortalChargeStart, CueKind.PortalJump], cues);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void Leaving_the_portal_starts_the_charge_again_and_a_hit_does_when_the_data_says_so(bool hit, bool hitResets, bool resets)
    {
        var cues = new List<CueKind>();
        var charging = Run(Open, Inside, 3, cues).Portal;

        var hitInside = PortalGate.Step(charging, Inside, hit, hitResets, false, Step);
        var left = PortalGate.Step(charging, Outside, false, false, false, Step);

        Assert.Equal(resets ? 0 : 2, hitInside.Portal.Charged, 9);
        Assert.Equal(0, left.Portal.Charged);
        Assert.Equal([CueKind.PortalChargeStop], left.Cues.Select(cue => cue.Kind));
    }

    [Fact]
    public void A_fight_decided_otherwise_stops_the_charge_and_the_ship_stays()
    {
        var charging = Run(Open, Inside, 3, []).Portal;

        var decided = PortalGate.Step(charging, Inside, false, false, true, Step);

        Assert.Equal(0, decided.Portal.Charged);
        Assert.False(decided.Portal.Jumped);
        Assert.Equal([CueKind.PortalChargeStop], decided.Cues.Select(cue => cue.Kind));
    }

    [Fact]
    public void Outside_the_open_portal_nothing_charges()
    {
        var cues = new List<CueKind>();

        var portal = Run(Open, Outside, 10, cues).Portal;

        Assert.Equal(0, portal.Charged);
        Assert.Empty(cues);
    }
}
