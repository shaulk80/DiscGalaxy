using System;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>Shared steps of the UI checks: a game-sized viewport, key presses, waiting for frames.</summary>
public static class CheckTools
{
    /// <summary>The id in game/data/hulls.json of the hull the checks fly when they pick their own weapons.</summary>
    public const string BalancedHull = "balanced";

    private const string ShotsArgument = "--shots=";

    /// <summary>
    /// Adds a viewport of the project's window size under the host. A headless window is 64x64, so the game
    /// runs in this viewport instead; the container only makes it visible when a check runs in a window.
    /// </summary>
    public static SubViewport AddGameViewport(Node host)
    {
        var width = ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32();
        var height = ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32();
        var screen = new SubViewport { Size = new Vector2I(width, height) };
        var container = new SubViewportContainer();
        container.AddChild(screen);
        host.AddChild(container);
        return screen;
    }

    /// <param name="alt">Alt is held with the key, as in Alt+1.</param>
    public static void PressAndRelease(SubViewport screen, Key key, bool alt = false)
    {
        bool[] pressStates = [true, false];
        foreach (var pressed in pressStates)
        {
            var keyEvent = KeyEvent(key, pressed);
            keyEvent.AltPressed = alt;
            screen.PushInput(keyEvent);
        }
    }

    /// <summary>
    /// Holds or releases a key for code that polls the keyboard (Input.IsPhysicalKeyPressed). Parsed events are
    /// buffered until the next frame, so the buffer is flushed: the very next physics step sees the new state.
    /// </summary>
    public static void SetHeld(Key key, bool held)
    {
        Input.ParseInputEvent(KeyEvent(key, held));
        Input.FlushBufferedEvents();
    }

    /// <summary>Holds or releases a mouse button for code that polls it (Input.IsMouseButtonPressed), like <see cref="SetHeld"/>.</summary>
    public static void SetMouseHeld(MouseButton button, bool held)
    {
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = held });
        Input.FlushBufferedEvents();
    }

    /// <summary>
    /// Moves the mouse over a control of the <see cref="AddGameViewport"/> viewport and clicks it. A button takes a click
    /// only from a mouse it knows to be over it, which needs events that come in through the window, as the player's do;
    /// the headless window is made as large as the game's for that.
    /// </summary>
    public static async Task Click(Node host, SubViewport screen, Control control)
    {
        host.GetWindow().Size = screen.Size;
        await WaitFrames(host, 1);
        var spot = control.GetGlobalRect().GetCenter();
        Input.ParseInputEvent(new InputEventMouseMotion { Position = spot, GlobalPosition = spot });
        await WaitFrames(host, 1);
        bool[] pressStates = [true, false];
        foreach (var pressed in pressStates)
        {
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = spot, GlobalPosition = spot });
            await WaitFrames(host, 1);
        }
    }

    public static async Task WaitFrames(Node host, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    public static async Task WaitPhysicsFrames(Node host, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>Waits until the fight shows what is asked for; false when it ends, or the frames run out, before that.</summary>
    public static async Task<bool> WaitUntil(Node host, FightNode fight, int maxFrames, Func<bool> reached)
    {
        for (var frame = 0; frame < maxFrames && fight.State?.Outcome is null; frame++)
        {
            if (reached())
            {
                return true;
            }

            await WaitPhysicsFrames(host, 1);
        }

        return false;
    }

    /// <summary>Takes a viewport of <see cref="AddGameViewport"/> away, so its fight does not run on beside the next one.</summary>
    public static void CloseViewport(SubViewport screen)
    {
        screen.GetParent().QueueFree();
    }

    /// <summary>
    /// Keeps the mouse on a world point for some physics frames, asking for the point every frame (the camera leads
    /// toward the mouse and the target may move, so its spot on the screen moves).
    /// </summary>
    public static async Task AimAt(Node host, SubViewport screen, Func<Vec2> point, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            screen.PushInput(new InputEventMouseMotion { Position = screen.GetCanvasTransform() * point().ToGodot() });
            await WaitPhysicsFrames(host, 1);
        }
    }

    /// <summary>
    /// Saves the screen as &lt;name&gt;.png in the folder given as "-- --shots=&lt;folder&gt;"; does nothing without it, or
    /// headless, where the screen is empty.
    /// </summary>
    public static void SaveShot(SubViewport screen, string name)
    {
        var folder = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(ShotsArgument))?[ShotsArgument.Length..];
        var image = folder is null ? null : screen.GetTexture().GetImage();
        if (folder is null || image is null || image.IsEmpty())
        {
            return;
        }

        var path = System.IO.Path.Combine(folder, $"{name}.png");
        var error = image.SavePng(path);
        Report(error == Error.Ok, $"Screenshot {path}: {error}.");
    }

    /// <summary>Prints a passed step, or pushes a failed one as an error; returns whether it passed.</summary>
    public static bool Report(bool passed, string text)
    {
        if (passed)
        {
            GD.Print($"Pass. {text}");
        }
        else
        {
            GD.PushError($"FAIL. {text}");
        }

        return passed;
    }

    private static InputEventKey KeyEvent(Key key, bool pressed)
    {
        return new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed };
    }
}
