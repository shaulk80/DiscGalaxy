using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the beam variants (decision 0037), run headless by scripts/build.ps1: the balanced hull with the wide
/// beam in slot 1 and the pulse beam in slot 2 starts the training fight. Placed above the group of three practice
/// drones with the wide beam held on it, one step burns all three at once and the wide beam's loop is asked for. Then,
/// slot 2 alone, placed farther off with the button held for two seconds, the pulse beam fires a pulse a reload: each
/// a trace drawn as a pulse, hitting with the pulse's whole damage and asking for its sound, and no beam loop runs.
/// Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class BeamVariantsCheck : Node
{
    private const string WideBeam = "wide-beam";

    private const string PulseBeam = "pulse-beam";

    /// <summary>Frames the wide beam is held: half a second.</summary>
    private const int WideFrames = 30;

    /// <summary>Frames the pulse beam is held: just under two seconds, so a reload of 1 s fires twice.</summary>
    private const int PulseFrames = 115;

    /// <summary>Facing down the screen, toward the group.</summary>
    private const double FacingGroup = System.Math.PI / 2;

    /// <summary>The practice drones of the group of three in game/data/arenas/asteroid-field.json, by their index.</summary>
    private static readonly int[] Group = [6, 7, 8];

    /// <summary>The middle of the group of three.</summary>
    private static readonly Vec2 GroupMiddle = new(245, 420);

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Beam variants check passed." : "Beam variants check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, CheckTools.BalancedHull, [WideBeam, PulseBeam]);
        var slots = check?.Fight.State?.Armament.Slots;
        if (check is null || slots?[0].Weapon.Id != WideBeam || slots[1].Weapon.Beam?.Pulse is not { } pulse)
        {
            return CheckTools.Report(false, "The balanced hull did not start with the wide beam in slot 1 and the pulse beam in slot 2.");
        }

        var wide = await WideBeamBurnsTheGroup(screen, check.Fight);
        CheckTools.PressAndRelease(screen, Key.Key2);
        await CheckTools.WaitPhysicsFrames(this, 1);
        var pulses = await PulseBeamFiresPulses(screen, check.Fight, pulse);
        return wide & pulses & check.Sounds.Report("the beam variants", WideBeam, PulseBeam);
    }

    private async Task<bool> WideBeamBurnsTheGroup(SubViewport screen, FightNode fight)
    {
        fight.Place(new ShipState(new Vec2(245, 200), Vec2.Zero, FacingGroup));
        var most = 0;
        void Count(FightStep step)
        {
            var burned = step.Hits.Where(hit => hit.IsBurn && hit.TargetIndex is { } index && Group.Contains(index)).Select(hit => hit.TargetIndex).Distinct().Count();
            most = System.Math.Max(most, burned);
        }

        fight.Stepped += Count;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, screen, () => GroupMiddle, WideFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        fight.Stepped -= Count;
        await CheckTools.WaitPhysicsFrames(this, 2);
        var burnt = Group.Count(index => fight.State!.Targets[index].Hull < fight.State.Targets[index].FullHull);
        return CheckTools.Report(most == Group.Length && burnt == Group.Length, $"Wide beam held on the group of three: at most {most} burned in one step, {burnt} damaged in all (expected {Group.Length}).");
    }

    private async Task<bool> PulseBeamFiresPulses(SubViewport screen, FightNode fight, PulseParameters pulse)
    {
        fight.Place(new ShipState(new Vec2(245, -200), Vec2.Zero, FacingGroup));
        var pulses = new List<FightStep>();
        var loops = 0;
        void Collect(FightStep step)
        {
            if (step.Beams.Any(beam => beam.Pulse))
            {
                pulses.Add(step);
            }

            loops += step.Fight.BeamLoops.Count;
        }

        fight.Stepped += Collect;
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.AimAt(this, screen, () => fight.State!.Targets[Group[0]].Position, PulseFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        fight.Stepped -= Collect;
        var whole = pulses.All(step => step.Hits.All(hit => hit.Pulse && hit.Damage == pulse.Damage) && step.Fired.Any(shot => shot.Sound == PulseBeam));
        var firstHit = pulses.FirstOrDefault()?.Hits.Any(hit => hit.TargetIndex == Group[0]) ?? false;
        var passed = pulses.Count == 2 && whole && firstHit && loops == 0;
        return CheckTools.Report(passed, $"Pulse beam held for {PulseFrames} frames: {pulses.Count} pulses (expected 2), each of {pulse.Damage} damage with its sound: {whole}, the first on the drone aimed at: {firstHit}, beam loops running: {loops}.");
    }
}
