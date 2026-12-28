using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the heavy hull (decisions 0031 and 0040), run headless by scripts/build.ps1: its sprite loads; the
/// training fight starts it with its own hull points and its starting weapons, the siege cannon in slot 1. With the
/// mouse off to the ship's side, on a point beside a practice drone, a click fires one shell from the slot's pod
/// straight at the mouse; a second click before it is armed does nothing; a click as it passes the drone detonates it
/// there and breaks the drone, which it never touched, and the ship takes nothing. The button held from then on through
/// the reload fires no other shell. Exit code 0 on success. Run in a window with "-- --shots=&lt;folder&gt;", it saves the
/// shell beside the drone as siege-shell.png and its blast as siege-blast.png. Not exported (export_presets.cfg
/// excludes checks/).
/// </summary>
public partial class HeavyHullCheck : Node
{
    /// <summary>The id of the heavy hull in game/data/hulls.json.</summary>
    private const string HeavyHull = "heavy";

    /// <summary>The id in game/data/sounds.json the siege cannon names in game/data/weapons.json.</summary>
    private const string HeavyCannonSound = "heavy-cannon";

    /// <summary>Frames a click holds the button, and frames it is up before the next.</summary>
    private const int ClickFrames = 3;

    /// <summary>The first practice drone of game/data/arenas/asteroid-field.json, at (400, 150) with a radius of 32.</summary>
    private const int Drone = 0;

    /// <summary>Pixels the shell may leave the pod or the aimed line by.</summary>
    private const double Tolerance = 2;

    /// <summary>Pixels the shell may fly between the check's last look at it and the step that detonates it: about one step.</summary>
    private const double StepPixels = 10;

    /// <summary>80 px beside the drone's center: the shell passes it with 48 px to spare, its blast reaches it.</summary>
    private static readonly Vec2 BesideTheDrone = new(480, 150);

    /// <summary>300 px north of that point, nose east, so the nose is square to the aim.</summary>
    private static readonly ShipState Start = new(new Vec2(436, -150), Vec2.Zero, 0);

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Heavy hull check passed." : "Heavy hull check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, HeavyHull);
        if (check is null)
        {
            return false;
        }

        if (!check.StartsAsTheHull() || check.Fight.State?.Armament.Slots[0].Weapon.Shell is not { } cannon)
        {
            return CheckTools.Report(false, "Slot 1 of the heavy hull does not hold the siege cannon.");
        }

        var fight = check.Fight;
        var fired = new List<FiredShot>();
        var blasts = new List<Blast>();
        var shipHits = 0;
        fight.Stepped += step =>
        {
            fired.AddRange(step.Fired.Where(shot => shot.Kind == WeaponKind.Shell));
            blasts.AddRange(step.Blasts);
            shipHits += step.ShipHits.Count;
        };
        fight.Place(Start);
        await Aim(screen, ClickFrames);
        var flies = await AClickFiresAShellAtTheMouse(screen, fight, fired, blasts);
        var explodes = flies && await AClickDetonatesItBesideTheDrone(screen, fight, blasts);
        var holds = explodes && await AHeldButtonFiresNoOther(screen, fight, cannon, fired);
        var unhurt = CheckTools.Report(shipHits == 0 && fight.State!.Ship.Hull == check.Hull.HullPoints, $"The ship took {shipHits} hits.");
        return check.SpriteLoads & holds & unhurt & check.Sounds.Report("the siege cannon", HeavyCannonSound, FightSounds.Blast);
    }

    /// <summary>The shell leaves the pod; a second click, before it is armed, leaves it flying on the line from the pod to the mouse.</summary>
    private async Task<bool> AClickFiresAShellAtTheMouse(SubViewport screen, FightNode fight, List<FiredShot> fired, List<Blast> blasts)
    {
        await Click(screen);
        await Click(screen);
        var state = fight.State!;
        var pod = HullCheckFight.Pod(state, 0);
        var shells = state.Shells;
        var fromPod = fired.Count == 1 && (fired[0].Position - pod).Length < Tolerance;
        var line = (BesideTheDrone - pod) * (1 / (BesideTheDrone - pod).Length);
        var onLine = shells.Count == 1 && Math.Abs((shells[0].Position - pod).Cross(line)) < Tolerance && (shells[0].Position - pod).Dot(line) > 0;
        var early = shells.Count == 1 && !shells[0].IsArmed && blasts.Count == 0;
        return CheckTools.Report(fromPod && onLine && early, $"Two quick clicks: {fired.Count} shell fired from the pod: {fromPod}; flying at the mouse: {onLine}; the early click left it flying: {early}.");
    }

    /// <summary>Waits until the shell passes the drone, then presses the button and keeps it down.</summary>
    private async Task<bool> AClickDetonatesItBesideTheDrone(SubViewport screen, FightNode fight, List<Blast> blasts)
    {
        while (fight.State!.Shells.Count > 0 && fight.State.Shells[0].Position.Y < BesideTheDrone.Y)
        {
            await Aim(screen, 1);
        }

        CheckTools.SaveShot(screen, "siege-shell");
        var last = fight.State.Shells.Count > 0 ? fight.State.Shells[0].Position : Vec2.Zero;
        var whole = !fight.State.Targets[Drone].IsBroken && blasts.Count == 0;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await Aim(screen, ClickFrames);
        CheckTools.SaveShot(screen, "siege-blast");
        var there = blasts.Count == 1 && (blasts[0].Center - last).Length < StepPixels;
        var broke = fight.State.Targets[Drone].IsBroken;
        return CheckTools.Report(whole && there && broke, $"A click as the shell passes the drone: {blasts.Count} blast where the shell was: {there}; the drone was whole before: {whole}, is broken now: {broke}.");
    }

    private async Task<bool> AHeldButtonFiresNoOther(SubViewport screen, FightNode fight, ShellParameters cannon, List<FiredShot> fired)
    {
        await Aim(screen, (int)((cannon.Reload + 0.5) * Engine.PhysicsTicksPerSecond));
        var ready = fight.State!.Armament.Slots[0].IsReady;
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        return CheckTools.Report(ready && fired.Count == 1, $"The button held through the reload: loaded again: {ready}, {fired.Count} shell fired in all (expected 1).");
    }

    private async Task Click(SubViewport screen)
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await Aim(screen, ClickFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        await Aim(screen, ClickFrames);
    }

    private Task Aim(SubViewport screen, int frames)
    {
        return CheckTools.AimAt(this, screen, () => BesideTheDrone, frames);
    }
}
