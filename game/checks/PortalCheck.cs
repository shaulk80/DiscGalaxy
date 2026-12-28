using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the exit portal, run headless by scripts/build.ps1, in the training fight: at the start the portal is
/// closed with its countdown, out of view, so the HUD points to it and the portal line counts down. With its wait cut
/// short it opens and its sound is asked for. The ship put at rest in it starts to charge; moved out, the charge starts
/// again from nothing. Put back, it leaves after the charge: the fight is fled, the ship is no longer drawn, the
/// charge and jump sounds were asked for and the arena ends the fight as Fled. With "-- --shots=&lt;folder&gt;" it saves
/// the screen beside the closed portal, beside the open one, with the ship charging and just after the jump. Exit code
/// 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class PortalCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    private const int OpenFrames = 20;

    private const int ChargeFrames = 30;

    /// <summary>Pixels west of the portal the ship waits for a screenshot.</summary>
    private const double ShotDistance = 220;

    /// <summary>Frames for the camera to settle before a screenshot.</summary>
    private const int ShotFrames = 30;

    /// <summary>Frames to wait after the charge time for the jump; a little more than the charge.</summary>
    private const int JumpFrames = 20;

    /// <summary>Longest wait for the arena to end the fled fight: it waits 1.5 s.</summary>
    private const ulong MaxEndWaitMilliseconds = 4000;

    private FlowAction? _requested;

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        GD.Print(passed ? "Portal check passed." : "Portal check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        var pointer = arena?.GetNodeOrNull<PortalPointer>("Hud/Portal");
        var status = arena?.GetNodeOrNull<Label>("Hud/PortalStatus");
        var ship = arena?.GetNodeOrNull<ShipNode>("Ship");
        if (arena is null || fight is null || pointer is null || status is null || ship is null || DataFiles.LoadArena().Value?.Portal is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with the Fight, Ship, Hud/Portal and Hud/PortalStatus nodes, or asteroid-field.json has no portal.");
            return false;
        }

        arena.Setup(null, TrainingFight);
        arena.ActionRequested += action => _requested = action;
        screen.AddChild(arena);
        var sounds = new SoundsAsked(fight);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var closed = ExpectClosed(fight.State!.Portal!.Value, pointer, status);
        await ShootBeside(fight, screen, "portal-closed");
        var opened = await Opens(fight);
        await ShootBeside(fight, screen, "portal-open");
        var reset = await LeavingResets(fight);
        var jumped = await Jumps(fight, ship, screen);
        var sounded = sounds.Report("the portal", FightSounds.PortalOpen, FightSounds.PortalCharge, FightSounds.PortalJump);
        var ended = await EndsAsFled();
        return closed & opened & reset & jumped & sounded & ended;
    }

    private static bool ExpectClosed(Portal portal, PortalPointer pointer, Label status)
    {
        var counting = status.Text.Contains("Exit portal: opens in", System.StringComparison.Ordinal);
        return CheckTools.Report(
            !portal.IsOpen && portal.Wait > 0 && pointer.Pointing && counting,
            $"At the start the portal is {(portal.IsOpen ? "open" : $"closed for {portal.Wait:0.0} s")}, the HUD {(pointer.Pointing ? "points to it" : "does not point to it")}, the portal line says '{status.Text}'.");
    }

    private async Task<bool> Opens(FightNode fight)
    {
        fight.Change(state => state with { Portal = state.Portal!.Value with { Wait = 0.1 } });
        await CheckTools.WaitPhysicsFrames(this, OpenFrames);
        var portal = fight.State!.Portal!.Value;
        return CheckTools.Report(portal.IsOpen && portal.Charged == 0, $"With its wait cut short the portal is {(portal.IsOpen ? "open" : "still closed")}, charge {portal.Charged:0.00} s with the ship away.");
    }

    /// <summary>The ship charges in the portal, then leaves it before the charge is full: the charge is gone.</summary>
    private async Task<bool> LeavingResets(FightNode fight)
    {
        var center = fight.State!.Portal!.Value.Shape.Center;
        fight.Place(new ShipState(center, Vec2.Zero, 0));
        await CheckTools.WaitPhysicsFrames(this, ChargeFrames);
        var charging = fight.State!.Portal!.Value;
        fight.Place(new ShipState(center + new Vec2(-ShotDistance, 0), Vec2.Zero, 0));
        await CheckTools.WaitPhysicsFrames(this, 2);
        var left = fight.State!.Portal!.Value;
        return CheckTools.Report(
            charging.IsCharging && left.Charged == 0 && fight.State.Outcome is null,
            $"In the portal for {ChargeFrames} frames: charge {charging.Charged:0.00} of {charging.Charge:0.0} s; moved out: charge {left.Charged:0.00} s, the fight goes on.");
    }

    private async Task<bool> Jumps(FightNode fight, ShipNode ship, SubViewport screen)
    {
        var portal = fight.State!.Portal!.Value;
        fight.Place(new ShipState(portal.Shape.Center, Vec2.Zero, 0));
        await CheckTools.WaitPhysicsFrames(this, ChargeFrames);
        CheckTools.SaveShot(screen, "portal-charging");
        var frames = (int)(portal.Charge * Engine.PhysicsTicksPerSecond) + JumpFrames - ChargeFrames;
        await CheckTools.WaitPhysicsFrames(this, frames);
        CheckTools.SaveShot(screen, "portal-jump");
        var outcome = fight.State!.Outcome;
        return CheckTools.Report(
            outcome == FightOutcome.Fled && !ship.Visible,
            $"Back in the portal for {portal.Charge:0.0} s and more: the fight is {outcome?.ToString() ?? "undecided"}, the ship {(ship.Visible ? "still drawn" : "gone")}.");
    }

    private async Task<bool> EndsAsFled()
    {
        var start = Time.GetTicksMsec();
        while (_requested is null && Time.GetTicksMsec() - start < MaxEndWaitMilliseconds)
        {
            await CheckTools.WaitFrames(this, 1);
        }

        return CheckTools.Report(_requested == FlowAction.FightFled, $"The arena ended the fight with {_requested?.ToString() ?? "nothing"}.");
    }

    /// <summary>Puts the ship at rest west of the portal, so both are on the screen, and saves the screen.</summary>
    private async Task ShootBeside(FightNode fight, SubViewport screen, string name)
    {
        fight.Place(new ShipState(fight.State!.Portal!.Value.Shape.Center + new Vec2(-ShotDistance, 0), Vec2.Zero, 0));
        await CheckTools.WaitFrames(this, ShotFrames);
        CheckTools.SaveShot(screen, name);
    }
}
