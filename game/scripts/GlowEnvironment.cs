using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: Godot's 2D glow for the arena of a style that blooms (<see cref="StylePainter.Glows"/>). While in the
/// tree it turns on 2D HDR for its viewport, so colors brighter than white bloom and ordinary ones, such as the HUD's,
/// stay as they are; it turns it off again when the arena closes, so the menus are drawn as before.
/// </summary>
public partial class GlowEnvironment : WorldEnvironment
{
    /// <summary>Only colors brighter than this bloom.</summary>
    private const float Threshold = 1.0f;

    private bool _turnedOnHdr;

    public override void _EnterTree()
    {
        Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Canvas,
            GlowEnabled = true,
            GlowIntensity = 0.9f,
            GlowStrength = 1.1f,
            GlowBloom = 0,
            GlowHdrThreshold = Threshold,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
        };
        var viewport = GetViewport();
        _turnedOnHdr = !viewport.UseHdr2D;
        viewport.UseHdr2D = true;
    }

    public override void _ExitTree()
    {
        if (_turnedOnHdr)
        {
            GetViewport().UseHdr2D = false;
        }
    }
}
