using Godot;

namespace DiscGalaxy.Game;

/// <summary>A short-lived mark of a hit (a spark, a break-up), drawn until its time is up.</summary>
/// <param name="Size">Pixels; how far the mark spreads.</param>
/// <param name="Age">Seconds since the hit.</param>
/// <param name="Duration">Seconds it is drawn.</param>
public sealed record FadingMark(Vector2 Position, float Size, double Age, double Duration)
{
    /// <summary>0 at the hit, 1 when it is gone.</summary>
    public float Progress => (float)(Age / Duration);
}
