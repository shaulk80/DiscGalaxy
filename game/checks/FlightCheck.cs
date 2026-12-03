using System;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the flight keys, run headless by scripts/build.ps1: for each <see cref="FlightScenarios"/> entry it
/// loads a fresh arena, holds the keys and checks how the ship moved. Exit code 0 when every scenario passes.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class FlightCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 30;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        _screen = CheckTools.AddGameViewport(this);
        var failures = 0;
        foreach (var scenario in FlightScenarios.All)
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

    private async Task<bool> Run(FlightScenario scenario)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate();
        var ship = arena?.GetNodeOrNull<ShipNode>("Ship");
        if (arena is null || ship is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Ship node.");
            arena?.QueueFree();
            return false;
        }

        _screen!.AddChild(arena);
        if (scenario.Assist is { } assist && !SelectAssist(ship, assist))
        {
            GD.PushError($"FAIL. {scenario.Name}: F5 never selected {assist} (ship has {ship.AssistMode}).");
            arena.QueueFree();
            return false;
        }

        await Hold(scenario.Warmup, WarmupFrames);
        var before = ship.State;
        await Hold(scenario.Keys, scenario.Frames);
        var after = ship.State;
        arena.QueueFree();
        await CheckTools.WaitFrames(this, 1);

        var passed = scenario.Passes(before, after);
        var report = $"{scenario.Name}: before {Describe(before)}, after {Describe(after)}.";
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

    /// <summary>Presses F5 until the ship flies with the given assist variant, at most once per variant.</summary>
    private bool SelectAssist(ShipNode ship, FlightAssistMode assist)
    {
        var variants = Enum.GetValues<FlightAssistMode>().Length;
        for (var press = 0; press < variants; press++)
        {
            if (ship.AssistMode == assist)
            {
                return true;
            }

            CheckTools.PressAndRelease(_screen!, Key.F5);
        }

        return ship.AssistMode == assist;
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

    private static string Describe(ShipState state)
    {
        return $"velocity ({state.Velocity.X:0.0}, {state.Velocity.Y:0.0}), heading {state.Heading:0.00}";
    }
}
