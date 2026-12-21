using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the Rustborn menders' fight (decision 0048), run headless by scripts/build.ps1: the arena is set up with
/// that fight of fights.json, as the loadout screen's fight list does, and the ship waits at its start. The pair must take
/// hull from the still ship with its guns and ask for their sounds. Then one of them is damaged: the other must link to it
/// and restore part of the damage, with the link's sound, and a hit on the one that mends must cut the link at once. Exit code 0 on success.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MenderCheck : Node
{
    private const string MenderFight = "rustborn-menders";

    private const string Hull = "balanced";

    /// <summary>Upper limit for the pair to come in and hit the ship: 20 s.</summary>
    private const int MaxAttackFrames = 1200;

    /// <summary>Upper limit for the link to come on once one of them is damaged: 20 s, a few gun passes.</summary>
    private const int MaxLinkFrames = 1200;

    /// <summary>How long the link is watched: 0.5 s, within which nothing but a hit ends it on a patient this damaged.</summary>
    private const int MendFrames = 30;

    /// <summary>How much hull the check takes off the patient.</summary>
    private const double PatientDamage = 50;

    /// <summary>The hit on the mender, as light as they come.</summary>
    private const double MenderDamage = 1;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Mender check passed." : "Mender check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var check = await HullCheckFight.Start(this, _screen!, Hull, fightId: MenderFight);
        if (check?.Fight.State?.Targets is not [Enemy first, Enemy second] || !Mends(first) || !Mends(second))
        {
            return CheckTools.Report(false, $"The {MenderFight} fight must hold two enemies that mend.");
        }

        return await TheyHurtTheStillShip(check.Fight)
            && check.Sounds.Report("their wind-ups and rounds", FightSounds.WindUp, FightSounds.HostileGun, FightSounds.ShipHullHit)
            && await OneMendsTheOther(check.Fight, check.Hull)
            && check.Sounds.Report("the link coming on", FightSounds.MendLink)
            && await AHitCutsTheLink(check.Fight);
    }

    private static bool Mends(Enemy enemy)
    {
        return enemy.Kind.Phases.Any(phase => phase.Mend is not null);
    }

    private async Task<bool> TheyHurtTheStillShip(FightNode fight)
    {
        var full = fight.Current.Hull;
        var frames = 0;
        while (frames < MaxAttackFrames && fight.Current.Hull == full)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            frames++;
        }

        return CheckTools.Report(fight.Current.Hull < full, $"In {frames} frames: ship hull {fight.Current.Hull:0}/{full:0}.");
    }

    /// <summary>The first is damaged and the ship made whole; both fly on until the second has its link on the first.</summary>
    private async Task<bool> OneMendsTheOther(FightNode fight, ShipParameters ship)
    {
        fight.Change(state => state with { Targets = [state.Targets[0].Damaged(PatientDamage), state.Targets[1]] });
        var frames = 0;
        while (frames < MaxLinkFrames && !Mending.Links(fight.State!.Targets).Any())
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
            fight.Change(state => state with { Ship = state.Ship with { Hull = ship.HullPoints } });
            frames++;
        }

        var links = Mending.Links(fight.State!.Targets);
        var before = fight.State.Targets[0].Hull;
        await CheckTools.WaitPhysicsFrames(this, MendFrames / 2);
        CheckTools.SaveShot(_screen!, "mender-link-1");
        await CheckTools.WaitPhysicsFrames(this, MendFrames / 2);
        CheckTools.SaveShot(_screen!, "mender-link-2");
        var after = fight.State.Targets[0].Hull;
        var passed = links.SequenceEqual([new MendLink(1, 0)]) && after > before;
        return CheckTools.Report(passed, $"{links.Count} link(s) {frames} frames after the damage; the patient's hull {before:0.0} -> {after:0.0} in {MendFrames} frames.");
    }

    private async Task<bool> AHitCutsTheLink(FightNode fight)
    {
        var before = Mending.Links(fight.State!.Targets).Count;
        fight.Change(state => state with { Targets = [state.Targets[0], state.Targets[1].Damaged(MenderDamage)] });
        await CheckTools.WaitPhysicsFrames(this, 2);
        var after = Mending.Links(fight.State!.Targets).Count;
        var phase = ((Enemy)fight.State.Targets[1]).CurrentPhase;
        return CheckTools.Report(before == 1 && after == 0 && phase.Mend is null, $"Links before a hit on the mender: {before}, after: {after}; it is in its {phase.Name} phase.");
    }
}
