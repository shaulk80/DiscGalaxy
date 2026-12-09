using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hull's sprite (decision 0017) in its own frame, nose along +X, with the state it is in (<see cref="SpriteLook"/>):
/// burn marks as the hull falls (<see cref="ScorchArt"/>), a flash that keeps the sprite's details when it is hit
/// (white-hot on a target, red on the player's ship, <see cref="HullFlash"/>), a green pulse while it repairs itself.
/// Colors above 1 bloom with the 2D glow.
/// </summary>
public static class HullSprite
{
    /// <summary>Repair pulses per second.</summary>
    private const float RepairPulseRate = 1.5f;

    /// <summary>The sprite's colors are multiplied by this while flashing: bright parts go white and bloom, panel lines stay.</summary>
    private static readonly Color FlashModulate = new(2.6f, 2.4f, 2.2f);

    /// <summary>A white veil over the flashing hull, so a dark hull flashes as clearly as a light one.</summary>
    private static readonly Color FlashVeil = new(1.5f, 1.4f, 1.3f, 0.35f);

    /// <summary>The player's hull while flashing red: the sprite's whites go hot red, its panel lines stay.</summary>
    private static readonly Color HurtModulate = new(2.6f, 0.55f, 0.45f);

    /// <summary>A red veil over the player's flashing hull.</summary>
    private static readonly Color HurtVeil = new(1.6f, 0.15f, 0.1f, 0.45f);

    private static readonly Color RepairModulate = new(0.8f, 1.7f, 0.9f);

    /// <param name="hull">The corners in the hull's frame (nose along +X), as the sprite was cut.</param>
    public static void Draw(CanvasItem canvas, Vector2[] hull, Texture2D sprite, IReadOnlyList<ScorchMark> marks, SpriteLook look)
    {
        Color[] tint = [Modulate(look)];
        canvas.DrawPolygon(hull, tint, SpriteFrame.TextureCoordinates(hull), sprite);
        ScorchArt.Draw(canvas, marks, look.Condition);
        if (look.Flash != HullFlash.None)
        {
            canvas.DrawColoredPolygon(hull, look.Flash == HullFlash.Red ? HurtVeil : FlashVeil);
        }
    }

    private static Color Modulate(SpriteLook look)
    {
        if (look.Flash != HullFlash.None)
        {
            return look.Flash == HullFlash.Red ? HurtModulate : FlashModulate;
        }

        if (!look.Repairing)
        {
            return Colors.White;
        }

        var seconds = Time.GetTicksMsec() / 1000f;
        var pulse = 0.5f - (0.5f * Mathf.Cos(Mathf.Tau * RepairPulseRate * seconds));
        return Colors.White.Lerp(RepairModulate, pulse);
    }
}
