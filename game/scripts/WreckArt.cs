using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a wreck (<see cref="Wreck"/>) as its own sprite in pieces: they fly apart and turn, white-hot at the break,
/// cooling to charred with glowing torn edges, and fade out. The wreck drifts on with the speed it had, slowing down.
/// Colors above 1 bloom with the 2D glow.
/// </summary>
public static class WreckArt
{
    /// <summary>Per second: how fast the wreck and its pieces lose their speed.</summary>
    private const float Slowing = 1.5f;

    /// <summary>The pieces cool from white-hot to charred until this share of the wreck's time.</summary>
    private const float HotUntil = 0.3f;

    /// <summary>The pieces fade out from this share of the wreck's time.</summary>
    private const float FadeFrom = 0.5f;

    private const float EdgeWidth = 1.5f;

    private static readonly Color Hot = new(2.6f, 2.4f, 2.2f);

    private static readonly Color Charred = new(0.55f, 0.48f, 0.45f);

    private static readonly Color Ember = new(2.2f, 0.9f, 0.25f);

    public static void Draw(CanvasItem canvas, Wreck wreck, Texture2D sprite)
    {
        var seconds = (float)wreck.Mark.Age;
        var progress = wreck.Mark.Progress;
        var travel = Travel(seconds);
        var center = wreck.Mark.Position + (wreck.Velocity * travel);
        var heat = Mathf.Clamp(1 - (progress / HotUntil), 0, 1);
        var alpha = progress < FadeFrom ? 1 : Mathf.Clamp((1 - progress) / (1 - FadeFrom), 0, 1);
        Color[] tint = [Charred.Lerp(Hot, heat) with { A = alpha }];
        var edge = Ember with { A = heat * alpha };
        foreach (var shard in wreck.Shards)
        {
            var shift = shard.Direction * shard.Speed * travel;
            var turn = shard.Spin * seconds;
            var corners = shard.Piece.Select(corner => center + (shard.Center + shift + (corner - shard.Center).Rotated(turn)).Rotated(wreck.Heading)).ToArray();
            canvas.DrawPolygon(corners, tint, shard.TextureCoordinates, sprite);
            if (heat > 0)
            {
                canvas.DrawPolyline([.. corners, corners[0]], edge, EdgeWidth, true);
            }
        }
    }

    /// <summary>
    /// Seconds of first speed covered after the given time, as the speed falls away (<see cref="Slowing"/>); the
    /// explosion over a wreck drifts with it (<see cref="ExplosionArt"/>).
    /// </summary>
    public static float Travel(float seconds)
    {
        return (1 - Mathf.Exp(-Slowing * seconds)) / Slowing;
    }
}
