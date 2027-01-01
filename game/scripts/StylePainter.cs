using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena's elements in one visual style. Nodes decide where things are; the painter decides how
/// they look. The style is rendered sprites (decision 0017, <see cref="SpritePainter"/>), over a code-drawn layer
/// for what has no sprite yet.
/// </summary>
public abstract class StylePainter
{
    /// <summary>Seconds of motion a velocity arrow shows: at 600 px/s the arrow is 180 px long.</summary>
    protected const float VelocityArrowSeconds = 0.3f;

    /// <summary>Pixels of a ship's gun from its pod to the muzzle, so it shows the aim at a glance.</summary>
    public const float TurretReach = 24;

    /// <summary>Pixels a practice turret's barrel reaches past its drone.</summary>
    public const float GunReach = 10;

    /// <summary>Below this speed no velocity arrow is drawn.</summary>
    private const float MinArrowSpeed = 5;

    /// <summary>Pixels a flame reaches from its engine or thruster, at its longer flicker; the shorter is 0.75 of it.</summary>
    private const float AfterburnerLength = 46;

    private const float SideJetLength = 48;

    private const float FlameHalfWidth = 7;

    /// <summary>Radians Overcharge's pulse advances each frame: about one beat every 0.4 s at 60 frames a second.</summary>
    private const float OverchargePulsePerFrame = 0.26f;

    /// <summary>Radians Reflect's inner ring shimmers each frame: a quick flicker, about 5 times a second at 60 frames a second.</summary>
    private const float ReflectShimmerPerFrame = 0.55f;

    /// <summary>Pixels between Reflect's mirror ring and its inner shimmer.</summary>
    private const float ReflectInnerGap = 4;

    /// <summary>How far out Overcharge's two rims trace the hull, as a scale of its outline.</summary>
    private static readonly float[] OverchargeRims = [1.15f, 1.3f];

    /// <summary>How far out Ram's three glows trace the prow, as a scale of its outline.</summary>
    private static readonly float[] RamRims = [1.06f, 1.14f, 1.24f];

    private static readonly Color FlameColor = new(1f, 0.55f, 0.15f);

    public abstract Color Background { get; }

    /// <summary>True when the style draws a backdrop that moves with the camera (<see cref="DrawBackdrop"/>).</summary>
    public virtual bool HasBackdrop => false;

    /// <summary>True when the style's brightest colors should bloom (Godot's 2D glow).</summary>
    public virtual bool Glows => false;

    /// <summary>
    /// Draws the backdrop behind everything around the camera's center, far enough to fill the view; nothing unless
    /// the style has one.
    /// </summary>
    /// <param name="halfSize">Pixels from the center to the farthest corner of the view.</param>
    public virtual void DrawBackdrop(CanvasItem canvas, Vector2 center, float halfSize)
    {
    }

    /// <summary>Draws the arena wall: a circle of the view's radius around the canvas origin.</summary>
    public abstract void DrawWall(CanvasItem canvas, WallView view);

    /// <summary>Draws an asteroid from its outline, a closed polygon in canvas coordinates.</summary>
    public abstract void DrawAsteroid(CanvasItem canvas, Vector2[] outline);

    /// <summary>Draws a piece of debris in its own frame: the canvas is already moved, turned and scaled to where the piece lies.</summary>
    /// <param name="kindId">Its kind's id (debris.json), which names its sprite.</param>
    /// <param name="outline">Its kind's outline, as the sprite was cut.</param>
    public abstract void DrawDebris(CanvasItem canvas, string kindId, Vector2[] outline);

    /// <summary>Draws a piece of debris of that kind, as above.</summary>
    public void DrawDebris(CanvasItem canvas, DebrisKind kind)
    {
        DrawDebris(canvas, kind.Id, [.. kind.Shape.Corners.Select(corner => corner.ToGodot())]);
    }

    /// <summary>
    /// Draws the ship pointing along +X of the canvas, which the node has turned by the given rotation. The hull
    /// is the outline from the ship data (nose along +X), the same shape the collisions use. A damaged ship shows the
    /// hull it has left (<paramref name="condition"/>, 0 to 1); a flashing hull was just hit. The hull's id
    /// (hulls.json) lets a style draw each hull its own way.
    /// </summary>
    public abstract void DrawShip(CanvasItem canvas, string hullId, Vector2[] hull, float rotation, float condition, bool flashing);

