using System.IO;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: writes a hull's blockout, the image the model renders the ship from: the outline from the data,
/// filled flat grey on black, nose along +X, in the frame <see cref="BlockoutLayout"/> places it, with its parts marked
/// (<see cref="BlockoutMarks"/>).
/// </summary>
public static class BlockoutWriter
{
    private static readonly Color Fill = new(0.55f, 0.55f, 0.55f);

    public static Result<string> Write(string id, SpikeHull hull)
    {
        var size = BlockoutLayout.ImageSize;
        var bounds = SpriteFrame.Bounds(SpikeHulls.Corners(hull.Shape));
        var mask = new HullMask(hull.Shape, bounds, BlockoutLayout.Frame(bounds, size));
        var marks = new BlockoutMarks(hull.Mounts);
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgb8);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var coverage = mask.At(x, y);
                var color = coverage > 0 ? marks.At(mask.ShipPoint(x, y)) ?? Fill : Fill;
                image.SetPixel(x, y, Colors.Black.Lerp(color, coverage));
            }
        }

        var path = ArtPaths.Blockout(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var error = image.SavePng(path);
        return error == Error.Ok ? Result<string>.Ok(path) : Result<string>.Fail($"Blockout {path} not saved: {error}.");
    }
}
