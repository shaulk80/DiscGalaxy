using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the star of an arena (decision 0072), not the stars of the sky (<see cref="StarBackdrop"/>): its body, brightest in the middle,
/// and around it the heat, which fades out to a thin line on its rim, so the pilot sees where it starts to burn.
/// </summary>
public static class ArenaStarArt
{
    /// <summary>Enough that a rim wider than the screen looks round.</summary>
    private const int Corners = 128;

    public static void Draw(CanvasItem canvas, Star star)
    {
        var look = ArtStore.Current.Star;
        var heat = look.Heat.ToGodot();
        var middle = star.Shape.Center.ToGodot();
        var body = Ring(star.Shape);
        var rim = Ring(star.HotZone);
        var batch = new TriangleBatch();
        AddBand(batch, body, rim, heat with { A = (float)look.HeatStrength }, heat with { A = (float)look.RimStrength });
        AddBand(batch, [.. Enumerable.Repeat(middle, Corners)], body, look.Core.ToGodot(), look.Edge.ToGodot());
        batch.Draw(canvas);
        canvas.DrawPolyline([.. rim, rim[0]], heat with { A = (float)look.RimLine }, (float)look.RimWidth, antialiased: true);
    }

    /// <summary>The band between two rings of as many corners, its color changing evenly from the inner to the outer one.</summary>
    private static void AddBand(TriangleBatch batch, Vector2[] inner, Vector2[] outer, Color near, Color far)
    {
        for (var index = 0; index < Corners; index++)
        {
            var next = (index + 1) % Corners;
            batch.AddQuad(inner[index], outer[index], outer[next], inner[next], near, far, far, near);
        }
    }

    private static Vector2[] Ring(Circle circle)
    {
        return [.. Enumerable.Range(0, Corners).Select(corner => (circle.Center + (Vec2.FromAngle(System.Math.Tau * corner / Corners) * circle.Radius)).ToGodot())];
    }
}
