using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a blast missile and its exhaust: a pale body with a glowing magenta warhead band, a flickering
/// white-hot flame out of its tail, and the trail of puffs it leaves (<see cref="ShotEffects"/>), each hot and
/// bright as it leaves the flame, then a widening wisp of smoke that fades. A heavier missile
/// (<see cref="ShotWeight"/>) is larger.
/// </summary>
public static class MissileArt
{
    /// <summary>Pixels from the missile's position (its nose) to its tail, at weight 1.</summary>
    public const float BodyLength = 14;

    private const float BodyHalfWidth = 2.6f;

    private const float FlameLength = 11;

    private const ulong FlameSalt = 0xF1A3;

    /// <summary>Share of a puff's life it glows hot before it turns to smoke.</summary>
    private const float HotShare = 0.15f;

    private static readonly Color Body = new(0.62f, 0.62f, 0.7f);

    private static readonly Color BodyEdge = new(0.85f, 0.85f, 0.95f);

    /// <summary>The warhead band: the missile's magenta (<see cref="ShotColors.Missile"/>), bright enough to bloom without washing out to white.</summary>
    private static readonly Color Warhead = new(1.8f, 0.55f, 1.5f);

    private static readonly Color Flame = new(1f, 0.6f, 0.25f);

    private static readonly Color FlameCore = new(3f, 2.4f, 1.6f);

    private static readonly Color Smoke = new(0.55f, 0.5f, 0.6f);

    /// <summary>The missile's tail, where its flame and trail start, from its position and velocity.</summary>
    public static Vector2 Tail(Vector2 position, Vector2 velocity, float weight)
    {
        return position - (velocity.Normalized() * BodyLength * Scale(weight));
    }

    public static void Draw(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight)
    {
        var scale = Scale(weight);
        var forward = velocity.Normalized();
        var side = forward.Orthogonal() * BodyHalfWidth * scale;
        var tail = Tail(position, velocity, weight);
        var flame = tail - (forward * FlameLength * scale * (0.7f + (0.5f * GlowStroke.Flicker(FlameSalt))));
        GlowStroke.Draw(canvas, tail, flame, 3.2f * scale, 0, Flame with { A = 0.85f }, Flame with { A = 0 });
        GlowStroke.Draw(canvas, tail, tail.Lerp(flame, 0.6f), 1.3f * scale, 0, FlameCore, Flame with { A = 0 });
        Vector2[] hull = [position, tail + side + (forward * 2 * scale), tail + side, tail - side, tail - side + (forward * 2 * scale)];
        canvas.DrawColoredPolygon(hull, Body);
        canvas.DrawPolyline([.. hull, hull[0]], BodyEdge, 1, true);
        var band = position.Lerp(tail, 0.3f);
        GlowStroke.Draw(canvas, band - (forward * scale * 1.5f), band + (forward * scale * 1.5f), BodyHalfWidth * scale, BodyHalfWidth * scale * 0.7f, Warhead, Warhead);
    }

    /// <summary>A puff of the exhaust trail: hot and small as it leaves the flame, then smoke that widens and fades.</summary>
    public static void DrawPuff(CanvasItem canvas, FadingMark puff)
    {
        var age = puff.Progress;
        var fade = 1 - age;
        var radius = puff.Size * (0.35f + (0.65f * Mathf.Sqrt(age)));
        canvas.DrawCircle(puff.Position, radius, Smoke with { A = 0.28f * fade * fade });
        if (age < HotShare)
        {
            var heat = 1 - (age / HotShare);
            canvas.DrawCircle(puff.Position, radius * 0.6f, Flame with { A = 0.7f * heat });
        }
    }

    private static float Scale(float weight)
    {
        // A missile's weight comes from its blast damage (20 is weight 2, a swarm missile's 7 about 1.2); its body
        // grows more slowly, but enough that a swarm's small missiles read as small next to a blast missile.
        return 0.3f + (0.45f * weight);
    }
}
