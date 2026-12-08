using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: how much of each pixel an area of an image lies inside a hull, when the area shows the hull's bounding
/// box (<see cref="SpriteFrame"/>). Each pixel is sampled at 4x4 points against the outline the collisions use, so the
/// edge is smooth and nothing outside the hull is covered.
/// </summary>
public sealed class HullMask(Polygon hull, Rect2 bounds, Rect2I area)
{
    private const int Samples = 4;

    private readonly Vector2 _step = bounds.Size / area.Size;

    /// <summary>The share of the pixel inside the hull, from 0 (outside) to 1 (inside).</summary>
    public float At(int x, int y)
    {
        var corner = Corner(x, y);
        if (!new Rect2(bounds.Position - _step, bounds.Size + (_step * 2)).HasPoint(corner))
        {
            return 0;
        }

        var inside = 0;
        for (var row = 0; row < Samples; row++)
        {
            for (var column = 0; column < Samples; column++)
            {
                var sample = corner + (new Vector2(column + 0.5f, row + 0.5f) * _step / Samples);
                inside += hull.Contains(sample.ToCore()) ? 1 : 0;
            }
        }

        return (float)inside / (Samples * Samples);
    }

    /// <summary>The pixel's center in ship coordinates.</summary>
    public Vector2 ShipPoint(int x, int y)
    {
        return Corner(x, y) + (_step / 2);
    }

    private Vector2 Corner(int x, int y)
    {
        return bounds.Position + (new Vector2(x - area.Position.X, y - area.Position.Y) * _step);
    }
}
