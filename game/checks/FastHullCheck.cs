using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the fast hull (decision 0032), run headless by scripts/build.ps1: its sprite loads; the training fight
/// starts it with its own hull points and its starting weapons; with the mouse held off to the side, the scatter gun
/// on the front turret (slot 1) fires each shot as a fan of its pellets, all leaving the slot's pod, the fan as wide as
/// its spread and centered on the line from the pod to the mouse; and each shot asks for the scatter gun's sound.
/// Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class FastHullCheck : Node
{
    /// <summary>The id of the fast hull in game/data/hulls.json.</summary>
    private const string FastHull = "fast";

    /// <summary>The id in game/data/sounds.json the scatter gun names in game/data/weapons.json.</summary>
    private const string ScatterGunSound = "scatter-gun";

    /// <summary>Frames of fire, 2 s: long enough for the scatter gun to fire at least twice.</summary>
    private const int FireFrames = 120;

    /// <summary>Pixels from the ship to the aim point.</summary>
    private const double AimDistance = 300;

    /// <summary>Radians from the nose to the aim point, to the ship's right: well off the nose, so a gun along the nose would miss it.</summary>
    private const double AimAngle = 1.2;

    /// <summary>Pixels a pellet traced back over its first step may lie from its pod.</summary>
    private const double PodTolerance = 2;

    /// <summary>Radians the fan's width may differ from the spread in the data.</summary>
    private const double WidthTolerance = 0.01;

    /// <summary>Radians the fan's middle may lie from the line from the pod to the aim (the aim moves with the ship by a frame).</summary>
    private const double AimTolerance = 0.02;

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Fast hull check passed." : "Fast hull check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, FastHull);
        if (check is null)
        {
            return false;
        }

        var fires = check.StartsAsTheHull() && await ScatterGunFiresAFan(screen, check);
        return check.SpriteLoads & fires;
    }

    private async Task<bool> ScatterGunFiresAFan(SubViewport screen, HullCheckFight check)
    {
        var fight = check.Fight;
        var slot = fight.State?.Armament.Slots[0];
        var cannon = slot?.Weapon.Cannon;
        if (cannon is null || cannon.Pellets < 2 || slot?.Hardpoint.Mount != MountKind.Turret)
        {
            return CheckTools.Report(false, "Slot 1 of the fast hull is not a turret with a cannon of several pellets.");
        }

        var shots = 0;
        var bad = new List<string>();
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        for (var frame = 0; frame < FireFrames; frame++)
        {
            await CheckTools.AimAt(this, screen, () => AimPoint(fight.State!.Ship.Motion), 1);
            var state = fight.State!;
            var pellets = state.Rounds.Where(round => HullCheckFight.IsNew(state, round, 0)).ToList();
            if (pellets.Count == 0)
            {
                continue;
            }

            shots++;
            if (ShotProblem(state, pellets, cannon) is { } problem)
            {
                bad.Add(problem);
            }
        }

        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var detail = bad.Count == 0 ? "each a fan as wide as its spread, centered on the aim, from the pod" : string.Join("; ", bad);
        var passed = CheckTools.Report(shots >= 2 && bad.Count == 0, $"Mouse off to the side, slot 1 held: {shots} scatter shots of {cannon.Pellets} pellets, {detail}.");
        return passed & check.Sounds.Report("the scatter gun", ScatterGunSound);
    }

    /// <summary>What is wrong with one shot's pellets, or null: their count, where they leave, the fan's width and its middle on the aim.</summary>
    private static string? ShotProblem(Fight state, IReadOnlyList<Round> pellets, CannonParameters cannon)
    {
        if (pellets.Count != cannon.Pellets)
        {
            return $"{pellets.Count} pellets in one step";
        }

        if (!pellets.All(round => HullCheckFight.FromThePod(state, round, 0, PodTolerance)))
        {
            return "a pellet not from the pod";
        }

        var aim = (AimPoint(state.Ship.Motion) - HullCheckFight.Pod(state, 0)).Angle;
        var angles = pellets.Select(round => Turn(aim, (round.Velocity - state.Ship.Motion.Velocity).Angle)).ToList();
        var width = angles.Max() - angles.Min();
        var middle = (angles.Max() + angles.Min()) / 2;
        if (System.Math.Abs(width - cannon.Spread) > WidthTolerance || System.Math.Abs(middle) > AimTolerance)
        {
            return $"a fan {width:0.000} rad wide (spread {cannon.Spread}), its middle {middle:0.000} rad off the aim";
        }

        return null;
    }

    /// <summary>A point off the nose, to the ship's right.</summary>
    private static Vec2 AimPoint(ShipState ship)
    {
        return ship.Position + (Vec2.FromAngle(ship.Heading + AimAngle) * AimDistance);
    }

    /// <summary>The angle from one direction to another, -pi to pi.</summary>
    private static double Turn(double from, double to)
    {
        return System.Math.IEEERemainder(to - from, 2 * System.Math.PI);
    }
}
