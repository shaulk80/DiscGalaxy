using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// How a hull breaks into pieces (<see cref="Shard"/>): cut like a pie from a break point near its middle into four to
/// seven wedges of uneven size, more for a larger hull; a wedge that crosses a notch or a wing gap gives two pieces.
/// Together the pieces cover the hull exactly, so the wreck is the ship's own sprite falling apart. Each piece flies
/// away from the break point and turns. The same seed gives the same pieces.
/// </summary>
public static class ShardLayout
{
    private const int FewestPieces = 4;

    private const int MostPieces = 7;

    /// <summary>A piece more for each of these pixels of the square root of the hull's area.</summary>
    private const float AreaRootPerPiece = 20;

    /// <summary>A wedge's angle strays from an even share by up to this share of it.</summary>
    private const float CutJitter = 0.3f;

    /// <summary>The break point strays from the hull's middle by up to this share of the square root of its area.</summary>
    private const float BreakOffset = 0.12f;

    /// <summary>A piece's first speed, in square roots of the hull's area per second: the least and the spread above it.</summary>
    private const float SlowestSpeed = 1f;

    private const float SpeedSpread = 0.8f;

    /// <summary>Radians per second a piece turns at most, either way.</summary>
    private const float MaxSpin = 3f;

    /// <param name="hull">The hull's corners in its own frame, as its sprite was cut.</param>
    public static IReadOnlyList<Shard> For(Vector2[] hull, ulong seed)
    {
        if (hull.Length < 3)
        {
            return [];
        }

        var state = seed;
        var root = Mathf.Sqrt((float)new Polygon([.. hull.Select(corner => corner.ToCore())]).Area);
        var breakPoint = HullArt.Center(hull) + (Vector2.Right.Rotated(Mathf.Tau * Next(ref state)) * root * BreakOffset * Next(ref state));
        var bounds = SpriteFrame.Bounds(hull);
        var reach = 4 * bounds.Size.Length();
        var angles = CutAngles(Mathf.Clamp(3 + (int)(root / AreaRootPerPiece), FewestPieces, MostPieces), ref state);
        var shards = new List<Shard>();
        for (var index = 0; index + 1 < angles.Length; index++)
        {
            var wedge = Wedge(breakPoint, angles[index], angles[index + 1], reach);
            foreach (var piece in Geometry2D.IntersectPolygons(hull, wedge))
            {
                shards.Add(ShardOf(piece, breakPoint, bounds, root, ref state));
            }
        }

        return shards;
    }

    /// <summary>The angles of the cuts, each wedge between two neighbors; the last is the first plus a full turn.</summary>
    private static float[] CutAngles(int count, ref ulong state)
    {
        var shares = new float[count];
        for (var index = 0; index < count; index++)
        {
            shares[index] = 1 + (CutJitter * ((2 * Next(ref state)) - 1));
        }

        var total = shares.Sum();
        var angles = new float[count + 1];
        angles[0] = Mathf.Tau * Next(ref state);
        for (var index = 0; index < count; index++)
        {
            angles[index + 1] = angles[index] + (Mathf.Tau * shares[index] / total);
        }

        return angles;
    }

    /// <summary>A wedge from the break point, reaching far past the hull; its far edge bends once, so it stays convex and covers.</summary>
    private static Vector2[] Wedge(Vector2 breakPoint, float from, float to, float reach)
    {
        return
        [
            breakPoint,
            breakPoint + (Vector2.Right.Rotated(from) * reach),
            breakPoint + (Vector2.Right.Rotated((from + to) / 2) * reach),
            breakPoint + (Vector2.Right.Rotated(to) * reach),
        ];
    }

    private static Shard ShardOf(Vector2[] piece, Vector2 breakPoint, Rect2 bounds, float root, ref ulong state)
    {
        var center = HullArt.Center(piece);
        var away = center - breakPoint;
        var direction = away.LengthSquared() > 0 ? away.Normalized() : Vector2.Right;
        var coordinates = piece.Select(corner => (corner - bounds.Position) / bounds.Size).ToArray();
        var speed = root * (SlowestSpeed + (SpeedSpread * Next(ref state)));
        var spin = MaxSpin * ((2 * Next(ref state)) - 1);
        return new Shard(piece, coordinates, center, direction, speed, spin);
    }

    private static float Next(ref ulong state)
    {
        return (float)SplitMix.NextUnit(ref state);
    }
}