    /// <summary>Draws a dust speck of the near or the far layer.</summary>
    /// <param name="variety">From 0 to 1, fixed for the speck, so each looks a little different and keeps its look.</param>
    public abstract void DrawSpeck(CanvasItem canvas, Vector2 position, bool near, float variety);

    /// <summary>
    /// Draws a practice drone around its center; an armed one is a turret, whose gun <see cref="DrawGun"/> draws on it.
    /// A damaged one shows burn marks by the hull it has left (<paramref name="condition"/>, 0 to 1; its bar is the <see cref="HullBarLayer"/>'s); a flashing one was just hit.
    /// </summary>
    public abstract void DrawDrone(CanvasItem canvas, Vector2 center, float radius, float condition, bool flashing, bool armed);

    /// <summary>
    /// Draws an enemy ship from its hull outline, a closed polygon in canvas coordinates. A damaged one shows burn marks
    /// by the hull it has left (<paramref name="condition"/>, 0 to 1; its bar is the <see cref="HullBarLayer"/>'s) and
    /// pulses while it is repaired; a flashing one was just hit. Its nose points along <paramref name="heading"/> (radians). The kind's id
    /// (data/enemies) lets a style draw each kind its own way.
    /// </summary>
    public abstract void DrawEnemy(CanvasItem canvas, string kindId, Vector2[] outline, Vector2 center, float heading, float radius, float condition, bool flashing, bool repairing);

    /// <summary>
    /// Draws the glow of an enemy's fixed gun at its nose while it winds up (<paramref name="windUp"/> from 0 to 1, 1
    /// through the burst), growing with the enemy's size, with a dashed line along the nose, where the burst will fly.
    /// </summary>
    /// <param name="forward">Unit vector along the nose.</param>
    /// <param name="size">Pixels from the enemy's center to its farthest corner.</param>
    /// <param name="aimLine">Pixels of the dashed line (<see cref="GunParameters.AimLine"/>); null for the painter's short one.</param>
    public abstract void DrawNoseGlow(CanvasItem canvas, Vector2 nose, Vector2 forward, float size, float windUp, float? aimLine);

    /// <summary>
    /// Draws the glow of an enemy's mortar or missile launcher in the middle of its hull while it winds up
    /// (<paramref name="windUp"/> from 0 to 1, 1 through the salvo). It has no line: these fire to any side.
    /// </summary>
    /// <param name="size">Pixels from the enemy's center to its farthest corner.</param>
    public abstract void DrawHullGlow(CanvasItem canvas, Vector2 center, float size, float windUp);

    /// <summary>Draws the spot where a hostile mortar's shell will burst: as wide as its blast, with the time left.</summary>
    public abstract void DrawMortarMark(CanvasItem canvas, MortarShell shell);

    /// <summary>Draws a hostile mortar's shell flying over the arena to its spot.</summary>
    public abstract void DrawMortarShell(CanvasItem canvas, MortarShell shell);

    /// <summary>Draws the link through which a mender repairs another enemy (decision 0048), from the mender's center to its patient's.</summary>
    /// <param name="seconds">The arena's clock, for what runs along the link; it stops in the tactical pause.</param>
    public abstract void DrawMendLink(CanvasItem canvas, Vector2 mender, Vector2 patient, float seconds);

    /// <summary>
    /// Draws a raider's high-voltage strike: a white ring of the strike radius around its center that flashes and
    /// fades (<paramref name="progress"/> from 0 at the strike to 1).
    /// </summary>
    public abstract void DrawDischarge(CanvasItem canvas, Vector2 center, float radius, float progress);

    /// <summary>Draws an enemy's shield on the front of its hull, a glow along the shielded part; bright for a moment after it took a hit.</summary>
    public abstract void DrawFrontShield(CanvasItem canvas, HullShield shield, bool flashing);

    /// <summary>Draws the player's cannon round at its position, streaked along its velocity.</summary>
    /// <param name="weight">How heavy it looks, from its damage (<see cref="ShotWeight"/>).</param>
    public abstract void DrawRound(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight);

