using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena's elements in one visual style. Nodes decide where things are; the painter decides how
/// they look. One subclass per candidate style of decision 0003.
/// </summary>
public abstract class StylePainter
{
    /// <summary>Seconds of motion a velocity arrow shows: at 600 px/s the arrow is 180 px long.</summary>
    protected const float VelocityArrowSeconds = 0.3f;

    /// <summary>Segments of the wall circle; enough that a 2500 px wall looks round up close.</summary>
    protected const int WallSegments = 720;

    /// <summary>Below this speed no velocity arrow is drawn.</summary>
    private const float MinArrowSpeed = 5;

    private static readonly Color FlameColor = new(1f, 0.55f, 0.15f);

    public abstract Color Background { get; }

    public abstract void DrawGridLine(CanvasItem canvas, Vector2 from, Vector2 to, bool isAxis);

    /// <summary>Draws the arena wall: a circle of the given radius around the canvas origin.</summary>
    public abstract void DrawWall(CanvasItem canvas, float radius);

    /// <summary>Draws an asteroid from its outline, a closed polygon in canvas coordinates.</summary>
    public abstract void DrawAsteroid(CanvasItem canvas, Vector2[] outline);

    /// <summary>Draws the ship pointing along +X of the canvas, which the node has turned by the given rotation.</summary>
    public abstract void DrawShip(CanvasItem canvas, float rotation);

    /// <summary>Draws a dust speck; the trail points to where the speck appeared a moment ago, relative to the ship.</summary>
    public abstract void DrawSpeck(CanvasItem canvas, Vector2 position, Vector2 trail, bool near);

    /// <summary>Draws an arrow from the canvas origin showing where the ship is going and how fast.</summary>
    public void DrawVelocity(CanvasItem canvas, Vector2 velocity)
    {
        if (velocity.Length() < MinArrowSpeed)
        {
            return;
        }

        DrawArrow(canvas, velocity * VelocityArrowSeconds);
    }

    /// <summary>
    /// Draws the afterburner flame behind the ship (nose along +X), the same in every style. Its length flickers
    /// with the frame count, so a burning engine reads as alive.
    /// </summary>
    public void DrawAfterburner(CanvasItem canvas)
    {
        var length = Engine.GetProcessFrames() % 4 < 2 ? 30f : 24f;
        Vector2[] flame = [new(-9, -5), new(-length, 0), new(-9, 5)];
        canvas.DrawPolyline(flame, FlameColor, 2, true);
    }

    protected abstract void DrawArrow(CanvasItem canvas, Vector2 tip);

    /// <summary>The three corners of an arrow head at the tip, pointing away from the origin.</summary>
    protected static Vector2[] ArrowHead(Vector2 tip, float size)
    {
        var back = tip.Normalized() * -size;
        var side = back.Orthogonal() * 0.5f;
        return [tip, tip + back + side, tip + back - side];
    }

    /// <summary>The placeholder ship hull, nose along +X, about 34 by 24 px.</summary>
    protected static Vector2[] ShipOutline()
    {
        return [new(20, 0), new(-14, -12), new(-8, 0), new(-14, 12)];
    }
}
