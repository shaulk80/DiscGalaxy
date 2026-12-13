using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// A sheet for a look at the hits and kills (<see cref="HitCheck"/>), drawn by the style's painter on the arena's
/// background, each row at several ages: a pirate's kill and a raider's, a missile's shockwave, sparks from an
/// autocannon round and a gunship's round, a hit rippling on the player's shield and on the gunship's shielded front
/// (its hull from enemies.json, at <see cref="GunshipScale"/>).
/// </summary>
public partial class HitSheet : Node2D
{
    private const float ColumnWidth = 240;

    private const float Left = 130;

    private const string GunshipId = "brakk-gunship";

    /// <summary>The gunship's hull is drawn at this share of its size, so it fits a column.</summary>
    private const float GunshipScale = 0.6f;

    private static readonly Color HullLine = new(0.5f, 0.5f, 0.6f, 0.6f);

    /// <summary>The effects' ages, as shares of their time.</summary>
    private static readonly float[] Ages = [0.02f, 0.12f, 0.3f, 0.5f, 0.75f];

    /// <summary>Hull reach of a pirate fighter and of a raider (enemies.json); a gunship's, 110, would fill the sheet.</summary>
    private static readonly float[] KillSizes = [30, 48];

    public override void _Draw()
    {
        var painter = StylePainters.Current;
        DrawRect(GetViewportRect(), painter.Background);
        for (var column = 0; column < Ages.Length; column++)
        {
            var x = Left + (column * ColumnWidth);
            var age = Ages[column];
            for (var row = 0; row < KillSizes.Length; row++)
            {
                var mark = new FadingMark(new Vector2(x, 85 + (row * 185)), KillSizes[row], age * ExplosionArt.Seconds, ExplosionArt.Seconds);
                painter.DrawExplosion(this, new Explosion(mark, Vector2.Zero, (ulong)(row + 1)));
            }

            painter.DrawBlast(this, new FadingMark(new Vector2(x, 445), 50, age * BlastArt.Seconds, BlastArt.Seconds));
            DrawSparks(painter, x, age);
            DrawRipples(painter, x, age);
        }
    }

    private void DrawSparks(StylePainter painter, float x, float age)
    {
        float[] weights = [ShotWeight.Of(5), ShotWeight.Of(25)];
        for (var row = 0; row < weights.Length; row++)
        {
            var mark = new FadingMark(new Vector2(x - 50 + (row * 100), 560), SparkArt.Reach * weights[row], age * SparkArt.Seconds, SparkArt.Seconds);
            painter.DrawSpark(this, new SparkBurst(mark, Vector2.Up, (ulong)(row + 7)));
        }
    }

    private void DrawRipples(StylePainter painter, float x, float age)
    {
        var ripple = new ShieldRipple(null, -0.4f, age * ShieldRipples.Seconds, ShieldRipples.Seconds);
        var ship = new ShieldRing(new Vector2(x - 55, 660), 36, 0);
        DrawSetTransform(ship.Center, 0, Vector2.One);
        painter.DrawShield(this, ship.Radius, false);
        painter.DrawShieldRipple(this, ship with { Center = Vector2.Zero }, ripple);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);

        if (DataFiles.LoadEnemies().Value?.Find(GunshipId) is not { FrontShield: { } frontShield } gunship)
        {
            return;
        }

        var hull = new Polygon([.. gunship.HullShape.Corners.Select(corner => corner * GunshipScale)]);
        var enemy = new HullShield(new Vector2(x + 50, 600), Mathf.Pi / 2, (float)frontShield.HalfAngle, hull);
        Vector2[] outline = [.. hull.Placed(Vec2.Zero, enemy.Heading).Corners.Select(corner => enemy.Center + corner.ToGodot())];
        DrawPolyline([.. outline, outline[0]], HullLine, 1, true);
        painter.DrawFrontShield(this, enemy, false);
        painter.DrawHullShieldRipple(this, enemy, ripple with { Angle = 0.4f });
    }
}
