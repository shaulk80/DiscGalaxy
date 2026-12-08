using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The effects in line art, the style of decision 0003 that the sprite style (decision 0017) keeps for them until M6:
/// rounds, beams, missiles, blasts, sparks, impacts, shields, guns, warnings and the velocity arrow, as thin lines.
/// Ships, asteroids and the sky are drawn by the painters built on it (<see cref="RichLineArtPainter"/>,
/// <see cref="SpritePainter"/>).
/// </summary>
public abstract class LineArtPainter : StylePainter
{
    private const int BurstPieces = 6;

    private const int ImpactRays = 8;

    /// <summary>Pixels of a round's streak.</summary>
    private const float RoundLength = 10;

    /// <summary>Pixels of a missile's body.</summary>
    private const float MissileLength = 12;

    private const int LockCorners = 4;

    /// <summary>Half the angle of each arc of a lock mark, in radians.</summary>
    private const float LockArcHalf = 0.35f;

    /// <summary>Pixels of the turret barrel from the ship's center; past the hull, so it shows the aim at a glance.</summary>
    private const float TurretLength = 24;

    /// <summary>Pixels a turret's barrel reaches past its drone.</summary>
    private const float GunReach = 10;

    /// <summary>Pixels of the dashed line that shows where a winding-up turret will shoot.</summary>
    private const float WarningLength = 140;

    /// <summary>Kinks of the jagged arc on a discharge ring.</summary>
    private const int DischargeKinks = 28;

    /// <summary>How far a kink of the jagged arc strays from the ring, as a share of its radius.</summary>
    private const float DischargeJitter = 0.07f;

    private static readonly Color ShipColor = new(0.45f, 1f, 0.75f);

    private static readonly Color ArrowColor = new(1f, 0.85f, 0.3f, 0.8f);

    private static readonly Color DroneColor = new(1f, 0.6f, 0.2f);

    private static readonly Color EnemyShieldColor = new(1f, 0.75f, 0.85f, 0.8f);

    private static readonly Color FlashColor = new(1f, 1f, 1f);

    private static readonly Color RoundColor = new(1f, 0.95f, 0.6f);

    private static readonly Color BeamColor = new(0.55f, 0.85f, 1f);

    private static readonly Color MissileColor = new(1f, 0.45f, 0.85f);

    private static readonly Color HostileColor = new(1f, 0.2f, 0.2f);

    private static readonly Color ShieldColor = new(0.4f, 0.7f, 1f);

    public override void DrawNoseGlow(CanvasItem canvas, Vector2 nose, Vector2 forward, float size, float windUp, float? aimLine)
    {
        // A pirate fighter (size 15) gets a glow of 2 px growing to 7 px; larger hulls get a larger one.
        canvas.DrawCircle(nose, size * (0.13f + (0.33f * windUp)), HostileColor with { A = 0.35f + (0.5f * windUp) });
        canvas.DrawDashedLine(nose, nose + (forward * (aimLine ?? WarningLength)), HostileColor with { A = windUp }, 1.5f, 8, true, true);
    }

    public override void DrawDischarge(CanvasItem canvas, Vector2 center, float radius, float progress)
    {
        // A white disc and a thick ring that fade, with a jagged arc along the ring that changes every frame, so the
        // strike reads as electric.
        var fade = 1 - progress;
        canvas.DrawCircle(center, radius, FlashColor with { A = 0.35f * fade * fade });
        canvas.DrawArc(center, radius, 0, Mathf.Tau, 48, FlashColor with { A = fade }, 1 + (4 * fade), true);
        var frame = Engine.GetProcessFrames();
        var arc = new Vector2[DischargeKinks + 1];
        for (var index = 0; index < DischargeKinks; index++)
        {
            var kink = (int)(((ulong)index * 7 + frame) % 5) - 2;
            var reach = radius * (1 + (DischargeJitter * kink / 2));
            arc[index] = center + (Vector2.Right.Rotated(Mathf.Tau * index / DischargeKinks) * reach);
        }

        arc[DischargeKinks] = arc[0];
        canvas.DrawPolyline(arc, FlashColor with { A = 0.8f * fade }, 2, true);
    }

    public override void DrawFrontShield(CanvasItem canvas, Vector2 center, float radius, float heading, float halfAngle, bool flashing)
    {
        canvas.DrawArc(center, radius, heading - halfAngle, heading + halfAngle, 24, flashing ? FlashColor : EnemyShieldColor, flashing ? 4 : 3, true);
    }

    /// <summary>The hull left, as a ring that shrinks clockwise from the top; none while the target is whole.</summary>
    protected static void DrawCondition(CanvasItem canvas, Vector2 center, float radius, float condition, Color color)
    {
        if (condition < 1)
        {
            canvas.DrawArc(center, radius + 5, -Mathf.Pi / 2, (-Mathf.Pi / 2) + (Mathf.Tau * condition), 24, color with { A = 0.7f }, 2, true);
        }
    }

    public override void DrawRound(CanvasItem canvas, Vector2 position, Vector2 velocity)
    {
        canvas.DrawLine(position - (velocity.Normalized() * RoundLength), position, RoundColor, 2, true);
    }

    public override void DrawMissile(CanvasItem canvas, Vector2 position, Vector2 velocity)
    {
        var forward = velocity.Normalized();
        var tail = position - (forward * MissileLength);
        canvas.DrawLine(tail, position, MissileColor, 3, true);
        canvas.DrawCircle(tail - (forward * 2), Engine.GetProcessFrames() % 4 < 2 ? 2.5f : 1.5f, RoundColor);
    }

