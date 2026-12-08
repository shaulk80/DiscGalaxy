using System.IO;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Turns raw renders into the game's files. A hull's render is cropped to the frame its blockout used,
/// scaled to the hull's size in the data and cut to the outline (pixels outside it are clear, the edge is smooth); a texture's
/// render is made seamless and scaled to its size.
/// </summary>
public static class SpriteCutter
{
    /// <summary>Sprite pixels per arena pixel, so a sprite stays sharp on a large window.</summary>
    private const float TexelsPerPixel = 2;

    /// <param name="path">Where the sprite is written, on the file system.</param>
    public static Result<string> CutHull(string id, Polygon hull, string path)
    {
        var render = LoadRender(id);
        if (render.Value is not { } image)
        {
            return Result<string>.Fail(render.Error!);
        }

        var bounds = SpriteFrame.Bounds(BakeHulls.Corners(hull));
        var crop = image.GetRegion(BlockoutLayout.Frame(bounds, image.GetWidth()));
        var size = SpriteSize(bounds);
        crop.Resize(size.X, size.Y, Image.Interpolation.Lanczos);
        crop.Convert(Image.Format.Rgba8);
        Mask(crop, new HullMask(hull, bounds, new Rect2I(Vector2I.Zero, size)));
        var saved = Save(crop, path);
        return saved.IsSuccess ? Fit(crop, hull, path) : saved;
    }

    /// <summary>The pixels of a hull's sprite, from the hull's bounding box in the data.</summary>
    public static Vector2I SpriteSize(Rect2 bounds)
    {
        var pixels = bounds.Size * TexelsPerPixel;
        return new Vector2I(Mathf.CeilToInt(pixels.X), Mathf.CeilToInt(pixels.Y));
    }

    public static Result<string> CutTexture(string id, int size)
    {
        var render = LoadRender(id);
        if (render.Value is not { } image)
        {
            return Result<string>.Fail(render.Error!);
        }

        var texture = SeamlessTexture.From(image);
        texture.Resize(size, size, Image.Interpolation.Lanczos);
        return Save(texture, ArtPaths.Game(ArtSprites.Path(id)));
    }

    private static Result<Image> LoadRender(string id)
    {
        var path = ArtPaths.Render(id);
        var image = Image.LoadFromFile(path);
        if (image is null || image.IsEmpty() || image.GetWidth() != image.GetHeight())
        {
            return Result<Image>.Fail($"{path} is missing or not a square image; run the render step first.");
        }

        return Result<Image>.Ok(image);
    }

    /// <summary>The written sprite with its fit; a failure when the render left part of the hull unpainted.</summary>
    private static Result<string> Fit(Image sprite, Polygon hull, string path)
    {
        var fit = SpriteFit.Measure(sprite, hull);
        if (fit.Value is not { } measured)
        {
            return Result<string>.Fail($"{path}: {fit.Error}.");
        }

        return measured.Fits
            ? Result<string>.Ok($"{path} written: {measured.Summary}")
            : Result<string>.Fail($"{path} written, but it does not fit its hull: {measured.Summary}. Render it again with another seed or a clearer prompt.");
    }

    private static void Mask(Image sprite, HullMask mask)
    {
        for (var y = 0; y < sprite.GetHeight(); y++)
        {
            for (var x = 0; x < sprite.GetWidth(); x++)
            {
                var color = sprite.GetPixel(x, y);
                sprite.SetPixel(x, y, color with { A = color.A * mask.At(x, y) });
            }
        }
    }

    private static Result<string> Save(Image image, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var error = image.SavePng(path);
        return error == Error.Ok ? Result<string>.Ok(path) : Result<string>.Fail($"{path} not saved: {error}.");
    }
}
