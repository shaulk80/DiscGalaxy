using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The code-drawn layer of the sprite style (decision 0017), from the M5 spike's rich line art: what has no sprite
/// yet is drawn in code. Enemies and drones are filled hulls with panel lines, a cockpit and engine glow
/// (<see cref="HullArt"/>) when their sprite file is missing; the wall is an energy barrier (<see cref="WallArt"/>),
/// the dust soft specks (<see cref="DustArt"/>); the sky is stars (<see cref="StarBackdrop"/>) and the brightest
/// colors bloom with Godot's 2D glow. The weapons' shots glow: tracer rounds (<see cref="TracerArt"/>), heavy hostile
/// rounds as fireballs (<see cref="FireballArt"/>), muzzle flashes
/// (<see cref="MuzzleFlashArt"/>), the beam (<see cref="BeamArt"/>) and missiles with their exhaust
/// (<see cref="MissileArt"/>), and the siege cannon's shell inside the ring of its blast (<see cref="ShellArt"/>), a hostile mortar's shells with their marked spots (<see cref="MortarArt"/>). Hits throw sparks (<see cref="SparkArt"/>) or ripple along a shield
/// (<see cref="RippleArt"/>; an enemy's shielded hull glows blue, <see cref="HullShieldArt"/>), a kill bursts (<see cref="ExplosionArt"/>) and a missile's blast is a shockwave
/// (<see cref="BlastArt"/>). The pickups glow in the color of the HUD bar they fill (<see cref="PickupArt"/>), the exit
/// portal in violet (<see cref="PortalArt"/>). The ship and asteroids are drawn here only when their sprite file is missing. The other
/// effects stay line art.
/// </summary>
public abstract class RichLineArtPainter : LineArtPainter
{
    private const int DroneCorners = 6;

    private static readonly HullColors ShipHull = new(
        Fill: new Color(0.13f, 0.34f, 0.31f),
        Plate: new Color(0.22f, 0.5f, 0.44f),
        Panel: new Color(0.5f, 0.9f, 0.75f, 0.8f),
        Line: new Color(0.6f, 1.3f, 1f),
        Canopy: new Color(0.7f, 1.2f, 1.5f),
        Engine: new Color(0.9f, 1.3f, 1.8f));

    private static readonly HullColors EnemyHull = new(
        Fill: new Color(0.36f, 0.1f, 0.15f),
        Plate: new Color(0.5f, 0.16f, 0.22f),
        Panel: new Color(0.95f, 0.45f, 0.55f, 0.8f),
        Line: new Color(1.3f, 0.5f, 0.65f),
        Canopy: new Color(1.5f, 1.05f, 0.5f),
        Engine: new Color(1.8f, 0.8f, 0.35f));

    private static readonly Color DroneFill = new(0.25f, 0.14f, 0.05f);

    /// <summary>A drone's outline, and its hull ring in every style.</summary>
    protected static readonly Color DroneLine = new(1.4f, 0.85f, 0.3f);

    private static readonly Color DroneCore = new(2f, 1.2f, 0.4f);

    protected static readonly Color EnemyRing = new(1f, 0.4f, 0.55f);

    /// <summary>The hull ring of an enemy that is repaired, in the color of repairs (game/data/art/colors.json).</summary>
    protected static Color RepairRing => ArtStore.Current.Repair;

    public override Color Background => new(0.01f, 0.012f, 0.03f);

    public override bool HasBackdrop => true;

    public override bool Glows => true;

    /// <summary>Stars alone, for a sky whose texture is missing.</summary>
    public override void DrawBackdrop(CanvasItem canvas, Vector2 center, float halfSize)
    {
        StarBackdrop.DrawStars(canvas, center, halfSize);
    }

    public override void DrawWall(CanvasItem canvas, WallView view)
    {
        WallArt.Draw(canvas, view);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        RockArt.Draw(canvas, outline);
    }

    public override void DrawShip(CanvasItem canvas, string hullId, Vector2[] hull, float rotation, float condition, bool flashing)
    {
        HullArt.Draw(canvas, hull, Vector2.Right, ShipHull, flashing);
    }

    public override void DrawSpeck(CanvasItem canvas, Vector2 position, bool near, float variety)
    {
        DustArt.Draw(canvas, position, near, variety);
    }

    public override void DrawEnemy(CanvasItem canvas, string kindId, Vector2[] outline, Vector2 center, float heading, float radius, float condition, bool flashing, bool repairing)
    {
        HullArt.Draw(canvas, outline, Vector2.Right.Rotated(heading), EnemyHull, flashing);
        DrawCondition(canvas, center, radius, condition, repairing ? RepairRing : EnemyRing);
    }

    public override void DrawRound(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight)
    {
        TracerArt.Draw(canvas, position, velocity, weight, ShotColors.Player);
    }

    public override void DrawHostileRound(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight)
    {
        if (weight >= FireballArt.MinWeight)
        {
            FireballArt.Draw(canvas, position, velocity, weight);
            return;
        }

        TracerArt.Draw(canvas, position, velocity, weight, ShotColors.Hostile);
    }

