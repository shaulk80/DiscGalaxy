using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Reads and writes the player's settings file in the user folder (decision 0020).</summary>
public static class SettingsFile
{
    /// <summary>The player's own file: %APPDATA%\DiscGalaxy\settings.json on Windows (project.godot's custom user folder).</summary>
    public const string DefaultPath = "user://settings.json";

    /// <summary>The saved settings; the defaults when no file was saved yet (a first start).</summary>
    public static Result<PlayerSettings> Load(string path)
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            return Result<PlayerSettings>.Ok(PlayerSettings.Defaults);
        }

        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return Result<PlayerSettings>.Fail($"Cannot open {path}: {Godot.FileAccess.GetOpenError()}");
        }

        var parsed = PlayerSettings.Parse(file.GetAsText());
        return parsed.IsSuccess ? parsed : Result<PlayerSettings>.Fail($"{path}: {parsed.Error}");
    }

    /// <summary>Writes the settings, making the file's folder when it is missing; gives back what was saved.</summary>
    public static Result<PlayerSettings> Save(string path, PlayerSettings settings)
    {
        var folder = ProjectSettings.GlobalizePath(path.GetBaseDir());
        var made = Godot.DirAccess.MakeDirRecursiveAbsolute(folder);
        if (made != Error.Ok)
        {
            return Result<PlayerSettings>.Fail($"Cannot make the folder {folder}: {made}");
        }

        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
        if (file is null)
        {
            return Result<PlayerSettings>.Fail($"Cannot write {path}: {Godot.FileAccess.GetOpenError()}");
        }

        file.StoreString(settings.ToJson());
        return Result<PlayerSettings>.Ok(settings);
    }
}
