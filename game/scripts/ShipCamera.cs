using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The arena camera, a child of the ship. North up: it ignores the ship's rotation, so the world keeps its
/// directions. With lead (the default, decision 0003) it also shifts the view toward the mouse.
/// </summary>
public partial class ShipCamera : Camera2D
{
    /// <summary>Share of the mouse's distance from the screen center that the view shifts.</summary>
    private const double LeadFraction = 0.35;

    private const double MaxLead = 260;

    /// <summary>Per second; see <see cref="CameraLead.Approach"/>.</summary>
    private const double LeadRate = 4;

    private Vec2 _lead = Vec2.Zero;

    /// <summary>
    /// Where the mouse last moved to, in viewport pixels, or null before it first moved. Taken from motion events
    /// rather than polled, so the arena view check can move it in a headless run.
    /// </summary>
    private Vector2? _mouse;

    /// <summary>Where the mouse last moved to, in viewport pixels, or null before it first moved; it also aims the turrets.</summary>
    public Vector2? Mouse => _mouse;

    /// <summary>Lead on or off, as the player set it (<see cref="PlayerSettings.CameraLead"/>); set by the arena screen.</summary>
    public CameraMode Mode { get; set; } = CameraMode.NorthUpLead;

    public override void _Ready()
    {
        // Godot's default, stated because north up depends on it: the ship turns, the view does not.
        IgnoreRotation = true;
    }

    public override void _Process(double delta)
    {
        var target = Mode == CameraMode.NorthUpLead ? LeadTarget() : Vec2.Zero;
        _lead = CameraLead.Approach(_lead, target, LeadRate, delta);
        Offset = new Vector2((float)_lead.X, (float)_lead.Y);
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseMotion motion)
        {
            _mouse = motion.Position;
        }
    }

    private Vec2 LeadTarget()
    {
        if (_mouse is not { } mouse)
        {
            return Vec2.Zero;
        }

        var fromCenter = mouse - (GetViewport().GetVisibleRect().Size / 2);
        return CameraLead.Target(new Vec2(fromCenter.X, fromCenter.Y), LeadFraction, MaxLead);
    }
}