    /// <summary>Draws a blast missile at its position (its nose), pointing along its velocity.</summary>
    /// <param name="weight">How heavy it looks, from its blast damage (<see cref="ShotWeight"/>).</param>
    public abstract void DrawMissile(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight);

    /// <summary>Draws a target's missile (decision 0047) at its position, pointing along its velocity, in the red of the targets' shots.</summary>
    public abstract void DrawHostileMissile(CanvasItem canvas, HostileMissile missile);

    /// <summary>Draws one of the ship's mines, arming or armed and blinking (decision 0038).</summary>
    public abstract void DrawMine(CanvasItem canvas, MineLook mine);

    /// <summary>A mine a target laid, with the ring the ship must keep out of (decision 0056).</summary>
    public abstract void DrawHostileMine(CanvasItem canvas, MineLook mine);

    /// <summary>A target's spinning branch, thrown or spinning up in its hands (decision 0058).</summary>
    /// <param name="radius">Pixels from its middle to the rim of the circle that hurts the ship.</param>
    /// <param name="strength">1 in flight; from 0 to 1 while its thrower winds up.</param>
    /// <param name="seconds">The arena's clock, for the spin; it stops in the tactical pause.</param>
    public abstract void DrawHostileBranch(CanvasItem canvas, Vector2 center, float radius, float strength, float seconds);

    /// <summary>Draws the flash of an enemy's outline as its cloak comes on or goes off (decision 0059), in canvas coordinates.</summary>
    /// <param name="flash">From 1 at the change to 0 at its end.</param>
    public abstract void DrawCloakFlash(CanvasItem canvas, Vector2[] outline, float flash);

    /// <summary>Draws the spot where an enemy is about to land by a teleport (decision 0060), with the time left.</summary>
    public abstract void DrawTeleportMark(CanvasItem canvas, TeleportMark mark);

    /// <summary>Draws the flash where an enemy left by a teleport or landed, as it fades.</summary>
    /// <param name="flash">Its size is the enemy's radius.</param>
    public abstract void DrawTeleportFlash(CanvasItem canvas, FadingMark flash);

    /// <summary>Draws the siege cannon's shell in flight with a ring as wide as its blast (decision 0040).</summary>
    public abstract void DrawShell(CanvasItem canvas, Shell shell);

    /// <summary>Draws a puff of a missile's exhaust trail, which cools to smoke and fades as the mark ages.</summary>
    public abstract void DrawExhaust(CanvasItem canvas, FadingMark puff);

    /// <summary>Draws the flash of a shot at the muzzle that fired it, which fades as the flash ages.</summary>
    public abstract void DrawMuzzleFlash(CanvasItem canvas, Vector2 muzzle, MuzzleFlash flash);

    /// <summary>
    /// Draws a lock mark around a drone: solid when a missile in flight homes on it, faint when the next launch
    /// would lock it.
    /// </summary>
    public abstract void DrawLock(CanvasItem canvas, Vector2 center, float radius, bool locked);

    /// <summary>Draws a missile's blast: a shockwave out to the blast radius (the mark's size) that fades as the mark ages.</summary>
    public abstract void DrawBlast(CanvasItem canvas, FadingMark blast);

    /// <summary>Draws a kill bursting over its wreck, sized by its hull, as it ages.</summary>
    public abstract void DrawExplosion(CanvasItem canvas, Explosion explosion);

    /// <summary>Draws a hit rippling along the player's shield ring from where it struck, as it ages.</summary>
    public abstract void DrawShieldRipple(CanvasItem canvas, ShieldRing ring, ShieldRipple ripple);

    /// <summary>Draws a hit rippling along an enemy's shielded hull from where it struck, as it ages.</summary>
    public abstract void DrawHullShieldRipple(CanvasItem canvas, HullShield shield, ShieldRipple ripple);

    /// <summary>Draws a beam from the muzzle to where it stopped or its range ended: a ray or a wide strip, held or a fading pulse.</summary>
    public abstract void DrawBeam(CanvasItem canvas, BeamView beam);

