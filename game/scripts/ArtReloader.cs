using System;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A development tool on the arena's HUD: F9 reads the art files again (<see cref="ArtStore"/>), so a value judged by eye
/// is tuned in the running fight, also in the tactical pause. It says for a moment that they were read; when one is bad,
/// the old values stay and the error stays on the screen until the next F9. Only the arena of a game run from the
/// project folder has it (<see cref="IsAvailable"/>), not an exported one.
/// </summary>
public partial class ArtReloader : Label
{
    private const Key ReloadKey = Key.F9;

    /// <summary>Seconds the message of a good reload stays.</summary>
    private const double MessageSeconds = 2;

    /// <summary>Below the arena's portal line and legend.</summary>
    private static readonly Vector2 Corner = new(16, 184);

    /// <summary>Pixels an error may take in a line before it wraps.</summary>
    private const float LineWidth = 900;

    private static readonly Color DoneColor = new(0.6f, 1f, 0.7f);

    private static readonly Color ErrorColor = new(1f, 0.45f, 0.4f);

    /// <summary>Seconds until the message goes; null while there is none or it is an error.</summary>
    private double? _messageLeft;

    /// <summary>Raised when the files were read and the new values are in effect.</summary>
    public event Action? Reloaded;

    /// <summary>True when the game runs from the project folder with the editor's binary; an exported game has the files packed.</summary>
    public static bool IsAvailable => OS.HasFeature("editor");

    public override void _Ready()
    {
        Position = Corner;
        CustomMinimumSize = new Vector2(LineWidth, 0);
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (_messageLeft is not { } left)
        {
            return;
        }

        _messageLeft = left > delta ? left - delta : null;
        if (_messageLeft is null)
        {
            Text = string.Empty;
        }
    }

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: ReloadKey })
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Reload();
    }

    private void Reload()
    {
        var art = ArtStore.Reload();
        if (!art.IsSuccess)
        {
            GD.PushError(art.Error);
            Show($"Art files not reloaded, the old values stay. {art.Error}", ErrorColor, null);
            return;
        }

        Show("Art files reloaded.", DoneColor, MessageSeconds);
        Reloaded?.Invoke();
    }

    private void Show(string text, Color color, double? seconds)
    {
        Text = text;
        Modulate = color;
        _messageLeft = seconds;
    }
}
