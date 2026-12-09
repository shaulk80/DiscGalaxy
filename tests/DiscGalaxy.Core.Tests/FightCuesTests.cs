using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The cues found by comparing a step's start and end: the ship's beam, and the targets' signals.</summary>
public class FightCuesTests
{
    private static readonly Vec2 Ship = new(5, 7);

    private static readonly Drone Turret = Drone.Start(new DronePlacement(200, 0, 10, 20, Gun: TestGuns.Gun));

    [Theory]
    [InlineData(false, false, null)]
    [InlineData(true, true, null)]
    [InlineData(false, true, CueKind.BeamStart)]
    [InlineData(true, false, CueKind.BeamStop)]
    public void A_beam_cues_only_when_it_starts_or_stops_burning(bool burnedBefore, bool burnsNow, CueKind? expected)
    {
        var cues = FightCues.Beam(burnedBefore, burnsNow, Ship);

        IReadOnlyList<FightCue> wanted = expected is { } kind ? [new FightCue(kind, Ship, null)] : [];
        Assert.Equal(wanted, cues);
    }

    [Theory]
    [InlineData(0.0, 0.0, false)]
    [InlineData(0.0, 0.1, true)]
    [InlineData(0.1, 0.2, false)]
    [InlineData(0.9, 0.0, false)]
    public void A_target_cues_a_wind_up_only_when_its_signal_comes_on(double windUpBefore, double windUpAfter, bool expected)
    {
        // The second target is the turret; the first stays idle and never cues.
        var idle = Drone.Start(new DronePlacement(-200, 0, 10, 20));
        ITarget[] before = [idle, Turret with { Gun = new GunState(windUpBefore, 0) }];
        ITarget[] after = [idle, Turret with { Gun = new GunState(windUpAfter, 0) }];

        var cues = FightCues.WindUps(before, after);

        IReadOnlyList<FightCue> wanted = expected ? [new FightCue(CueKind.WindUp, Turret.Position, 1)] : [];
        Assert.Equal(wanted, cues);
    }
}
