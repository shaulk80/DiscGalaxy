using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: the rendered sprites and textures in res://art/spike, made by the sprite bake (game/tools/SpriteBake).
/// A hull's sprite is cut to its outline in the data (hull size 2x, decision 0017). A missing file is null, so the
/// painter falls back to drawing that thing in code.
/// </summary>
public static class SpikeSprites
{
    public const string Folder = "res://art/spike";

    public const string ShipId = "ship";

    public const string RockId = "rock";

    public const string BackdropId = "backdrop";

    private static readonly Dictionary<string, Texture2D?> Loaded = [];

    /// <summary>The sprite of a hull ("ship" or an enemy's id) or a texture, such as res://art/spike/ship.png.</summary>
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