    /// <summary>Draws one of the ship's guns from its pod along its aim, a unit vector in canvas directions.</summary>
    public abstract void DrawTurret(CanvasItem canvas, Vector2 pod, Vector2 aim);

    /// <summary>Draws the sparks a hit throws off a hull, an asteroid or the wall, as they age.</summary>
    public abstract void DrawSpark(CanvasItem canvas, SparkBurst burst);

    /// <summary>Draws the flames a pulse of the star's heat licks off a hull, away from the star, as they age.</summary>
    /// <param name="burst">On the hull's middle, as large as the hull; its normal points away from the star.</param>
    public abstract void DrawBurn(CanvasItem canvas, SparkBurst burst);

    /// <summary>Draws the dust a hull throws up as it hits the planet, as it ages.</summary>
    /// <param name="burst">Where the hull met the ground; its normal points up from there.</param>
    /// <param name="color">The dust's color, from the planet's surface (<see cref="PlanetSurface"/>).</param>
    public abstract void DrawDust(CanvasItem canvas, SparkBurst burst, Color color);

    /// <summary>Draws a target, or the player's ship, breaking up: pieces flying apart from its center as the wreck ages.</summary>
    public abstract void DrawWreck(CanvasItem canvas, Wreck wreck);

    /// <summary>Draws a hostile round (a turret's or an enemy's), which hurts the player, at its position, streaked along its velocity.</summary>
    /// <param name="weight">How heavy it looks, from its damage (<see cref="ShotWeight"/>).</param>
    public abstract void DrawHostileRound(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight);

    /// <summary>
    /// Draws a turret's gun on its drone: a barrel along the aim (a unit vector toward the ship) and, while it winds
    /// up (<paramref name="windUp"/> from 0 to 1), a charge that grows until the shot.
    /// </summary>
    public abstract void DrawGun(CanvasItem canvas, Vector2 center, float radius, Vector2 aim, float windUp);

    /// <summary>Draws an energy or repair pickup at its spot: ready to take, or a ring that fills as it comes back.</summary>
    /// <param name="seconds">The arena's clock, for the pickup's pulse; it stops in the tactical pause.</param>
    public abstract void DrawPickup(CanvasItem canvas, Pickup pickup, float seconds);

    /// <summary>Draws the flash of a pickup the ship just took, as it fades.</summary>
    public abstract void DrawPickupFlash(CanvasItem canvas, PickupFlash flash);

    /// <summary>Draws the exit portal at its spot: closed with its countdown, open, or with the ship charging in it.</summary>
    /// <param name="seconds">The arena's clock, for the portal's pulse and swirl; it stops in the tactical pause.</param>
    public abstract void DrawPortal(CanvasItem canvas, Portal portal, float seconds);

    /// <summary>Draws the flash of the ship's jump out through the portal, as it fades.</summary>
    /// <param name="progress">0 at the jump, 1 when the flash is gone.</param>
    public abstract void DrawPortalJump(CanvasItem canvas, Vector2 center, float radius, float progress);

    /// <summary>Draws the raised shield as a ring of the given radius around the canvas origin; bright for a moment after it took a hit.</summary>
    public abstract void DrawShield(CanvasItem canvas, float radius, bool flashing);

    /// <summary>Draws an arrow from the canvas origin showing where the ship is going and how fast.</summary>
    public void DrawVelocity(CanvasItem canvas, Vector2 velocity)
    {
        if (velocity.Length() < MinArrowSpeed)
        {
            return;
        }

        DrawArrow(canvas, velocity * VelocityArrowSeconds);
    }

    /// <summary>
    /// Draws the afterburner flame (nose along +X) back from the engine, the same in every style; drawn before the
    /// hull, so it shows where it leaves the outline. Its length flickers with the frame count, so a burning engine
    /// reads as alive.
    /// </summary>
    public void DrawAfterburner(CanvasItem canvas, Vector2 engine)
    {
        var length = Flicker(AfterburnerLength);
        Vector2[] flame = [engine + new Vector2(0, -FlameHalfWidth), engine + new Vector2(-length, 0), engine + new Vector2(0, FlameHalfWidth)];
        canvas.DrawPolyline(flame, FlameColor, 2, true);
    }

