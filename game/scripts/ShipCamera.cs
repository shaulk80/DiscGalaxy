using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The arena camera, a child of the ship. North up: it ignores the ship's rotation, so the world keeps its
/// directions. With lead (the default, decision 0003) it also shifts the view toward the mouse. The mouse wheel steps
/// through the zoom levels (decision 0066), also in the tactical pause: it runs on then (Arena.tscn), with the lead held.
/// </summary>
public partial class ShipCamera : Camera2D
{
    /// <summary>Share of the mouse's distance from the screen center that the view shifts, the same at every zoom.</summary>
    private const double LeadFraction = 0.35;

    /// <summary>Screen pixels.</summary>
    private const double MaxLead = 260;

    /// <summary>Per second; see <see cref="CameraLead.Approach"/>.</summary>
    private const double LeadRate = 4;

    /// <summary>
    /// How far the view is shifted, in screen pixels, so a zoom step leaves the ship where it is on the screen and the
    /// mouse on the same side of it.
    /// </summary>
    private Vec2 _lead = Vec2.Zero;

    /// <summary>The zoom picked and shown, or null before <see cref="BeginZoom"/>.</summary>
    private CameraZoom? _zoom;

    /// <summary>
    /// Where the mouse last moved to, in viewport pixels, or null before it first moved. Taken from motion events
    /// rather than polled, so the arena view check can move it in a headless run.
    /// </summary>
    private Vector2? _mouse;

    /// <summary>Where the mouse last moved to, in viewport pixels, or null before it first moved; it also aims the turrets.</summary>
    public Vector2? Mouse => _mouse;

    /// <summary>Lead on or off, as the player set it (<see cref="PlayerSettings.CameraLead"/>); set by the arena screen.</summary>
    public CameraMode Mode { get; set; } = CameraMode.NorthUpLead;

    /// <summary>Raised when the view got wider or closer, for what is drawn only as far as the view reaches: in the pause nothing else redraws it.</summary>
    public event Action? Zoomed;

    public override void _Ready()
    {
        // Godot's default, stated because north up depends on it: the ship turns, the view does not.
        IgnoreRotation = true;
    }

    /// <summary>Starts with the closest view and lets the wheel change it; called once the art values are loaded, which hold the levels.</summary>
    public void BeginZoom()
    {
        _zoom = CameraZoom.Start(ArtStore.Current.Zoom);
    }

    public override void _Process(double delta)
    {
        if (!GetTree().Paused)
        {
            var target = Mode == CameraMode.NorthUpLead ? LeadTarget() : Vec2.Zero;
            _lead = CameraLead.Approach(_lead, target, LeadRate, delta);
        }

        ShowZoom(delta);
        Offset = _lead.ToGodot() / Zoom.X;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseMotion motion)
        {
            _mouse = motion.Position;
        }

        if (inputEvent is InputEventMouseButton { Pressed: true } button)
        {
            StepZoom(button.ButtonIndex);
        }
    }

    /// <summary>A notch of the wheel toward the player shows more of the arena, away from the player less.</summary>
    private void StepZoom(MouseButton button)
    {
        var wider = button switch
        {
            MouseButton.WheelDown => 1,
            MouseButton.WheelUp => -1,
            _ => 0,
        };
        if (wider == 0 || _zoom is not { } zoom)
        {
            return;
        }

        _zoom = zoom.Step(wider, ArtStore.Current.Zoom);
    }

    private void ShowZoom(double delta)
    {
        if (_zoom is not { } before)
        {
            return;
        }

        var zoom = before.Approach(ArtStore.Current.Zoom, delta);
        _zoom = zoom;
        var scale = (float)zoom.Scale;
        if (Zoom.X == scale)
        {
            return;
        }

        Zoom = new Vector2(scale, scale);
        Zoomed?.Invoke();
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
