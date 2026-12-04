using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Core has no engine types, so its vectors are converted at the edge between the rules and the nodes.</summary>
public static class VectorConversions
{
    public static Vector2 ToGodot(this Vec2 vector)
    {
        return new Vector2((float)vector.X, (float)vector.Y);
    }

    public static Vec2 ToCore(this Vector2 vector)
    {
        return new Vec2(vector.X, vector.Y);
    }
}
