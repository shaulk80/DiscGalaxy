using System.Text.Json.Nodes;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>A copy of the game's art files in the user folder, which a check may edit as the owner edits the real ones.</summary>
public static class ArtFolderCopy
{
    public const string Folder = "user://checks/art";

    /// <summary>Copies the game's art files, over what an earlier run left; gives back the folder.</summary>
    public static Result<string> Make()
    {
        var made = DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder));
        using var copy = DirAccess.Open(Folder);
        if (made != Error.Ok || copy is null)
        {
            return Result<string>.Fail($"Cannot make the folder {Folder}: {made}, {DirAccess.GetOpenError()}.");
        }

        foreach (var left in copy.GetFiles())
        {
            copy.Remove(left);
        }

        foreach (var name in DirAccess.GetFilesAt(DataFiles.ArtFolder))
        {
            var error = copy.Copy(DataFiles.ArtFolder.PathJoin(name), Folder.PathJoin(name));
            if (error != Error.Ok)
            {
                return Result<string>.Fail($"Cannot copy {name} to {Folder}: {error}.");
            }
        }

        return Result<string>.Ok(Folder);
    }

    /// <summary>Changes one value of an object in a file of the copy, such as "fill" of "mark" in mortar.json.</summary>
    public static Result<string> Set(string file, string group, string name, JsonNode value)
    {
        var path = Folder.PathJoin(file);
        var data = JsonNode.Parse(Godot.FileAccess.GetFileAsString(path));
        if (data?[group] is not JsonObject values)
        {
            return Result<string>.Fail($"{path} has no object '{group}'.");
        }

        values[name] = value;
        using var written = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
        if (written is null)
        {
            return Result<string>.Fail($"Cannot write {path}: {Godot.FileAccess.GetOpenError()}.");
        }

        written.StoreString(data.ToJsonString());
        return Result<string>.Ok(path);
    }
}
