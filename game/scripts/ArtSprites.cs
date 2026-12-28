using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The rendered sprites and textures in res://art, made by the sprite bake (game/tools/SpriteBake, steps in
/// docs/art-pipeline.md). A hull's sprite is cut to its outline in the data (decision 0017); a player hull's sprite
/// has the hull's id in hulls.json (decision 0031), a piece of debris its kind's id in debris.json (decision 0068). A missing file is null, so the painter falls back to drawing that
/// thing in code.
/// </summary>
public static class ArtSprites
{
    public const string Folder = "res://art";

    /// <summary>A practice drone's sprite; a turret, a drone with a gun, has its own.</summary>
    public const string DroneId = "drone";

    public const string TurretId = "turret";

    public const string RockId = "rock";

    public const string BackdropId = "backdrop";

    private static readonly Dictionary<string, Texture2D?> Loaded = [];

    /// <summary>Corners of a drone's round hull when its sprite is cut and drawn (<see cref="DiscGalaxy.Core.Polygon.Round"/>).</summary>
    public const int DroneCorners = 64;

    /// <summary>The sprite of a hull (a player hull's id, "drone", "turret" or an enemy's id) or a texture, such as res://art/balanced.png.</summary>
    public static string Path(string id)
    {
        return $"{Folder}/{id}.png";
    }

    /// <summary>The sprite of a hull or a texture by its id; null when the file is missing.</summary>
    public static Texture2D? Sprite(string id)
    {
        var path = Path(id);
        if (!Loaded.TryGetValue(path, out var texture))
        {
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Loaded[path] = texture;
        }

        return texture;
    }
}
