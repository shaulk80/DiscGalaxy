using System.Collections.Generic;
using System.IO;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: turns raw renders into the game's files. A hull's render is cropped to the frame its blockout used,
/// scaled for each hull size and cut to the outline (pixels outside it are clear, the edge is smooth); a texture's
/// render is made seamless and scaled to its size.
/// </summary>
public static class SpriteCutter
{
    /// <summary>Sprite pixels per arena pixel, so a sprite stays sharp on a large window.</summary>
    private const float TexelsPerPixel = 2;

    public static Result<int> CutHull(string id, Polygon hull, IReadOnlyList<double> sizes)
    {
        var render = LoadRender(id);
        if (render.Value is not { } image)
        {
            return Result<int>.Fail(render.Error!);
        }

        var bounds = SpriteFrame.Bounds(SpikeHulls.Corners(hull));
        var crop = image.GetRegion(BlockoutLayout.Frame(bounds, image.GetWidth()));
        foreach (var size in sizes)
        {
            var sprite = (Image)crop.Duplicate();
            var pixels = bounds.Size * (float)size * TexelsPerPixel;
            sprite.Resize(Mathf.CeilToInt(pixels.X), Mathf.CeilToInt(pixels.Y), Image.Interpolation.Lanczos);
            sprite.Convert(Image.Format.Rgba8);
            Mask(sprite, new HullMask(hull, bounds, new Rect2I(Vector2I.Zero, sprite.GetSize())));
            var saved = Save(sprite, SpikeSprites.HullPath(id, size));
            if (saved.Error is not null)
            {
                return Result<int>.Fail(saved.Error);
            }
        }

        return Result<int>.Ok(sizes.Count);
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
        return Save(texture, SpikeSprites.TexturePath(id));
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

    private static Result<string> Save(Image image, string resourcePath)
    {
        var path = ArtPaths.Game(resourcePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var error = image.SavePng(path);
        return error == Error.Ok ? Result<string>.Ok(path) : Result<string>.Fail($"{path} not saved: {error}.");
    }
}
