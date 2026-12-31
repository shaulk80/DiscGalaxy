using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The style picked in decision 0017, from the M5 spike: the player's hulls, the enemies and the practice drones and
/// turret are sprites rendered by an image model from their hull outlines and cut to them (<see cref="ArtSprites"/>),
/// drawn with their hit flash, burn marks and repair pulse (<see cref="HullSprite"/>); asteroids are their outlines
/// filled with a rendered rock texture (<see cref="RockSprite"/>), debris has a sprite per kind (decision 0068), and the sky is a rendered backdrop under the stars.
/// A hull that breaks up falls apart in pieces of its own sprite (<see cref="WreckArt"/>). What is drawn in code (the
/// wall, the dust, the effects) and a sprite file that is missing fall back to the code-drawn layer
/// (<see cref="RichLineArtPainter"/>).
/// </summary>
public sealed class SpritePainter : RichLineArtPainter
{
    /// <summary>Pixels of the arena one copy of the backdrop covers.</summary>
    private const float BackdropTile = 3072;

    /// <summary>The rendered sky is drawn this dark, so it stays behind the ships, the rocks and the HUD text.</summary>
    private static readonly Color SkyShade = new(0.45f, 0.45f, 0.45f);

    /// <summary>A drone's round hull at radius 1, cut as its sprite was (<see cref="ArtSprites.DroneCorners"/>).</summary>
    private static readonly Vector2[] UnitDrone = [.. Polygon.Round(1, ArtSprites.DroneCorners).Corners.Select(corner => corner.ToGodot())];

    private static readonly Dictionary<string, IReadOnlyList<ScorchMark>> ScorchMarks = [];

    public override void DrawBackdrop(CanvasItem canvas, Vector2 center, float halfSize)
    {
        if (ArtSprites.Sprite(ArtSprites.BackdropId) is { } sky)
        {
            StarBackdrop.Draw(canvas, center, halfSize, sky, BackdropTile, SkyShade);
            return;
        }

        base.DrawBackdrop(canvas, center, halfSize);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        if (ArtSprites.Sprite(ArtSprites.RockId) is { } rock)
        {
            RockSprite.Draw(canvas, outline, rock, Colors.White);
            return;
        }

        base.DrawAsteroid(canvas, outline);
    }

    public override void DrawPlanet(CanvasItem canvas, Planet planet)
    {
        if (ArtSprites.Sprite(ArtSprites.RockId) is { } rock)
        {
            PlanetArt.DrawHaze(canvas, planet);
            RockSprite.Draw(canvas, PlanetArt.Outline(planet), rock, ArtStore.Current.Planet.Tint.ToGodot());
            return;
        }

        base.DrawPlanet(canvas, planet);
    }

    public override void DrawDebris(CanvasItem canvas, string kindId, Vector2[] outline)
    {
        if (ArtSprites.Sprite(kindId) is { } sprite)
        {
            Color[] shade = [ArtStore.Current.DebrisShade];
            canvas.DrawPolygon(outline, shade, SpriteFrame.TextureCoordinates(outline), sprite);
            return;
        }

        base.DrawDebris(canvas, kindId, outline);
    }

    public override void DrawShip(CanvasItem canvas, string hullId, Vector2[] hull, float rotation, float condition, bool flashing)
    {
        if (ArtSprites.Sprite(hullId) is { } sprite)
        {
            HullSprite.Draw(canvas, hull, sprite, Scorches(hullId, hull), new SpriteLook(condition, flashing ? HullFlash.Red : HullFlash.None, false));
            return;
        }

        base.DrawShip(canvas, hullId, hull, rotation, condition, flashing);
    }

    public override void DrawEnemy(CanvasItem canvas, string kindId, Vector2[] outline, Vector2 center, float heading, float radius, float condition, bool flashing, bool repairing)
    {
        if (ArtSprites.Sprite(kindId) is not { } sprite)
        {
            base.DrawEnemy(canvas, kindId, outline, center, heading, radius, condition, flashing, repairing);
            return;
        }

        // The outline is the hull placed in the arena; turned back, it is the hull from the data the sprite was cut to.
        var hull = outline.Select(corner => (corner - center).Rotated(-heading)).ToArray();
        canvas.DrawSetTransform(center, heading, Vector2.One);
        HullSprite.Draw(canvas, hull, sprite, Scorches(kindId, hull), new SpriteLook(condition, Flash(flashing), repairing));
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public override void DrawDrone(CanvasItem canvas, Vector2 center, float radius, float condition, bool flashing, bool armed)
    {
        var id = armed ? ArtSprites.TurretId : ArtSprites.DroneId;
        if (ArtSprites.Sprite(id) is not { } sprite)
        {
            base.DrawDrone(canvas, center, radius, condition, flashing, armed);
            return;
        }

        // Drones are round: one outline of radius 1, scaled to each drone, serves them all.
        canvas.DrawSetTransform(center, 0, Vector2.One * radius);
        HullSprite.Draw(canvas, UnitDrone, sprite, Scorches(id, UnitDrone), new SpriteLook(condition, Flash(flashing), false));
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public override void DrawWreck(CanvasItem canvas, Wreck wreck)
    {
        if (ArtSprites.Sprite(wreck.SpriteId) is not { } sprite || wreck.Shards.Count == 0)
        {
            base.DrawWreck(canvas, wreck);
            return;
        }

        WreckArt.Draw(canvas, wreck, sprite);
    }

    /// <summary>A target's hit flash: white-hot.</summary>
    private static HullFlash Flash(bool flashing)
    {
        return flashing ? HullFlash.WhiteHot : HullFlash.None;
    }

    /// <summary>The burn marks of a hull, worked out on its first draw and kept by its sprite's id.</summary>
    private static IReadOnlyList<ScorchMark> Scorches(string id, Vector2[] hull)
    {
        if (!ScorchMarks.TryGetValue(id, out var marks))
        {
            marks = ScorchLayout.For(new Polygon([.. hull.Select(corner => corner.ToCore())]));
            ScorchMarks[id] = marks;
        }

        return marks;
    }
}
