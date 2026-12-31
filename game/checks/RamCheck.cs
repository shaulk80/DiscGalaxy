using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of Ram, the heavy hull's signature system (decision 0034), run headless by scripts/build.ps1: the HUD
/// shows it ready; with the ship placed at rest a little way from a practice drone, its nose square to it and the mouse
/// on it, a press of F takes its price, shows it running and lunges the ship at the drone at the ram's speed; the ram
/// meets the drone, which takes the ram's damage (or breaks), the ram stops at once and the ship's hull stays whole; the start and the hit ask for
/// their sounds. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class RamCheck : Node
{
    /// <summary>The id of the heavy hull in game/data/hulls.json, the one with Ram.</summary>
    private const string HeavyHull = "heavy";

    private const string SignatureHudPath = "Hud/Signature";

    /// <summary>Pixels from the drone's center to the ship's at the start: far enough to see the lunge run, within its reach (950 px/s for 0.6 s).</summary>
    private const double StartDistance = 380;

    /// <summary>Physics frames to wait at most for the ram to meet the drone (it runs 0.6 s, 36 frames).</summary>
    private const int MaxRamFrames = 40;

    /// <summary>Energy the bar may regain in the frames between F and the look at it.</summary>
    private const double PriceTolerance = 3;

    /// <summary>Share of the ram's speed the ship must have in the frames after F (the aether's drag takes a little).</summary>
    private const double SpeedShare = 0.9;

    /// <summary>Largest angle, in radians, between the lunge and the line from the ship to the drone.</summary>
    private const double LungeTolerance = 0.15;

    /// <summary>Physics frames the mouse rests on the drone before F, so the camera has followed the placed ship.</summary>
    private const int AimFrames = 3;

    /// <summary>Frames to wait for the HUD to show a change in the fight.</summary>
    private const int HudFrames = 2;

    private readonly List<BodyHit> _rams = [];

    public override async void _Ready()
    {
        var passed = await RunSteps(CheckTools.AddGameViewport(this));
        CheckTools.SetHeld(Key.F, false);
        GD.Print(passed ? "Ram check passed." : "Ram check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var check = await HullCheckFight.Start(this, screen, HeavyHull);
        var hud = check?.Fight.GetParent()?.GetNodeOrNull<SignatureHudView>(SignatureHudPath);
        if (check?.Hull.Signature is not { Ram: { } ram } signature || hud is null)
        {
            return CheckTools.Report(false, $"The heavy hull has no Ram in its data, or the arena has no {SignatureHudPath}.");
        }

        var fight = check.Fight;
        var ready = CheckTools.Report(hud.Visible && hud.PhaseShown == SignaturePhase.Ready, $"The HUD shows {signature.Name} ready ({hud.PhaseShown}, visible {hud.Visible}).");
        if (fight.State?.Targets.FirstOrDefault(target => !target.IsBroken) is not { } drone)
        {
            return CheckTools.Report(false, "The training fight has a practice drone to ram.");
        }

        fight.Stepped += step => _rams.AddRange(step.Rams);
        var before = drone.Hull;
        var index = fight.State.Targets.ToList().IndexOf(drone);
        PlaceAside(fight, drone.Position);
        Vec2 DronePosition() => fight.State!.Targets[index].Position;
        await CheckTools.AimAt(this, screen, DronePosition, AimFrames);
        var energy = fight.Current.Energy.Amount;
        await PressF();
        var started = Started(fight, hud, signature, ram, energy) & AtTheDrone(fight, DronePosition());
        var hit = await Rammed(fight, ram, index, before);
        var sounds = check.Sounds.Report(signature.Name, FightSounds.Ram, _rams.Any(rammed => rammed.BrokeTarget) ? FightSounds.Kill : FightSounds.RamHit);
        return ready & started & hit & sounds;
    }

    /// <summary>Puts the ship at rest <see cref="StartDistance"/> from the point, on the side toward the arena's center, nose square to it.</summary>
    private static void PlaceAside(FightNode fight, Vec2 point)
    {
        var inward = point.Length > 0 ? point * (-1 / point.Length) : new Vec2(-1, 0);
        var start = point + (inward * StartDistance);
        fight.Place(new ShipState(start, Vec2.Zero, (point - start).Angle + (System.Math.PI / 2)));
    }

    /// <summary>Reports whether the ship flies at the drone, its nose still off to the side.</summary>
    private static bool AtTheDrone(FightNode fight, Vec2 drone)
    {
        var motion = fight.Current.Motion;
        var toward = (drone - motion.Position).Angle;
        var off = System.Math.Abs(System.Math.IEEERemainder(motion.Velocity.Angle - toward, System.Math.Tau));
        var nose = System.Math.Abs(System.Math.IEEERemainder(motion.Heading - toward, System.Math.Tau));
        return CheckTools.Report(off < LungeTolerance && nose > 1, $"The lunge flies {off:0.###} rad off the line to the drone (at most {LungeTolerance}), the nose {nose:0.##} rad off it.");
    }

    /// <summary>Holds F for one physics frame and lets it go, then lets the HUD show the result.</summary>
    private async Task PressF()
    {
        CheckTools.SetHeld(Key.F, true);
        await CheckTools.WaitPhysicsFrames(this, 1);
        CheckTools.SetHeld(Key.F, false);
        await CheckTools.WaitFrames(this, HudFrames);
    }

    /// <summary>Reports whether Ram runs, shown on the HUD, took its price and lunges the ship at about its speed.</summary>
    private static bool Started(FightNode fight, SignatureHudView hud, SignatureParameters signature, RamParameters ram, double energy)
    {
        var ship = fight.Current;
        var paid = ship.Energy.Amount <= energy - signature.Energy + PriceTolerance;
        var speed = ship.Motion.Velocity.Length;
        var passed = speed >= ram.Speed * SpeedShare && paid && ship.Signature.IsRunning && hud.PhaseShown == SignaturePhase.Running;
        return CheckTools.Report(passed, $"F starts {signature.Name}: {ship.Signature.Phase}, {hud.PhaseShown} on the HUD, speed {speed:0} (ram {ram.Speed:0}), the bar at {ship.Energy.Amount:0.#} from {energy:0.#}.");
    }

    /// <summary>Waits for the ram to meet the drone; reports the damage it took, that the ram stopped, and that the ship took none.</summary>
    private async Task<bool> Rammed(FightNode fight, RamParameters ram, int index, double before)
    {
        for (var frame = 0; frame < MaxRamFrames && _rams.Count == 0; frame++)
        {
            await CheckTools.WaitPhysicsFrames(this, 1);
        }

        var state = fight.State!;
        var target = state.Targets[index];
        var expected = System.Math.Max(0, before - ram.Damage);
        var met = _rams.Count == 1 && _rams[0].TargetIndex == index && !_rams[0].Shielded;
        var damaged = System.Math.Abs(target.Hull - expected) < 0.001;
        var passed = met && damaged && !state.Ship.Signature.IsRunning && state.Ship.Hull == fight.HullPoints && state.Damage.ByTotal.Count == 0;
        return CheckTools.Report(passed, $"The ram meets the drone: {_rams.Count} ram hits, its hull {before:0.#} to {target.Hull:0.#} (expected {expected:0.#}), Ram {state.Ship.Signature.Phase}, the ship's hull {state.Ship.Hull:0.#} of {fight.HullPoints:0.#}.");
    }
}