    public override void DrawMissile(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight)
    {
        MissileArt.Draw(canvas, position, velocity, weight);
    }

    public override void DrawHostileMissile(CanvasItem canvas, HostileMissile missile)
    {
        MissileArt.DrawHostile(canvas, missile);
    }

    public override void DrawMendLink(CanvasItem canvas, Vector2 mender, Vector2 patient, float seconds)
    {
        MendArt.Draw(canvas, mender, patient, seconds);
    }

    public override void DrawMine(CanvasItem canvas, MineLook mine)
    {
        MineArt.Draw(canvas, mine);
    }

    public override void DrawHostileMine(CanvasItem canvas, MineLook mine)
    {
        HostileMineArt.Draw(canvas, mine);
    }

    public override void DrawHostileBranch(CanvasItem canvas, Vector2 center, float radius, float strength, float seconds)
    {
        HostileBranchArt.Draw(canvas, center, radius, strength, seconds);
    }

    public override void DrawCloaked(CanvasItem canvas, Vector2[] outline, float flash, float seconds)
    {
        CloakArt.DrawShimmer(canvas, outline, flash, seconds);
    }

    public override void DrawUncloaking(CanvasItem canvas, Vector2[] outline, float flash)
    {
        CloakArt.DrawFlash(canvas, outline, flash);
    }

    public override void DrawTeleportMark(CanvasItem canvas, TeleportMark mark)
    {
        TeleportArt.DrawMark(canvas, mark);
    }

    public override void DrawTeleportFlash(CanvasItem canvas, FadingMark flash)
    {
        TeleportArt.DrawFlash(canvas, flash);
    }

    public override void DrawShell(CanvasItem canvas, Shell shell)
    {
        ShellArt.Draw(canvas, shell);
    }

    public override void DrawMortarMark(CanvasItem canvas, MortarShell shell)
    {
        MortarArt.DrawMark(canvas, shell);
    }

    public override void DrawMortarShell(CanvasItem canvas, MortarShell shell)
    {
        MortarArt.DrawShell(canvas, shell);
    }

    public override void DrawExhaust(CanvasItem canvas, FadingMark puff)
    {
        MissileArt.DrawPuff(canvas, puff);
    }

    public override void DrawMuzzleFlash(CanvasItem canvas, Vector2 muzzle, MuzzleFlash flash)
    {
        MuzzleFlashArt.Draw(canvas, muzzle, flash);
    }

    public override void DrawBeam(CanvasItem canvas, BeamView beam)
    {
        if (beam.HalfWidth > 0)
        {
            WideBeamArt.Draw(canvas, beam);
        }
        else
        {
            BeamArt.Draw(canvas, beam);
        }
    }

    public override void DrawSpark(CanvasItem canvas, SparkBurst burst)
    {
        SparkArt.Draw(canvas, burst);
    }

    public override void DrawBlast(CanvasItem canvas, FadingMark blast)
    {
        BlastArt.Draw(canvas, blast);
    }

    public override void DrawExplosion(CanvasItem canvas, Explosion explosion)
    {
        ExplosionArt.Draw(canvas, explosion);
    }

    public override void DrawShieldRipple(CanvasItem canvas, ShieldRing ring, ShieldRipple ripple)
    {
        RippleArt.Draw(canvas, ring, ripple);
    }

    public override void DrawFrontShield(CanvasItem canvas, HullShield shield, bool flashing)
    {
        HullShieldArt.Draw(canvas, shield, flashing);
    }

    public override void DrawHullShieldRipple(CanvasItem canvas, HullShield shield, ShieldRipple ripple)
    {
        RippleArt.DrawOnHull(canvas, shield, ripple);
    }

    public override void DrawPickup(CanvasItem canvas, Pickup pickup, float seconds)
    {
        PickupArt.Draw(canvas, pickup, seconds);
    }

    public override void DrawPickupFlash(CanvasItem canvas, PickupFlash flash)
    {
        PickupArt.DrawFlash(canvas, flash);
    }

    public override void DrawPortal(CanvasItem canvas, Portal portal, float seconds)
    {
        PortalArt.Draw(canvas, portal, seconds);
    }

    public override void DrawPortalJump(CanvasItem canvas, Vector2 center, float radius, float progress)
    {
        PortalArt.DrawJump(canvas, center, radius, progress);
    }

    public override void DrawDrone(CanvasItem canvas, Vector2 center, float radius, float condition, bool flashing, bool armed)
    {
        var corners = Enumerable.Range(0, DroneCorners)
            .Select(index => center + (Vector2.Right.Rotated(Mathf.Tau * index / DroneCorners) * radius))
            .ToArray();
        canvas.DrawColoredPolygon(corners, flashing ? Colors.White : DroneFill);
        canvas.DrawArc(center, radius * 0.6f, 0, Mathf.Tau, 24, DroneLine with { A = 0.5f }, 1, true);
        canvas.DrawCircle(center, radius * 0.25f, DroneCore);
        canvas.DrawPolyline([.. corners, corners[0]], DroneLine, 1.5f, true);
        DrawCondition(canvas, center, radius, condition, DroneLine);
    }
}
