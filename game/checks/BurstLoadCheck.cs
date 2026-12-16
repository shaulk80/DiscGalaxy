using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Frame-time check of the explosions and blasts, run by hand in a window (it needs a GPU, so build.ps1, which runs
/// headless, does not run it): the training fight with three kills and six blasts drawn around the ship all the time
/// (<see cref="BurstOverlay"/>). It measures how long each frame takes and passes when 95 frames in 100 take no
/// longer than <see cref="SlowestFrameMs"/>, so the game holds 60 frames a second through such a moment. Headless it
/// reports that it was skipped. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class BurstLoadCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 30;

    private const int MeasuredFrames = 300;

    /// <summary>A 60 Hz frame is 16.7 ms; a little room for the timer.</summary>
    private const double SlowestFrameMs = 20;

    public override async void _Ready()
    {
        if (DisplayServer.GetName() == "headless")
        {
            GD.Print("Burst load check skipped: it needs a window and a GPU.");
            GetTree().Quit(0);
            return;
        }

        var screen = CheckTools.AddGameViewport(this);
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        if (arena is null)
        {
            CheckTools.Report(false, $"{ArenaScenePath} did not load as an arena screen.");
            GetTree().Quit(1);
            return;
        }

        arena.Setup(null, TrainingFight);
        screen.AddChild(arena);
        await CheckTools.WaitFrames(this, WarmupFrames);
        var nodes = ArenaNodes.Find(arena).Value;
        var fight = arena.GetNodeOrNull<FightNode>("Fight");
        if (nodes is null || fight?.State is null)
        {
            CheckTools.Report(false, "The arena has no combat view or no fight.");
            GetTree().Quit(1);
            return;
        }

        nodes.Combat.AddChild(new BurstOverlay { Center = fight.State.Ship.Motion.Position.ToGodot() });
        var passed = await MeasureFrames();
        GD.Print(passed ? "Burst load check passed." : "Burst load check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> MeasureFrames()
    {
        await CheckTools.WaitFrames(this, WarmupFrames);
        var milliseconds = new List<double>();
        var drawCalls = new List<double>();
        var last = Time.GetTicksUsec();
        for (var frame = 0; frame < MeasuredFrames; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var now = Time.GetTicksUsec();
            milliseconds.Add((now - last) / 1000.0);
            drawCalls.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
            last = now;
        }

        var sorted = milliseconds.OrderBy(ms => ms).ToList();
        var median = sorted[sorted.Count / 2];
        var slow = sorted[(int)(sorted.Count * 0.95)];
        var detail = $"median {median:0.0} ms, 95 in 100 within {slow:0.0} ms, slowest {sorted[^1]:0.0} ms, about {drawCalls.Average():0} draw calls a frame";
        return CheckTools.Report(slow <= SlowestFrameMs, $"Three kills and six blasts around the ship for {MeasuredFrames} frames: {detail} (at most {SlowestFrameMs} ms wanted).");
    }
}
