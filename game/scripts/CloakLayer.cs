using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the cloaked enemies over the arena and under the player's ship (decision 0062): not themselves, but what lies
/// behind them, slightly blurred and bent (shaders/cloak.gdshader). The values are in game/data/art/cloak.json
/// (<see cref="CloakLook"/>). It moves with the fight's own time, so it stands still in the tactical pause.
/// </summary>
public partial class CloakLayer : Node2D
{
    private const string ShaderPath = "res://shaders/cloak.gdshader";

    private readonly ShaderMaterial _haze = new();

    private Fight? _fight;

    /// <summary>How many cloaked enemies it drew last; read by the stalker check.</summary>
    public int Drawn { get; private set; }

    public override void _Ready()
    {
        _haze.Shader = GD.Load<Shader>(ShaderPath);
        Material = _haze;
    }

    public void Show(Fight fight)
    {
        _fight = fight;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Drawn = 0;
        if (_fight is null)
        {
            return;
        }

        var cloaked = _fight.Targets.OfType<Enemy>().Where(enemy => enemy.IsCloaked).ToList();
        if (cloaked.Count == 0)
        {
            return;
        }

        SetHaze(_fight.Seconds);
        foreach (var enemy in cloaked)
        {
            DrawHaze(enemy);
        }
    }

    private void SetHaze(double seconds)
    {
        var look = ArtStore.Current.Cloak;
        _haze.SetShaderParameter("texels_per_pixel", SpriteFrame.TexelsPerPixel);
        _haze.SetShaderParameter("screen_scale", GetViewportTransform().Scale.X);
        _haze.SetShaderParameter("seconds", seconds);
        _haze.SetShaderParameter("blur", look.Blur);
        _haze.SetShaderParameter("bend", look.Bend);
        _haze.SetShaderParameter("bend_length", look.BendLength);
        _haze.SetShaderParameter("bend_speed", look.BendSpeed);
        _haze.SetShaderParameter("edge", look.Edge);
        _haze.SetShaderParameter("tint", look.Color.ToGodot() with { A = (float)look.Tint });
    }

    /// <summary>The sprite's shape, from clear as the cloak comes on to full once it has settled; an enemy without a sprite is not seen at all.</summary>
    private void DrawHaze(Enemy enemy)
    {
        if (ArtSprites.Sprite(enemy.Kind.Id) is not { } sprite)
        {
            return;
        }

        var bounds = SpriteFrame.Bounds([.. enemy.Kind.HullShape.Corners.Select(corner => corner.ToGodot())]);
        DrawSetTransform(enemy.Position.ToGodot(), (float)enemy.Motion.Heading, Vector2.One);
        DrawTextureRect(sprite, bounds, false, Colors.White with { A = 1 - CloakArt.Flash(enemy) });
        Drawn++;
    }
}
