using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the flight keys and the arena, run headless by scripts/build.ps1: for each
/// <see cref="FlightScenarios"/> and <see cref="BounceScenarios"/> entry it loads a fresh arena, holds the keys
/// and checks how the ship moved and what its energy did, and that the HUD energy bar shows the ship's energy.
/// Exit code 0 when every scenario passes.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class FlightCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 30;

    private const double EnergyBarTolerance = 0.02;

    /// <summary>Physics frames of one tap and of the pause after it: about 0.07 s at 60 steps a second.</summary>
    private const int TapFrames = 4;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var failures = 0;
        foreach (var scenario in Scenarios())
        {
            if (!await Run(scenario))
            {
                failures++;
            }
        }

        var passed = failures == 0;
        GD.Print(passed ? "Flight check passed." : $"Flight check FAILED: {failures} scenario(s).");
        GetTree().Quit(passed ? 0 : 1);
    }

    /// <summary>The key scenarios, then the bounce scenarios, built from the game's data (one scenario that fails when the data does not load).</summary>
    private static List<FlightScenario> Scenarios()
    {
        var ship = DataFiles.LoadShip();
        var arena = DataFiles.LoadArena();
        if (ship.Value is null || arena.Value is null)
        {
            var error = ship.Error ?? arena.Error;
            return [new FlightScenario($"Game data loads ({error})", [], [], 1, (_, _) => false)];
        }

        return [.. FlightScenarios.For(ship.Value.AssistMode), .. BounceScenarios.For(arena.Value, ship.Value.HullShape)];
    }

    private async Task<bool> Run(FlightScenario scenario)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate();
        var ship = arena?.GetNodeOrNull<FightNode>("Fight");
        if (arena is null || ship is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node.");
            arena?.QueueFree();
            return false;
        }

        _screen!.AddChild(arena);
        await Hold(scenario.Warmup, WarmupFrames);
        if (scenario.Start is { } start)
        {
            ship.Place(start);
        }

        var before = ship.Current;
        await Tap(scenario.Keys, scenario.Taps);
        await Hold(scenario.Taps > 0 ? [] : scenario.Keys, scenario.Frames);
        var after = ship.Current;
        await CheckTools.WaitFrames(this, 1);
        var shown = (arena as ArenaScreen)?.EnergyShown;
        arena.QueueFree();
        await CheckTools.WaitFrames(this, 1);

        var passed = scenario.Passes(before, after) && ShowsEnergy(shown, ship.Current.Energy);
        var report = $"{scenario.Name}: before {Describe(before)}, after {Describe(after)}, energy bar shows {shown:0.00}.";
        if (passed)
        {
            GD.Print($"Pass. {report}");
        }
        else
        {
            GD.PushError($"FAIL. {report}");
        }

        return passed;
    }

    private async Task Hold(Key[] keys, int frames)
    {
        foreach (var key in keys)
        {
            CheckTools.SetHeld(key, true);
        }

        await CheckTools.WaitPhysicsFrames(this, frames);
        foreach (var key in keys)
        {
            CheckTools.SetHeld(key, false);
        }
    }

    /// <summary>
    /// Taps the keys that many times, each press and each pause between presses <see cref="TapFrames"/> long, so
    /// two taps fall well inside the dash's double-tap window in hulls.json.
    /// </summary>
    private async Task Tap(Key[] keys, int taps)
    {
        for (var tap = 0; tap < taps; tap++)
        {
            if (tap > 0)
            {
                await CheckTools.WaitPhysicsFrames(this, TapFrames);
            }

            await Hold(keys, TapFrames);
        }
    }

    /// <summary>
    /// The HUD bar matches the ship's energy. The HUD updates once per drawn frame and the ship once per physics
    /// step, so a step's worth of difference is allowed.
    /// </summary>
    private static bool ShowsEnergy(double? shown, EnergyBar energy)
    {
        return shown is { } fraction && Math.Abs(fraction - energy.Fraction) < EnergyBarTolerance;
    }

    private static string Describe(Ship ship)
    {
        var motion = ship.Motion;
        var burning = ship.Afterburner.On ? ", burning" : string.Empty;
        var dashing = ship.Dash.Active ? $", dashing {ship.Dash.Direction}" : string.Empty;
        return $"velocity ({motion.Velocity.X:0.0}, {motion.Velocity.Y:0.0}), heading {motion.Heading:0.00}, energy {ship.Energy.Amount:0.0}{burning}{dashing}";
    }
}
