using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the arena view, run headless by scripts/build.ps1: flies the ship with W and D, then steps
/// through every camera and style with F2 and F3, and dust trails on and off with F4, expecting each view in
/// turn. Exit code 0 on success.
/// Run in a window with <c>-- --screenshots=&lt;folder&gt;</c> to save one picture per combination.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class ArenaViewCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string ScreenshotsArgument = "--screenshots=";

    private const int FramesBetweenSteps = 20;

    private SubViewport? _screen;

    private ArenaScreen? _arena;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        CheckTools.SetHeld(Key.W, false);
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
        if (!await FlyAndExpectMotion())
        {
            return false;
        }

        return await StepThroughViews();
    }

    private async Task<bool> FlyAndExpectMotion()
    {
        CheckTools.SetHeld(Key.W, true);
        CheckTools.SetHeld(Key.D, true);
        await CheckTools.WaitPhysicsFrames(this, FramesBetweenSteps);
        CheckTools.SetHeld(Key.D, false);
        await CheckTools.WaitPhysicsFrames(this, FramesBetweenSteps);

        var ship = _arena!.GetNodeOrNull<ShipNode>("Ship");
        var speed = ship?.WorldVelocity.Length() ?? 0;
        if (speed <= 0 || Mathf.IsZeroApprox(ship!.Rotation))
        {
            GD.PushError($"Flight: W and D did not move and turn the ship (speed {speed}).");
            return false;
        }

        GD.Print($"Flight: the ship moves at {speed:0} px/s and has turned.");
        return true;
    }

    private async Task<bool> StepThroughViews()
    {
        var folder = ScreenshotFolder();

        // Mouse near the bottom right corner, so the lead camera has somewhere to lead.
        _screen!.PushInput(new InputEventMouseMotion { Position = (Vector2)_screen.Size * 0.85f });
        var start = ViewOptions.Default;
        foreach (var camera in ValuesFrom(start.Camera))
        {
            foreach (var style in ValuesFrom(start.Style))
            {
                if (!Expect(start with { Camera = camera, Style = style }))
                {
                    return false;
                }

                await CheckTools.WaitFrames(this, FramesBetweenSteps);
                SaveScreenshot(folder, camera, style);
                CheckTools.PressAndRelease(_screen!, Key.F3);
            }

            CheckTools.PressAndRelease(_screen!, Key.F2);
        }

        CheckTools.PressAndRelease(_screen!, Key.F4);
        if (!Expect(start.WithTrailsToggled()))
        {
            return false;
        }

        CheckTools.PressAndRelease(_screen!, Key.F4);
        return Expect(start);
    }

    /// <summary>All values of the enum in declaration order, starting at the given one and wrapping around.</summary>
    private static T[] ValuesFrom<T>(T first)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        var offset = Array.IndexOf(values, first);
        return [.. values.Skip(offset), .. values.Take(offset)];
    }

    private bool Expect(ViewOptions expected)
    {
        if (_arena!.View == expected)
        {
            GD.Print($"View: {expected.Camera}, {expected.Style}, dust trails {expected.DustTrails} as expected.");
            return true;
        }

        GD.PushError($"View: expected {expected}, got {_arena.View}.");
        return false;
    }

    private void SaveScreenshot(string? folder, CameraMode camera, VisualStyle style)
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

        var path = folder.PathJoin($"{camera}-{style}.png");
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
