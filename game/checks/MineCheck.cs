using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the mine layer (decision 0038), run headless by scripts/build.ps1: the balanced hull with the mine
/// layer in slot 2 starts the training fight, slot 2 alone. Placed still just above a practice drone, a short press
/// lays one mine at the slot's pod, which asks for the mine's sound, lies unarmed for its arming time and then blows
/// up on the drone: the drone loses the mine's damage, the blast asks for its sound, and the ship, inside the blast,
/// takes nothing. Then, placed far from every drone with the button held for three seconds, the slot lays mines at its
/// pod up to its cap and no more. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class MineCheck : Node
{
    private const string MineLayer = "mine-layer";

    /// <summary>The slot the mine layer goes in, from 0.</summary>
    private const int Slot = 1;

    /// <summary>Frames the button is held to lay one mine: shorter than the layer's reload.</summary>
    private const int PressFrames = 5;

    /// <summary>Seconds waited after the mine's arming time for it to blow up.</summary>
    private const double WaitAfterArming = 0.5;

    /// <summary>Frames the button is held far from the drones: three seconds, long enough to lay the cap.</summary>
    private const int HoldFrames = 180;

    /// <summary>Pixels a mine may lie from where its slot's pod is.</summary>
    private const double PodTolerance = 1;

    /// <summary>The practice drone at the top of the group of three in game/data/arenas/asteroid-field.json.</summary>
    private const int Drone = 6;

    /// <summary>100 px above that drone, nose east: the slot's pod lies 82 px from its center, its hull within the trigger radius.</summary>
    private static readonly ShipState AboveDrone = new(new Vec2(260, 281), Vec2.Zero, 0);

    /// <summary>An open spot of the arena, far from every drone and asteroid.</summary>
    private static readonly ShipState FarFromDrones = new(new Vec2(-400, -1200), Vec2.Zero, 0);

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Mine check passed." : "Mine check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, ["autocannon", MineLayer]);
        var layer = check?.Fight.State?.Armament.Slots[Slot].Weapon;
        if (check is null || layer?.Id != MineLayer || layer.Mine is not { } mine)
        {
            return CheckTools.Report(false, $"Slot {Slot + 1} of the balanced hull does not hold the mine layer.");
        }

        CheckTools.PressAndRelease(screen, Key.Key2);
        await CheckTools.WaitPhysicsFrames(this, 1);
        var blows = await AMineBlowsUpOnTheDrone(check.Fight, mine);
        var capped = await HoldingFireLaysTheCap(check.Fight, mine);
        return blows & capped & check.Sounds.Report("the mine layer", FightSounds.Mine, FightSounds.Blast);
    }

    private async Task<bool> AMineBlowsUpOnTheDrone(FightNode fight, MineParameters mine)
    {
        fight.Place(AboveDrone);
        var hull = fight.State!.Ship.Hull;
        var droneHull = fight.State.Targets[Drone].Hull;
        var laidAt = new List<double>();
        var blastAt = new List<double>();
        var shipHits = 0;
        void Watch(FightStep step)
        {
            laidAt.AddRange(step.Fired.Where(shot => shot.Kind == WeaponKind.Mine).Select(shot => step.Fight.Seconds));
            blastAt.AddRange(step.Blasts.Select(blast => step.Fight.Seconds));
            shipHits += step.ShipHits.Count;
        }

        fight.Stepped += Watch;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.WaitPhysicsFrames(this, PressFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var laid = fight.State.Mines.ToList();
        await CheckTools.WaitPhysicsFrames(this, (int)((mine.ArmSeconds + WaitAfterArming) * Engine.PhysicsTicksPerSecond));
        fight.Stepped -= Watch;

        var state = fight.State;
        var atPod = laid.Count == 1 && (laid[0].Position - HullCheckFight.Pod(state, Slot)).Length < PodTolerance;
        // A mine ages through the step that lays it, so it is armed one step less than its arming time after that step.
        var armedFirst = laidAt.Count == 1 && blastAt.Count == 1 && blastAt[0] - laidAt[0] >= mine.ArmSeconds - (1.5 / Engine.PhysicsTicksPerSecond);
        var damaged = state.Targets[Drone].Hull == droneHull - mine.Damage;
        var unhurt = state.Ship.Hull == hull && shipHits == 0;
        var passed = atPod && armedFirst && damaged && unhurt && state.Mines.Count == 0;
        var delay = laidAt.Count == 1 && blastAt.Count == 1 ? $"{blastAt[0] - laidAt[0]:0.00} s" : $"{blastAt.Count} times";
        return CheckTools.Report(passed, $"A press above a drone: {laid.Count} mine at the pod: {atPod}; it blew up {delay} after it was laid (arms in {mine.ArmSeconds} s); the drone took {droneHull - state.Targets[Drone].Hull} (expected {mine.Damage}); the ship took {hull - state.Ship.Hull} and {shipHits} hits.");
    }

    private async Task<bool> HoldingFireLaysTheCap(FightNode fight, MineParameters mine)
    {
        fight.Place(FarFromDrones);
        var most = 0;
        var offPod = 0;
        void Count(FightStep step)
        {
            most = System.Math.Max(most, step.Fight.Mines.Count);
            var pod = HullCheckFight.Pod(step.Fight, Slot);
            offPod += step.Fight.Mines.Count(laid => laid.Age < 1.5 / Engine.PhysicsTicksPerSecond && (laid.Position - pod).Length >= PodTolerance);
        }

        fight.Stepped += Count;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.WaitPhysicsFrames(this, HoldFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        fight.Stepped -= Count;
        var capped = Gunnery.IsCapped(fight.State!.Armament.Slots[Slot], Slot, fight.State.Mines);
        var passed = most == mine.Cap && fight.State.Mines.Count == mine.Cap && capped && offPod == 0;
        return CheckTools.Report(passed, $"Fire held for {HoldFrames} frames far from the drones: at most {most} mines out (cap {mine.Cap}), {offPod} laid away from the pod, the slot capped: {capped}.");
    }
}
