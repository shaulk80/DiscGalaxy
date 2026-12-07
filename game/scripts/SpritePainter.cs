using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The style picked in decision 0017, from the M5 spike: the player's ship and the Brakk gunship are sprites rendered by an image
/// model from their hull outlines and cut to them (<see cref="SpikeSprites"/>), asteroids are their outlines filled
/// with a rendered rock texture (<see cref="RockSprite"/>), and the sky is a rendered backdrop under the stars.
/// Whatever has no sprite yet (the pirate, the raider, drones, effects) and a sprite file that is missing fall back to
/// the code-drawn layer (<see cref="RichLineArtPainter"/>).
/// </summary>
public sealed class SpritePainter : RichLineArtPainter
{
    /// <summary>Pixels of the arena one copy of the backdrop covers.</summary>
    private const float BackdropTile = 3072;

    /// <summary>The rendered sky is drawn this dark, so it stays behind the ships, the rocks and the HUD text.</summary>
    private static readonly Color SkyShade = new(0.45f, 0.45f, 0.45f);

    private static readonly Color FlashTint = new(1f, 0.35f, 0.35f, 0.55f);

    private static readonly Color[] Untinted = [Colors.White];

    public override void DrawBackdrop(CanvasItem canvas, Vector2 center, float halfSize)
    {
        if (SpikeSprites.Texture(SpikeSprites.TexturePath(SpikeSprites.BackdropId)) is { } sky)
        {
            StarBackdrop.Draw(canvas, center, halfSize, sky, BackdropTile, SkyShade);
            return;
        }

        base.DrawBackdrop(canvas, center, halfSize);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        if (SpikeSprites.Texture(SpikeSprites.TexturePath(SpikeSprites.RockId)) is { } rock)
        {
            RockSprite.Draw(canvas, outline, rock);
            return;
        }

        base.DrawAsteroid(canvas, outline);
    }

    public override void DrawShip(CanvasItem canvas, Vector2[] hull, float rotation, bool flashing)
    {
        if (SpikeSprites.Hull(SpikeSprites.ShipId) is { } sprite)
        {
            DrawSprite(canvas, hull, hull, sprite, flashing);
            return;
        }

        base.DrawShip(canvas, hull, rotation, flashing);
    }

    public override void DrawEnemy(CanvasItem canvas, string kindId, Vector2[] outline, Vector2 center, float heading, float radius, float condition, bool flashing, bool repairing)
    {
        if (SpikeSprites.Hull(kindId) is not { } sprite)
        {
            base.DrawEnemy(canvas, kindId, outline, center, heading, radius, condition, flashing, repairing);
            return;
        }

        // The outline is the hull placed in the arena; turned back, it is the hull from the data the sprite was cut to.
        var hull = outline.Select(corner => (corner - center).Rotated(-heading)).ToArray();
        DrawSprite(canvas, outline, hull, sprite, flashing);
        DrawCondition(canvas, center, radius, condition, repairing ? RepairRing : EnemyRing);
    }

    /// <summary>The sprite over the outline, each corner at its place in the hull's frame; a red tint over it while flashing.</summary>
    /// <param name="outline">The corners where they are drawn.</param>
    /// <param name="hull">The same corners with the nose along +X, as the sprite was cut.</param>
    private static void DrawSprite(CanvasItem canvas, Vector2[] outline, Vector2[] hull, Texture2D sprite, bool flashing)
    {
        canvas.DrawPolygon(outline, Untinted, SpriteFrame.TextureCoordinates(hull), sprite);
        if (flashing)
        {
            canvas.DrawColoredPolygon(outline, FlashTint);
        }
    }
}