    public override void DrawLock(CanvasItem canvas, Vector2 center, float radius, bool locked)
    {
        // Four short arcs around the target, outside its hull ring.
        var color = MissileColor with { A = locked ? 1f : 0.45f };
        var reach = radius + 11;
        for (var corner = 0; corner < LockCorners; corner++)
        {
            var middle = (Mathf.Tau * corner / LockCorners) + (Mathf.Pi / 4);
            canvas.DrawArc(center, reach, middle - LockArcHalf, middle + LockArcHalf, 6, color, locked ? 2 : 1.5f, true);
        }
    }

    public override void DrawBlast(CanvasItem canvas, FadingMark blast)
    {
        var fade = 1 - blast.Progress;
        var radius = blast.Size * (0.4f + (0.6f * Mathf.Sqrt(blast.Progress)));
        canvas.DrawCircle(blast.Position, radius, MissileColor with { A = 0.18f * fade });
        canvas.DrawArc(blast.Position, radius, 0, Mathf.Tau, 32, MissileColor with { A = fade }, 2.5f, true);
        canvas.DrawArc(blast.Position, blast.Size, 0, Mathf.Tau, 32, MissileColor with { A = 0.3f * fade }, 1, true);
    }

    public override void DrawBeam(CanvasItem canvas, Vector2 from, Vector2 to)
    {
        // A faint halo that flickers with the frame count around a thin bright core, so a burning beam reads as alive.
        var halo = Engine.GetProcessFrames() % 4 < 2 ? 7f : 5f;
        canvas.DrawLine(from, to, BeamColor with { A = 0.25f }, halo, true);
        canvas.DrawLine(from, to, BeamColor, 2, true);
        canvas.DrawCircle(to, 3, BeamColor);
    }

    public override void DrawTurret(CanvasItem canvas, Vector2 aim)
    {
        canvas.DrawCircle(Vector2.Zero, 3, RoundColor);
        canvas.DrawLine(Vector2.Zero, aim * TurretLength, RoundColor, 2, true);
    }

    public override void DrawSpark(CanvasItem canvas, FadingMark spark)
    {
        var color = RoundColor with { A = 1 - spark.Progress };
        var reach = spark.Size * (1 - spark.Progress);
        canvas.DrawLine(spark.Position - new Vector2(reach, reach), spark.Position + new Vector2(reach, reach), color, 1.5f, true);
        canvas.DrawLine(spark.Position - new Vector2(reach, -reach), spark.Position + new Vector2(reach, -reach), color, 1.5f, true);
    }

    public override void DrawHostileRound(CanvasItem canvas, Vector2 position, Vector2 velocity)
    {
        canvas.DrawLine(position - (velocity.Normalized() * RoundLength), position, HostileColor, 3, true);
        canvas.DrawCircle(position, 2.5f, HostileColor);
    }

    public override void DrawGun(CanvasItem canvas, Vector2 center, float radius, Vector2 aim, float windUp)
    {
        canvas.DrawLine(center, center + (aim * (radius + GunReach)), HostileColor, 3, true);
        if (windUp <= 0)
        {
            return;
        }

        // The charge grows to fill the turret, and a dashed line shows where the shot will go.
        canvas.DrawCircle(center, radius * 0.8f * windUp, HostileColor with { A = 0.35f + (0.5f * windUp) });
        var from = center + (aim * (radius + GunReach));
        canvas.DrawDashedLine(from, from + (aim * WarningLength), HostileColor with { A = windUp }, 1.5f, 8, true, true);
    }

    public override void DrawImpact(CanvasItem canvas, FadingMark impact, bool shielded)
    {
        var fade = 1 - impact.Progress;
        var color = (shielded ? ShieldColor : HostileColor) with { A = fade };
        var radius = impact.Size * (0.3f + (0.7f * Mathf.Sqrt(impact.Progress)));
        canvas.DrawCircle(impact.Position, radius * 0.6f, FlashColor with { A = fade * fade });
        canvas.DrawArc(impact.Position, radius, 0, Mathf.Tau, 20, color, 2.5f, true);
        for (var index = 0; index < ImpactRays; index++)
        {
            var direction = Vector2.Right.Rotated(Mathf.Tau * index / ImpactRays);
            canvas.DrawLine(impact.Position + (direction * radius), impact.Position + (direction * radius * 1.6f), color, 2, true);
        }
    }

    public override void DrawShield(CanvasItem canvas, float radius, bool flashing)
    {
        canvas.DrawCircle(Vector2.Zero, radius, ShieldColor with { A = flashing ? 0.35f : 0.1f });
        canvas.DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 32, flashing ? FlashColor : ShieldColor, flashing ? 3 : 2, true);
    }

    public override void DrawWreck(CanvasItem canvas, Wreck wreck)
    {
        var burst = wreck.Mark;
        var color = (wreck.Ship ? ShipColor : DroneColor) with { A = 1 - burst.Progress };
        var distance = burst.Size * (0.5f + (2 * burst.Progress));
        for (var index = 0; index < BurstPieces; index++)
        {
            var direction = Vector2.Right.Rotated((Mathf.Tau * index / BurstPieces) + 0.3f);
            var start = burst.Position + (direction * distance);
            canvas.DrawLine(start, start + (direction.Orthogonal() * burst.Size * 0.6f), color, 2, true);
        }
    }

    protected override void DrawArrow(CanvasItem canvas, Vector2 tip)
    {
        canvas.DrawLine(Vector2.Zero, tip, ArrowColor, 1.5f, true);
        var head = ArrowHead(tip, 10);
        canvas.DrawPolyline([.. head, head[0]], ArrowColor, 1.5f, true);
    }
}
