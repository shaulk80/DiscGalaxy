using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the game shell, run headless by scripts/build.ps1: starts the real main scene, presses keys
/// through every screen and path, and exits with code 0 when each key led to the expected screen, 1 otherwise.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ShellFlowCheck : Node
{
    private const string MainScenePath = "res://scenes/Main.tscn";

    private const int FramesBetweenSteps = 3;

    private const float CenterTolerance = 2;

    private static readonly ShellCheckStep[] Steps =
    [
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.F7, Screen.Result, FightOutcome.Won),
        new(Key.Enter, Screen.Loadout),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.F8, Screen.Result, FightOutcome.Lost),
        new(Key.Escape, Screen.MainMenu),
        new(Key.Enter, Screen.Loadout),
        new(Key.Enter, Screen.Arena),
        new(Key.Escape, Screen.Result, FightOutcome.Fled),
        new(Key.Down, Screen.Result),
        new(Key.Enter, Screen.MainMenu),
        new(Key.Down, Screen.MainMenu),
        new(Key.Enter, Screen.Exit),
    ];

    private ScreenRouter? _router;

    private SubViewport? _screen;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Shell flow check passed." : "Shell flow check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var scene = GD.Load<PackedScene>(MainScenePath);
        _router = scene?.Instantiate() as ScreenRouter;
        if (_router is null)
        {
            GD.PushError($"{MainScenePath} did not load as a ScreenRouter.");
            return false;
        }

        // A headless window is 64x64; the game runs in a viewport of the project's window size instead.
        // The container only makes the game visible when the check is run in a window.
        _screen = new SubViewport { Size = ProjectWindowSize() };
        var container = new SubViewportContainer();
        container.AddChild(_screen);
        AddChild(container);
        _screen.AddChild(_router);
        await WaitFrames();
        if (!Expect(new ShellCheckStep(Key.None, Screen.MainMenu), 0) || !ExpectFocusCentered())
        {
            return false;
        }

        for (var index = 0; index < Steps.Length; index++)
        {
            var step = Steps[index];
            PressAndRelease(step.Key);
            if (!Expect(step, index + 1))
            {
                return false;
            }

            await WaitFrames();
        }

        return true;
    }

    private bool Expect(ShellCheckStep step, int number)
    {
        var state = _router!.State;
        var outcomeOk = step.Outcome is null || state.LastOutcome == step.Outcome;
        if (state.Screen == step.Expected && outcomeOk)
        {
            GD.Print($"Step {number} ({step.Key}): {state.Screen} as expected.");
            return true;
        }

        GD.PushError($"Step {number} ({step.Key}): expected {step.Expected} {step.Outcome}, got {state.Screen} {state.LastOutcome}.");
        return false;
    }

    private bool ExpectFocusCentered()
    {
        var focused = _screen!.GuiGetFocusOwner();
        if (focused is null)
        {
            GD.PushError("Layout: no control has keyboard focus on the main menu.");
            return false;
        }

        var centerX = focused.GetGlobalRect().GetCenter().X;
        var viewportCenterX = _screen.GetVisibleRect().GetCenter().X;
        if (Mathf.Abs(centerX - viewportCenterX) > CenterTolerance)
        {
            GD.PushError($"Layout: focused button is centered at x={centerX}, the window at x={viewportCenterX}.");
            return false;
        }

        GD.Print("Layout: main menu buttons are centered.");
        return true;
    }

    private void PressAndRelease(Key key)
    {
        bool[] pressStates = [true, false];
        foreach (var pressed in pressStates)
        {
            var inputEvent = new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed };
            _screen!.PushInput(inputEvent);
        }
    }

    private static Vector2I ProjectWindowSize()
    {
        var width = ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32();
        var height = ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32();
        return new Vector2I(width, height);
    }

    private async Task WaitFrames()
    {
        for (var frame = 0; frame < FramesBetweenSteps; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
