using System;
using System.Threading.Tasks;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the arena view, run headless by scripts/build.ps1: the camera of decision 0003 leads toward the
/// mouse (moved to the bottom right, then the top left of the screen), and the old view keys F2 to F5 no longer
/// change it. Exit code 0 on success. The flight keys have their own check (<see cref="FlightCheck"/>).
/// Run in a window with <c>-- --screenshots=&lt;folder&gt;</c> to save a picture of each mouse spot.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ArenaViewCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ScreenshotsArgument = "--screenshots=";

    /// <summary>Enough for the eased lead to cover most of its way (rate 4 per second at 60 frames per second).</summary>
    private const int FramesToSettle = 60;

    /// <summary>The view must have moved at least this far (px) along each axis toward the mouse.</summary>
    private const float MinLead = 20;

    private static readonly Key[] OldViewKeys = [Key.F2, Key.F3, Key.F4, Key.F5];

    private SubViewport? _screen;

    private ArenaScreen? _arena;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Arena view check passed." : "Arena view check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var scene = GD.Load<PackedScene>(ArenaScenePath);
        _arena = scene?.Instantiate() as ArenaScreen;
        if (_arena is null)
        {
            GD.PushError($"{ArenaScenePath} did not load as an ArenaScreen.");
            return false;
        }

        _screen = CheckTools.AddGameViewport(this);
        _screen.AddChild(_arena);
        var folder = ScreenshotFolder();
        var topLeft = new Vector2(0.15f, 0.15f);
        return await LeadsToward(new Vector2(0.85f, 0.85f), "bottom-right", folder)
            && await LeadsToward(topLeft, "top-left", folder)
            && await IgnoresOldViewKeys(topLeft, folder);
    }

    /// <param name="spot">Where to put the mouse, as shares of the screen size.</param>
    private async Task<bool> LeadsToward(Vector2 spot, string name, string? folder)
    {
        var size = (Vector2)_screen!.Size;
        _screen.PushInput(new InputEventMouseMotion { Position = size * spot });
        await CheckTools.WaitFrames(this, FramesToSettle);
        SaveScreenshot(folder, name);

        var toward = (size * spot) - (size / 2);
        var offset = _arena!.CameraOffset ?? Vector2.Zero;
        var passed = Along(offset.X, toward.X) && Along(offset.Y, toward.Y);
        Report(passed, $"Mouse at {name}: the view leads toward it (camera offset {offset}).");
        return passed;
    }

    /// <summary>
    /// F2 to F5 switched camera, style, dust trails and flight assist during M1 and M2; now they do nothing. F2
    /// used to step to a camera without lead, so the view must still lead toward the mouse after them.
    /// </summary>
    private async Task<bool> IgnoresOldViewKeys(Vector2 spot, string? folder)
    {
        foreach (var key in OldViewKeys)
        {
            CheckTools.PressAndRelease(_screen!, key);
        }

        return await LeadsToward(spot, "top-left-after-F2-to-F5", folder);
    }

    private static bool Along(float offset, float toward)
    {
        return Math.Sign(offset) == Math.Sign(toward) && Math.Abs(offset) >= MinLead;
    }

    private static void Report(bool passed, string text)
    {
        if (passed)
        {
            GD.Print($"Pass. {text}");
        }
        else
        {
            GD.PushError($"FAIL. {text}");
        }
    }

    private void SaveScreenshot(string? folder, string name)
    {
        if (folder is null)
        {
            return;
        }

        var image = _screen!.GetTexture().GetImage();
        if (image is null || image.IsEmpty())
        {
            GD.PushWarning("Screenshots need a window; run the check without --headless.");
            return;
        }

        var path = folder.PathJoin($"arena-mouse-{name}.png");
        var error = image.SavePng(path);
        GD.Print(error == Error.Ok ? $"Saved {path}." : $"Cannot save {path}: {error}.");
    }

    private static string? ScreenshotFolder()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (!argument.StartsWith(ScreenshotsArgument, StringComparison.Ordinal))
            {
                continue;
            }

            var folder = argument[ScreenshotsArgument.Length..];
            var error = DirAccess.MakeDirRecursiveAbsolute(folder);
            if (error != Error.Ok)
            {
                GD.PushError($"Cannot create {folder}: {error}.");
                return null;
            }

            return folder;
        }

        return null;
    }
}
