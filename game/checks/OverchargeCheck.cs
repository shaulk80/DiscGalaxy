using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of Overcharge, the balanced hull's signature system (decision 0033), run headless by scripts/build.ps1:
/// with the bar half full, a press of F starts it and takes its price; the HUD mark shows it running, combined fire
/// costs no extra while it runs and the bar recharges as many times as fast as the data says; once it ends, the HUD
/// shows its aftermath and the bar does not recharge; F during the cooldown does nothing; its start and its end ask for
/// their sounds. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class OverchargeCheck : Node
{
    /// <summary>The id of the balanced hull in game/data/hulls.json, the one with Overcharge.</summary>
    private const string BalancedHull = "balanced";

    private const string SignatureHudPath = "Hud/Signature";

    /// <summary>Energy in the bar before F is pressed, so the recharge has room to show.</summary>
    private const double StartEnergy = 50;

    /// <summary>Physics frames over which the recharge is measured.</summary>
    private const int MeasureFrames = 30;

    /// <summary>Energy the measured recharge may differ from the expected one.</summary>
    private const double EnergyTolerance = 0.5;

    /// <summary>Physics frames to wait at most for Overcharge to run out (it runs 4 s in the data).</summary>
    private const int MaxRunFrames = 600;

    /// <summary>Frames to wait for the HUD to show a change in the fight.</summary>
    private const int HudFrames = 2;

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetHeld(Key.F, false);
        GD.Print(passed ? "Overcharge check passed." : "Overcharge check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, BalancedHull);
        var hud = check?.Fight.GetParent()?.GetNodeOrNull<SignatureHudView>(SignatureHudPath);
        if (check?.Hull.Signature is not { Overcharge: { } overcharge } signature || hud is null)
        {
            return CheckTools.Report(false, $"The balanced hull has no Overcharge in its data, or the arena has no {SignatureHudPath}.");
        }

        var fight = check.Fight;
        var ready = CheckTools.Report(hud.Visible && hud.PhaseShown == SignaturePhase.Ready, $"The HUD shows {signature.Name} ready ({hud.PhaseShown}, visible {hud.Visible}).");
        fight.Change(state => state with { Ship = state.Ship with { Energy = state.Ship.Energy with { Amount = StartEnergy } } });
        await PressF();
        var started = Started(fight, hud, signature);

        CheckTools.PressAndRelease(screen, Key.Key2, alt: true);
        await CheckTools.WaitPhysicsFrames(this, 1);
        var free = CheckTools.Report(fight.State!.Armament.Active.IsCombined && fight.CombinedFireFactor == 1, $"Slots 1 and 2 combined while it runs: combined fire multiplies the energy by {fight.CombinedFireFactor} (expected 1).");
        var fast = await RechargeIs(fight, check.Hull.Energy.RechargePerSecond * overcharge.RechargeFactor, "while it runs");

        var ended = await RunOut(fight, hud);
        var stalled = await RechargeIs(fight, 0, "in its aftermath");
        await PressF();
        var refused = CheckTools.Report(!fight.Current.Signature.IsRunning, $"F during the cooldown starts nothing ({fight.Current.Signature.Phase}).");
        var sounds = check.Sounds.Report(signature.Name, FightSounds.Overcharge, FightSounds.OverchargeEnd);
        return ready & started & free & fast & ended & stalled & refused & sounds;
    }

    /// <summary>
    /// Holds F for two physics frames and lets it go; then waits two frames, so the HUD shows the result (it updates in
    /// its frame's process step, which runs after the frame's signal).
    /// </summary>
    private async Task PressF()
    {
        CheckTools.SetHeld(Key.F, true);
        await CheckTools.WaitPhysicsFrames(this, 2);
        CheckTools.SetHeld(Key.F, false);
        await CheckTools.WaitPhysicsFrames(this, 1);
        await CheckTools.WaitFrames(this, HudFrames);
    }

    /// <summary>Reports whether Overcharge runs, shown on the HUD, and took its price from the half-full bar.</summary>
    private bool Started(FightNode fight, SignatureHudView hud, SignatureParameters signature)
    {
        var ship = fight.Current;
        var paid = ship.Energy.Amount < StartEnergy - (signature.Energy / 2);
        var passed = ship.Signature.IsRunning && hud.PhaseShown == SignaturePhase.Running && paid;
        return CheckTools.Report(passed, $"F starts {signature.Name}: {ship.Signature.Phase} in the fight, {hud.PhaseShown} on the HUD, the bar at {ship.Energy.Amount:0.#} from {StartEnergy}.");
    }

    /// <summary>Reports whether the bar gains the given energy per second, with nothing drawing from it.</summary>
    private async Task<bool> RechargeIs(FightNode fight, double perSecond, string when)
    {
        var before = fight.Current.Energy.Amount;
        await CheckTools.WaitPhysicsFrames(this, MeasureFrames);
        var gained = fight.Current.Energy.Amount - before;
        var expected = perSecond * MeasureFrames / Engine.PhysicsTicksPerSecond;
        return CheckTools.Report(System.Math.Abs(gained - expected) < EnergyTolerance, $"The bar recharges {gained:0.##} in {MeasureFrames} frames {when} (expected {expected:0.##}).");
    }

    /// <summary>Waits for Overcharge to run out and reports whether the HUD then shows its aftermath.</summary>
    private async Task<bool> RunOut(FightNode fight, SignatureHudView hud)
    {
        for (var frame = 0; frame < MaxRunFrames && fight.Current.Signature.IsRunning; frame++)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        await CheckTools.WaitFrames(this, HudFrames);
        var passed = fight.Current.Signature.Phase == SignaturePhase.Afterward && hud.PhaseShown == SignaturePhase.Afterward;
        return CheckTools.Report(passed, $"It runs out into its aftermath: {fight.Current.Signature.Phase} in the fight, {hud.PhaseShown} on the HUD.");
    }
}
