using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the star of an arena (decisions 0072 and 0073), not the stars of the sky (<see cref="StarBackdrop"/>): its boiling surface,
/// its corona over the whole heat and the line on the heat's rim, which shows the pilot where it starts to burn
/// (shaders/star.gdshader). The values are in game/data/art/star.json (<see cref="StarLook"/>). It boils by its own clock, which
/// stands still in the tactical pause.
/// </summary>
public partial class StarBody : ShadedBody
{
    private readonly Star _star;

    private double _seconds;

    public StarBody(Star star)
    {
        _star = star;
        Name = "Star";
        Position = star.Shape.Center.ToGodot();
    }

    protected override string ShaderPath => "res://shaders/star.gdshader";

    /// <summary>Room beyond the rim for its line and the line's soft edge.</summary>
    protected override float Reach => (float)(_star.HotZone.Radius + (ArtStore.Current.Star.RimWidth * 2));

    public override void _Process(double delta)
    {
        _seconds += delta;
        SetValue("seconds", _seconds);
    }

    public override void _Draw()
    {
        SetLook();
        DrawRect(Frame(), Colors.White);
    }

    protected override void SetLook()
    {
        var look = ArtStore.Current.Star;
        SetValue("radius", _star.Radius);
        SetValue("rim", _star.HotZone.Radius);
        SetColor("core", look.Core.ToGodot());
        SetColor("edge", look.Edge.ToGodot());
        SetColor("heat", look.Heat.ToGodot());
        SetValue("grain", look.Grain);
        SetValue("churn", look.Churn);
        SetValue("contrast", look.Contrast);
        SetValue("corona", look.Corona);
        SetValue("heat_strength", look.HeatStrength);
        SetValue("rim_strength", look.RimStrength);
        SetValue("rim_line", look.RimLine);
        SetValue("rim_width", look.RimWidth);
    }
}
