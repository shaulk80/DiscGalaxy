using System;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a heavy hostile round (<see cref="MinWeight"/> and up, such as the Brakk gunship's) as a fast fireball, so a
/// big ship's shot looks as dangerous as it is (owner's hand test, 2026-12-09): a white-hot core in an orange ball
/// inside a flickering red halo, a flame tail along its path and two tongues of fire licking back from its sides.
/// Larger with its weight (<see cref="ShotWeight"/>); each fireball flickers on its own.
/// </summary>
public static class FireballArt
{
    /// <summary>Hostile rounds from this weight up are fireballs (20 damage); lighter ones stay tracers.</summary>
    public const float MinWeight = 2f;

    /// <summary>Seconds of flight the flame tail shows, at weight 2: at 1000 px/s, 55 px.</summary>
    private const float TailSeconds = 0.055f;

    /// <summary>Pixels of the ball's radius per unit of weight.</summary>
    private const float RadiusPerWeight = 3.2f;

    private static readonly Color Core = new(3f, 2.4f, 1.4f);

    private static readonly Color Fire = new(1.7f, 0.6f, 0.15f);

    private static readonly Color Halo = new(1f, 0.15f, 0.08f);

    public static void Draw(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight)
    {
        var speed = velocity.Length();
        var forward = speed > 0 ? velocity / speed : Vector2.Right;
        var side = forward.Orthogonal();
        var radius = RadiusPerWeight * weight;
        var length = speed * TailSeconds * weight / MinWeight;
        // The velocity is fixed for a round, so it tells fireballs apart and each flickers on its own.
        var salt = ((ulong)BitConverter.SingleToUInt32Bits(velocity.X) << 32) | BitConverter.SingleToUInt32Bits(velocity.Y);
        var flicker = GlowStroke.Flicker(salt);
        var tail = position - (forward * length);
        GlowStroke.Draw(canvas, tail, position, 0, radius * 1.3f, Halo with { A = 0 }, Halo with { A = 0.6f });
        GlowStroke.Draw(canvas, position.Lerp(tail, 0.6f), position, 0, radius * 0.8f, Fire with { A = 0 }, Fire);
        foreach (var flank in (float[])[-1, 1])
        {
            var lick = GlowStroke.Flicker(salt ^ (ulong)(flank + 2));
            var start = position + (side * flank * radius * 0.5f);
            var end = start - (forward * length * (0.3f + (0.3f * lick))) + (side * flank * radius * 0.4f);
            GlowStroke.Draw(canvas, start, end, radius * 0.35f, 0, Fire, Halo with { A = 0 });
        }

        canvas.DrawCircle(position, radius * (1.7f + (0.4f * flicker)), Halo with { A = 0.22f });
        canvas.DrawCircle(position, radius * 1.15f, Fire with { A = 0.9f });
        canvas.DrawCircle(position + (forward * radius * 0.15f), radius * 0.6f, Core);
    }
}
