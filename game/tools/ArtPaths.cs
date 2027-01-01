using System.IO;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Where the sprite bake reads and writes, as file system paths. The source folder holds a .gdignore,
/// so Godot neither imports nor exports the workflows, blockouts and raw renders; only the cut sprites in
/// <see cref="ArtSprites.Folder"/> reach the game.
/// </summary>
public static class ArtPaths
{
    public static string Source => ProjectSettings.GlobalizePath($"{ArtSprites.Folder}/source");

    public static string Subjects => Path.Combine(Source, "subjects.json");

    public static string HullWorkflow => Path.Combine(Source, "workflows", "hull-edit.json");

    public static string TextureWorkflow => Path.Combine(Source, "workflows", "texture.json");

    /// <summary>The texture workflow that paints over a layout instead of starting from nothing.</summary>
    public static string LayoutWorkflow => Path.Combine(Source, "workflows", "texture-from-layout.json");

    /// <summary>The coarse shapes and colors a texture is painted over (<see cref="TextureSubject.Denoise"/>).</summary>
    public static string Layout(string id)
    {
        return Path.Combine(Source, "layouts", $"{id}.png");
    }

    public static string Blockout(string id)
    {
        return Path.Combine(Source, "blockouts", $"{id}.png");
    }

    public static string Render(string id)
    {
        return Path.Combine(Source, "renders", $"{id}.png");
    }

    /// <summary>A candidate outline's sprite (<see cref="HullSubject.Hull"/>), kept out of the game.</summary>
    public static string Candidate(string id)
    {
        return Path.Combine(Source, "candidates", $"{id}.png");
    }

    /// <summary>A game file, such as <see cref="ArtSprites.Path"/> gives, on the file system.</summary>
    public static string Game(string resourcePath)
    {
        return ProjectSettings.GlobalizePath(resourcePath);
    }
}