    /// <summary>
    /// Draws the side dash's jets (nose along +X): a flame out of each thruster on the flank away from the dash,
    /// toward that flank (<paramref name="flank"/> 1 right, -1 left), flickering like the afterburner's.
    /// </summary>
    public void DrawSideDash(CanvasItem canvas, IEnumerable<Vector2> thrusters, int flank)
    {
        var length = Flicker(SideJetLength);
        foreach (var thruster in thrusters)
        {
            Vector2[] flame = [thruster + new Vector2(-FlameHalfWidth, 0), thruster + new Vector2(0, flank * length), thruster + new Vector2(FlameHalfWidth, 0)];
            canvas.DrawPolyline(flame, FlameColor, 2, true);
        }
    }

    /// <summary>
    /// Draws Overcharge running (nose along +X), the same in every style: the hull's outline traced twice outside it
    /// in electric gold, pulsing with the frame count, the outer rim fainter; drawn before the hull, so it rims it.
    /// </summary>
    public static void DrawOvercharge(CanvasItem canvas, Vector2[] hull)
    {
        var pulse = 0.5f + (0.5f * Mathf.Sin(Engine.GetProcessFrames() * OverchargePulsePerFrame));
        for (var rim = 0; rim < OverchargeRims.Length; rim++)
        {
            var scale = OverchargeRims[rim];
            var outline = new Vector2[hull.Length + 1];
            for (var corner = 0; corner <= hull.Length; corner++)
            {
                outline[corner] = hull[corner % hull.Length] * scale;
            }

            var alpha = (0.35f + (0.55f * pulse)) / (rim + 1);
            canvas.DrawPolyline(outline, SignatureColors.Overcharge with { A = alpha }, 2.5f - rim, true);
        }
    }

    /// <summary>
    /// Draws Ram running (nose along +X), the same in every style: the prow traced three times just outside the hull in a
    /// hot orange that fades outward, like armor glowing as it plows ahead; drawn before the hull, so it rims it.
    /// </summary>
    /// <param name="prow">The part of the hull outline that rams, from one end through the nose to the other.</param>
    public static void DrawRam(CanvasItem canvas, Vector2[] prow)
    {
        if (prow.Length < 2)
        {
            return;
        }

        for (var rim = 0; rim < RamRims.Length; rim++)
        {
            var scale = RamRims[rim];
            var outline = prow.Select(point => point * scale).ToArray();
            canvas.DrawPolyline(outline, SignatureColors.Ram with { A = 0.9f / (rim + 1) }, 4f - rim, true);
        }
    }

    /// <summary>
    /// Draws Reflect running, the same in every style: a mirror ring at the shield's radius in pale mint, a faint
    /// fill and a thin second ring just inside it that shimmers with the frame count; brighter while a reflected round
    /// flashes it.
    /// </summary>
    /// <param name="radius">Pixels of the shield's ring from the ship's center.</param>
    public static void DrawReflect(CanvasItem canvas, float radius, bool flashing)
    {
        var shimmer = 0.5f + (0.5f * Mathf.Sin(Engine.GetProcessFrames() * ReflectShimmerPerFrame));
        var color = SignatureColors.Reflect;
        canvas.DrawCircle(Vector2.Zero, radius, color with { A = flashing ? 0.3f : 0.12f });
        canvas.DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 48, flashing ? Colors.White : color, flashing ? 4 : 3, true);
        canvas.DrawArc(Vector2.Zero, radius - ReflectInnerGap, 0, Mathf.Tau, 48, color with { A = 0.3f + (0.5f * shimmer) }, 1.5f, true);
    }

    protected abstract void DrawArrow(CanvasItem canvas, Vector2 tip);

    /// <summary>A flame's length, flickering between full and 0.75 every two frames.</summary>
    private static float Flicker(float length)
    {
        return Engine.GetProcessFrames() % 4 < 2 ? length : length * 0.75f;
    }

    /// <summary>The three corners of an arrow head at the tip, pointing away from the origin.</summary>
    protected static Vector2[] ArrowHead(Vector2 tip, float size)
    {
        var back = tip.Normalized() * -size;
        var side = back.Orthogonal() * 0.5f;
        return [tip, tip + back + side, tip + back - side];
    }
}
