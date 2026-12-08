using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// How a hull's sprite fits its hull in the data (M5 DoD: the sprite always matches the hull polygon). The sprite must
/// have the size the cut gives that hull (<see cref="SpriteCutter.SpriteSize"/>), no pixel more opaque than the share
/// of it inside the outline, and the inside painted. A pixel wholly inside is empty when it is clear (the hull changed
/// after the cut) or lies in a patch of the render's black background (the model left the outline unpainted there);
/// black panel lines and rivets are thinner than a patch, so they count as painted.
/// </summary>
/// <param name="Outside">Pixels more opaque than the hull covers them.</param>
/// <param name="Inside">Pixels wholly inside the hull.</param>
/// <param name="Empty">Pixels wholly inside the hull that are clear or background.</param>
public sealed record SpriteFit(int Outside, int Inside, int Empty)
{
    /// <summary>The share of the inside that may be empty.</summary>
    public const float MaxEmptyShare = 0.01f;

    /// <summary>Opacity a pixel may have above its coverage: rounding to 8 bits.</summary>
    private const float OpacityTolerance = 2f / 255;

    /// <summary>Below this opacity a pixel counts as clear.</summary>
    private const float ClearBelow = 0.5f;

    /// <summary>A pixel whose brightest channel is below this is as dark as the render's black background.</summary>
    private const float DarkBelow = 0.06f;

    /// <summary>A dark pixel is background when every pixel this close to it (a square) is dark too.</summary>
    private const int PatchRadius = 3;

    public float EmptyShare => Inside == 0 ? 1 : (float)Empty / Inside;

    public bool Fits => Outside == 0 && EmptyShare <= MaxEmptyShare;

    public string Summary => $"{Outside} px opaque outside the hull, {EmptyShare:P1} of the hull empty ({Empty} of {Inside} px)";

    public static Result<SpriteFit> Measure(Image sprite, Polygon hull)
    {
        var bounds = SpriteFrame.Bounds(BakeHulls.Corners(hull));
        var size = SpriteCutter.SpriteSize(bounds);
        if (sprite.GetSize() != size)
        {
            return Result<SpriteFit>.Fail($"the sprite is {sprite.GetWidth()} x {sprite.GetHeight()} px, the hull in the data needs {size.X} x {size.Y}; cut it again");
        }

        var mask = new HullMask(hull, bounds, new Rect2I(Vector2I.Zero, size));
        var dark = DarkPixels(sprite);
        var outside = 0;
        var inside = 0;
        var empty = 0;
        for (var y = 0; y < size.Y; y++)
        {
            for (var x = 0; x < size.X; x++)
            {
                var coverage = mask.At(x, y);
                var opacity = sprite.GetPixel(x, y).A;
                outside += opacity > coverage + OpacityTolerance ? 1 : 0;
                if (coverage >= 1)
                {
                    inside++;
                    empty += opacity < ClearBelow || InDarkPatch(dark, x, y) ? 1 : 0;
                }
            }
        }

        return Result<SpriteFit>.Ok(new SpriteFit(outside, inside, empty));
    }

    /// <summary>Which pixels are opaque and as dark as the background.</summary>
    private static bool[,] DarkPixels(Image sprite)
    {
        var dark = new bool[sprite.GetWidth(), sprite.GetHeight()];
        for (var y = 0; y < sprite.GetHeight(); y++)
        {
            for (var x = 0; x < sprite.GetWidth(); x++)
            {
                var color = sprite.GetPixel(x, y);
                dark[x, y] = color.A >= ClearBelow && Mathf.Max(color.R, Mathf.Max(color.G, color.B)) < DarkBelow;
            }
        }

        return dark;
    }

    private static bool InDarkPatch(bool[,] dark, int x, int y)
    {
        for (var row = y - PatchRadius; row <= y + PatchRadius; row++)
        {
            for (var column = x - PatchRadius; column <= x + PatchRadius; column++)
            {
                var inImage = column >= 0 && row >= 0 && column < dark.GetLength(0) && row < dark.GetLength(1);
                if (!inImage || !dark[column, row])
                {
                    return false;
                }
            }
        }

        return true;
    }
}
