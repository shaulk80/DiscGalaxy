using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the zoom (decision 0066), run headless by scripts/build.ps1 on the training fight. The fight starts with
/// the closest view; the mouse wheel steps through every level and stops at the widest and the closest. With the mouse
/// off the middle, so that the view leads, a step leaves the ship where it is on the screen. In the tactical pause the
/// wheel still zooms, and nothing else moves. Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen at
/// each level. Exit code 0 on success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ZoomCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    /// <summary>Enough for the lead (rate 4 per second) and a zoom step to settle.</summary>
    private const int SettleFrames = 150;

    /// <summary>Screen pixels the ship may be off its place after a step, for what the lead still had to go.</summary>
    private const float PlaceTolerance = 1;

    /// <summary>Near the arena's wall, so the pictures of the pause show that it is drawn as far as the wider view reaches.</summary>
    private static readonly ShipState NearTheWall = new(new Vec2(1700, 1100), Vec2.Zero, 0);

    private const double ScaleTolerance = 0.0001;

    private SubViewport? _screen;

    private ArenaScreen? _arena;

    private FightNode? _fight;

    public override async void _Ready()
    {
        // The check runs on while the tree is paused, as the arena root does.
        ProcessMode = ProcessModeEnum.Always;
        _screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps();
        GD.Print(passed ? "Zoom check passed." : "Zoom check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        _arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        _fight = _arena?.GetNodeOrNull<FightNode>("Fight");
        if (_arena is null || _fight is null)
        {
            return CheckTools.Report(false, $"{ArenaScenePath} did not load with a Fight node.");
        }

        _arena.Setup(null, TrainingFight);
        _screen!.AddChild(_arena);
        _screen.PushInput(new InputEventMouseMotion { Position = (Vector2)_screen.Size * new Vector2(0.8f, 0.3f) });
        await CheckTools.WaitFrames(this, SettleFrames);

        var levels = ArtStore.Current.Zoom.Levels;
        return Shows(levels[0], "At the start")
            & await StepsThroughTheLevels()
            & await ZoomsInThePause();
    }

    /// <summary>Down through every level and once more, then up again, so both ends are tried.</summary>
    private async Task<bool> StepsThroughTheLevels()
    {
        var levels = ArtStore.Current.Zoom.Levels;
        var passed = true;
        foreach (var level in levels.Skip(1).Append(levels[^1]))
        {
            passed &= await Turns(MouseButton.WheelDown, level);
        }

        foreach (var level in levels.Reverse().Skip(1).Append(levels[0]))
        {
            passed &= await Turns(MouseButton.WheelUp, level);
        }

        return passed;
    }

    private async Task<bool> ZoomsInThePause()
    {
        _fight!.Place(NearTheWall);
        await CheckTools.WaitFrames(this, 1);
        CheckTools.PressAndRelease(_screen!, Key.Space);
        await CheckTools.WaitFrames(this, 1);
        var before = _fight.State!;
        var zoomed = true;
        foreach (var level in ArtStore.Current.Zoom.Levels.Skip(1))
        {
            zoomed &= await Turns(MouseButton.WheelDown, level);
        }

        var after = _fight.State!;
        var still = after.Paused && GetTree().Paused && after.Seconds == before.Seconds;
        return CheckTools.Report(zoomed && still, $"In the pause: zoomed {zoomed}, fight still paused and no time passed {still}.");
    }

    /// <summary>One notch of the wheel shows the expected level, with the ship where it was on the screen.</summary>
    private async Task<bool> Turns(MouseButton wheel, double expected)
    {
        var before = ShipOnScreen();
        bool[] pressStates = [true, false];
        foreach (var pressed in pressStates)
        {
            _screen!.PushInput(new InputEventMouseButton { ButtonIndex = wheel, Pressed = pressed });
        }

        await CheckTools.WaitFrames(this, SettleFrames);
        var pause = GetTree().Paused ? "pause-" : string.Empty;
        CheckTools.SaveShot(_screen!, $"zoom-{pause}{wheel}-{expected:0.00}");
        var moved = ShipOnScreen().DistanceTo(before);
        return Shows(expected, wheel.ToString())
            & CheckTools.Report(moved <= PlaceTolerance, $"{wheel}: the ship moved {moved:0.00} px on the screen, at {ShipOnScreen()}.");
    }

    private bool Shows(double expected, string when)
    {
        var shown = _arena!.ZoomShown;
        var passed = shown is { } scale && System.Math.Abs(scale - expected) < ScaleTolerance;
        return CheckTools.Report(passed, $"{when}: zoom {shown}, expected {expected}.");
    }

    private Vector2 ShipOnScreen()
    {
        return _screen!.GetCanvasTransform() * _fight!.Current.Motion.Position.ToGodot();
    }
}
