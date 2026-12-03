using System;
using System.IO;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Build tool, run headless by scripts/build.ps1: writes <see cref="GodotNotices"/> to the file named after "--"
/// on the command line and exits with code 0, or 1 when there is no path or the file cannot be written.
/// Not exported (export_presets.cfg excludes tools/).
/// </summary>
public partial class GodotNoticesWriter : Node
{
    public override void _Ready()
    {
        GetTree().Quit(Write() ? 0 : 1);
    }

    private static bool Write()
    {
        var arguments = OS.GetCmdlineUserArgs();
        if (arguments.Length != 1)
        {
            GD.PushError("Usage: godot --headless --path game res://tools/WriteGodotNotices.tscn -- <output file>");
            return false;
        }

        var path = arguments[0];
        try
        {
            File.WriteAllText(path, GodotNotices.Build());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            GD.PushError($"Cannot write the Godot notices to {path}: {exception}");
            return false;
        }

        GD.Print($"Godot notices written to {path}.");
        return true;
    }
}
