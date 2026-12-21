using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Core has no engine types, so its vectors and colors are converted at the edge between the rules and the nodes.</summary>
public static class VectorConversions
{
    public static Vector2 ToGodot(this Vec2 vector)
    {
        return new Vector2((float)vector.X, (float)vector.Y);
    }

    /// <summary>A color of the art data, red, green and blue as its checks made sure (decision 0049), at full opacity.</summary>
    public static Color ToGodot(this IReadOnlyList<double> color)
    {
        return new Color((float)color[0], (float)color[1], (float)color[2]);
    }

    public static Vec2 ToCore(this Vector2 vector)
    {
        return new Vec2(vector.X, vector.Y);
    }
}
