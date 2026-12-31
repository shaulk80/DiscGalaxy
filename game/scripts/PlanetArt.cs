using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>What is drawn of a planet besides its rock: its round outline and the haze that fades out around it (decision 0070).</summary>
public static class PlanetArt
{
    /// <summary>Enough that the rim of a planet as wide as the screen looks round.</summary>
    private const int Corners = 128;

    /// <summary>The outline is exactly the circle the ship flies into, a closed polygon in canvas coordinates.</summary>
    public static Vector2[] Outline(Planet planet)
    {
        return Ring(planet, planet.Radius);
    }

    public static void DrawHaze(CanvasItem canvas, Planet planet)
    {
        var look = ArtStore.Current.Planet;
        var near = look.Haze.ToGodot() with { A = (float)look.HazeStrength };
        var far = near with { A = 0 };
        var inner = Outline(planet);
        var outer = Ring(planet, planet.Radius + look.HazeWidth);
        var batch = new TriangleBatch();
        for (var index = 0; index < Corners; index++)
        {
            var next = (index + 1) % Corners;
            batch.AddQuad(inner[index], outer[index], outer[next], inner[next], near, far, far, near);
        }

        batch.Draw(canvas);
    }

    private static Vector2[] Ring(Planet planet, double radius)
    {
        return [.. Enumerable.Range(0, Corners).Select(corner => (planet.Shape.Center + (Vec2.FromAngle(System.Math.Tau * corner / Corners) * radius)).ToGodot())];
    }
}
