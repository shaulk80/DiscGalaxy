using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The arena camera, a child of the ship. North-up ignores the ship's rotation; with lead it also shifts the
/// view toward the mouse; ship-up turns with the ship so its nose always points up.
/// </summary>
public partial class ShipCamera : Camera2D
{
    /// <summary>Share of the mouse's distance from the screen center that the view shifts.</summary>
    private const double LeadFraction = 0.35;

    private const double MaxLead = 260;

    /// <summary>Per second; see <see cref="CameraLead.Approach"/>.</summary>
    private const double LeadRate = 4;

    private CameraMode _mode = ViewOptions.Default.Camera;

    private Vec2 _lead = Vec2.Zero;

    public CameraMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            var shipUp = value == CameraMode.ShipUp;
            IgnoreRotation = !shipUp;

            // The ship's nose is +X; a quarter turn of the camera puts it at the top of the screen.
            Rotation = shipUp ? Mathf.Pi / 2 : 0;
        }
    }

    public override void _Process(double delta)
    {
        var target = _mode == CameraMode.NorthUpLead ? LeadTarget() : Vec2.Zero;
        _lead = CameraLead.Approach(_lead, target, LeadRate, delta);
        Offset = new Vector2((float)_lead.X, (float)_lead.Y);
    }

    private Vec2 LeadTarget()
    {
        var viewport = GetViewport();
        var fromCenter = viewport.GetMousePosition() - (viewport.GetVisibleRect().Size / 2);
        return CameraLead.Target(new Vec2(fromCenter.X, fromCenter.Y), LeadFraction, MaxLead);
    }
}
