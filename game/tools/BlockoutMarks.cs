using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// The marks a blockout carries for the ship's parts (<see cref="ShipMounts"/> and <see cref="HullSlot.Pod"/>), so
/// the image model paints them there: a dark bar along the nose for each gun pod, a light disc for the engine, a dark
/// square for each thruster. The subject's prompt says what each mark is. Sizes are in ship pixels.
/// </summary>
/// <param name="mounts">The engine and thrusters; null for a hull without marks.</param>
/// <param name="pods">The gun pods.</param>
public sealed class BlockoutMarks(ShipMounts? mounts, IReadOnlyList<HullPoint> pods)
{
    private const float EngineRadius = 6;

    private const float ThrusterHalfSize = 2.5f;

    private static readonly Vector2 PodHalfSize = new(8, 3);

    private static readonly Color PodColor = new(0.25f, 0.25f, 0.25f);

    private static readonly Color EngineColor = new(0.9f, 0.9f, 0.9f);

    private static readonly Color ThrusterColor = new(0.3f, 0.3f, 0.3f);

    /// <summary>The color of the mark at a point in ship coordinates; null where there is none.</summary>
    public Color? At(Vector2 point)
    {
        if (mounts is null)
        {
            return null;
        }

        if (point.DistanceTo(Place(mounts.Engine)) <= EngineRadius)
        {
            return EngineColor;
        }

        if (Within(pods, point, PodHalfSize))
        {
            return PodColor;
        }

        return Within(mounts.Thrusters, point, new Vector2(ThrusterHalfSize, ThrusterHalfSize)) ? ThrusterColor : null;
    }

    private static bool Within(IEnumerable<HullPoint> centers, Vector2 point, Vector2 halfSize)
    {
        return centers.Any(center => new Rect2(Place(center) - halfSize, halfSize * 2).HasPoint(point));
    }

    private static Vector2 Place(HullPoint point)
    {
        return point.Point.ToGodot();
    }
}
