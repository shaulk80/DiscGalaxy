using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the planet of an arena (decisions 0070 and 0073): its rendered surface, one of several (<see cref="PlanetSurface"/>), wrapped over a
/// ball and lit as the asteroids are (<see cref="RockSprite"/>), with its air around it (shaders/planet.gdshader). Its outline is
/// exactly the circle the ship flies into. The values are in game/data/art/planet.json (<see cref="PlanetLook"/>). Without the
/// surface's file it is a plain ball.
/// </summary>
public partial class PlanetBody : ShadedBody
{
    private readonly Planet _planet;

    private readonly int _surface;

    /// <param name="surface">Which of the surfaces it has (<see cref="PlanetLook.SurfaceAt"/>).</param>
    public PlanetBody(Planet planet, int surface)
    {
        _surface = surface;
        _planet = planet;
        Name = "Planet";
        Position = planet.Shape.Center.ToGodot();
    }

    protected override string ShaderPath => "res://shaders/planet.gdshader";

    protected override float Reach => (float)(_planet.Radius + ArtStore.Current.Planet.HazeWidth);

    public override void _Draw()
    {
        SetLook();
        if (ArtSprites.Sprite(ArtStore.Current.Planet.SurfaceAt(_surface).Sprite) is { } surface)
        {
            DrawTextureRect(surface, Frame(), false);
            return;
        }

        DrawRect(Frame(), Colors.White);
    }

    protected override void SetLook()
    {
        var look = ArtStore.Current.Planet;
        SetValue("radius", _planet.Radius);
        SetColor("tint", look.Tint.ToGodot());
        SetColor("haze", look.Haze.ToGodot());
        SetValue("haze_width", look.HazeWidth);
        SetValue("haze_strength", look.HazeStrength);
        SetValue("light", RockSprite.LightDirection);
        SetValue("ambient", RockSprite.Ambient);
        SetValue("diffuse", RockSprite.Diffuse);
    }
}
