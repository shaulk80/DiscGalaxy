using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Where at the screen's edge a dart (<see cref="Dart"/>) points to something out of view: on the line from the
/// middle of the screen toward it. Shared by the HUD's pointers (<see cref="PortalPointer"/>, <see cref="MissilePointers"/>, <see cref="TeleportPointers"/>).
/// </summary>
/// <param name="Tip">The dart's tip, in screen pixels.</param>
/// <param name="Along">Unit vector from the middle of the screen toward the thing.</param>
public readonly record struct EdgeSpot(Vector2 Tip, Vector2 Along)
{
    /// <param name="hud">A HUD item over the arena, whose view it is.</param>
    /// <param name="shape">The thing's circle in the arena.</param>
    /// <param name="margin">Screen pixels between the screen's edge and the dart's tip.</param>
    /// <returns>Null while any of the circle is in view.</returns>
    public static EdgeSpot? Toward(CanvasItem hud, Circle shape, float margin)
    {
        var screen = hud.GetViewportRect();
        var toScreen = hud.GetViewport().GetCanvasTransform();
        var center = toScreen * shape.Center.ToGodot();
        var field = screen.Grow(-margin);
        var reach = (float)shape.Radius * toScreen.Scale.X;
        if (field.Grow(reach).HasPoint(center))
        {
            return null;
        }

        var middle = screen.GetCenter();
        var toThing = center - middle;
        return new EdgeSpot(Dart.EdgeTip(middle, field.Size / 2, toThing), toThing.Normalized());
    }
}
