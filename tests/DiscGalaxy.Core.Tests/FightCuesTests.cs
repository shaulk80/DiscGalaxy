using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The cues found by comparing a step's start and end: the ship's beam, and the targets' signals.</summary>
public class FightCuesTests
{
    private static readonly Vec2 Ship = new(5, 7);

    private static readonly Drone Turret = Drone.Start(new DronePlacement(200, 0, 10, 20, Gun: TestGuns.Gun));

    [Theory]
    [InlineData(new string[0], new string[0], new string[0])]
    [InlineData(new[] { "beam" }, new[] { "beam" }, new string[0])]
    [InlineData(new string[0], new[] { "beam" }, new[] { "BeamStart beam" })]
    [InlineData(new[] { "beam" }, new string[0], new[] { "BeamStop beam" })]
    [InlineData(new[] { "beam" }, new[] { "beam", "wide" }, new[] { "BeamStart wide" })]
    [InlineData(new[] { "beam", "wide" }, new[] { "wide" }, new[] { "BeamStop beam" })]
    [InlineData(new[] { "beam" }, new[] { "wide" }, new[] { "BeamStart wide", "BeamStop beam" })]
    public void Each_beam_loop_cues_only_when_it_starts_or_stops_burning(string[] before, string[] now, string[] expected)
    {
        var cues = FightCues.Beam(before, now, Ship);

        Assert.Equal(expected, cues.Select(cue => $"{cue.Kind} {cue.Sound}"));
        Assert.All(cues, cue => Assert.Equal(new FightCue(cue.Kind, Ship, null, cue.Sound), cue));
    }

    [Theory]
    [InlineData(false, false, false, new CueKind[0])]
    [InlineData(true, true, false, new CueKind[0])]
    [InlineData(false, true, false, new[] { CueKind.AfterburnerStart })]
    [InlineData(true, false, false, new[] { CueKind.AfterburnerStop })]
    [InlineData(true, true, true, new[] { CueKind.AfterburnerStop })]
    [InlineData(false, true, true, new CueKind[0])]
    public void The_afterburner_cues_its_start_and_its_stop_and_stops_when_the_fight_is_decided(bool before, bool after, bool decided, CueKind[] expected)
    {
        var start = Core.Ship.Start(TestShipParameters.Default);

        var cues = FightCues.Ship(start with { Afterburner = new HeldSystem(before, false) }, start with { Afterburner = new HeldSystem(after, false) }, decided);

        Assert.Equal(expected, cues.Select(cue => cue.Kind));
    }

    [Theory]
    [InlineData(false, true, false, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, true, false)]
    public void The_shield_cues_only_when_it_comes_up_in_a_fight_that_goes_on(bool before, bool after, bool decided, bool expected)
    {
        var start = Core.Ship.Start(TestShipParameters.Default);

        var cues = FightCues.Ship(start with { Shield = new Shield(before) }, start with { Shield = new Shield(after) }, decided);

        IReadOnlyList<FightCue> wanted = expected ? [new FightCue(CueKind.ShieldUp, start.Motion.Position, null)] : [];
        Assert.Equal(wanted, cues);
    }

    [Theory]
    [InlineData(0.0, 0.2, true)]
    [InlineData(0.05, 0.2, true)]
    [InlineData(0.2, 0.15, false)]
    [InlineData(0.0, 0.0, false)]
    public void A_dash_cues_when_its_burst_starts_afresh(double burstBefore, double burstAfter, bool expected)
    {
        var start = Core.Ship.Start(TestShipParameters.Default);
        var before = start with { Dash = Dash.Ready with { Burst = burstBefore } };
        var after = start with { Dash = Dash.Ready with { Burst = burstAfter } };

        var cues = FightCues.Ship(before, after, false);

        Assert.Equal(expected ? [CueKind.Dash] : [], cues.Select(cue => cue.Kind));
    }

    [Theory]
    [InlineData(0.0, 4.0, false, SignatureKind.Overcharge, new[] { CueKind.OverchargeStart })]
    [InlineData(4.0, 3.9, false, SignatureKind.Overcharge, new CueKind[0])]
    [InlineData(0.1, 0.0, false, SignatureKind.Overcharge, new[] { CueKind.OverchargeEnd })]
    [InlineData(0.0, 0.0, false, SignatureKind.Overcharge, new CueKind[0])]
    [InlineData(0.0, 4.0, true, SignatureKind.Overcharge, new CueKind[0])]
    [InlineData(0.1, 0.0, true, SignatureKind.Overcharge, new CueKind[0])]
    [InlineData(0.0, 4.0, false, null, new CueKind[0])]
    [InlineData(0.0, 0.5, false, SignatureKind.Ram, new[] { CueKind.RamStart })]
    [InlineData(0.1, 0.0, false, SignatureKind.Ram, new CueKind[0])]
    [InlineData(0.0, 0.5, true, SignatureKind.Ram, new CueKind[0])]
    [InlineData(0.0, 0.5, false, SignatureKind.Reflect, new[] { CueKind.ReflectStart })]
    [InlineData(0.1, 0.0, false, SignatureKind.Reflect, new CueKind[0])]
    public void A_signature_cues_its_start_and_Overcharge_its_end_in_a_fight_that_goes_on(double runningBefore, double runningAfter, bool decided, SignatureKind? signature, CueKind[] expected)
    {
        var start = Core.Ship.Start(TestShipParameters.Default);
        var before = start with { Signature = Signature.Ready with { Running = runningBefore } };
        var after = start with { Signature = Signature.Ready with { Running = runningAfter } };

        var cues = FightCues.Ship(before, after, decided, signature);

        Assert.Equal(expected, cues.Select(cue => cue.Kind));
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

    [Theory]
    [InlineData(null, 0, true)]
    [InlineData(0, 0, false)]
    [InlineData(0, null, false)]
    [InlineData(null, null, false)]
    public void A_mender_cues_its_link_only_when_it_comes_on(int? patientBefore, int? patientAfter, bool expected)
    {
        var place = new Vec2(100, 0);
        var patient = TestEnemies.MenderAt(new Vec2(150, 0), damage: 20);
        ITarget[] before = [patient, TestEnemies.MenderAt(place, patient: patientBefore)];
        ITarget[] after = [patient, TestEnemies.MenderAt(place, patient: patientAfter)];

        var cues = FightCues.MendLinks(before, after);

        IReadOnlyList<FightCue> wanted = expected ? [new FightCue(CueKind.MendStart, place, 1)] : [];
        Assert.Equal(wanted, cues);
    }
}
