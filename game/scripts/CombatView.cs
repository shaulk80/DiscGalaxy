using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws what the fight puts in the arena besides the ship: the practice drones and turrets, the enemy ships, the
/// rounds and missiles in flight with their locks, the hostile rounds, the beams, the hits, the blasts and the ship
/// breaking up.
/// </summary>
public partial class CombatView : Node2D
{
    private readonly StylePainter _painter = StylePainters.Default;

    private readonly HitEffects _effects = new();

    private Fight? _fight;

    private IReadOnlyList<Segment> _beams = [];

    private int? _lockPreview;

    /// <summary>Pixels from the ship's center to its farthest corner, for the size of its break-up.</summary>
    public float ShipSize { get; set; }

    /// <param name="step">The last step: the fight, its hits, its beams (each from the ship to where it stopped) and its blasts.</param>
    /// <param name="lockPreview">The target a missile would lock if launched now, or null.</param>
    public void Show(FightStep step, int? lockPreview)
    {
        _fight = step.Fight;
        _beams = step.Beams;
        _lockPreview = lockPreview;
        foreach (var hit in step.Hits)
        {
            _effects.Add(hit, step.Fight.Targets);
        }

        foreach (var blast in step.Blasts)
        {
            _effects.Add(blast);
        }

        foreach (var hit in step.ShipHits)
        {
            _effects.Add(hit, step.Fight.Ship.Motion.Position, ShipSize);
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_effects.IsEmpty)
        {
            return;
        }

        _effects.Advance(delta);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_fight is null)
        {
            return;
        }

        DrawTargets(_fight);
        foreach (var round in _fight.Rounds)
        {
            _painter.DrawRound(this, round.Position.ToGodot(), round.Velocity.ToGodot());
        }

        foreach (var round in _fight.HostileRounds)
        {
            _painter.DrawHostileRound(this, round.Position.ToGodot(), round.Velocity.ToGodot());
        }

        foreach (var missile in _fight.Missiles)
        {
            _painter.DrawMissile(this, missile.Position.ToGodot(), missile.Velocity.ToGodot());
        }

        foreach (var beam in _beams)
        {
            _painter.DrawBeam(this, beam.From.ToGodot(), beam.To.ToGodot());
        }

        foreach (var spark in _effects.Sparks)
        {
            _painter.DrawSpark(this, spark);
        }

        foreach (var burst in _effects.Bursts)
        {
            _painter.DrawBurst(this, burst, false);
        }

        foreach (var impact in _effects.HullImpacts)
        {
            _painter.DrawImpact(this, impact, false);
        }

        foreach (var impact in _effects.ShieldImpacts)
        {
            _painter.DrawImpact(this, impact, true);
        }

        foreach (var wreck in _effects.Wrecks)
        {
            _painter.DrawBurst(this, wreck, true);
        }

        foreach (var blast in _effects.Blasts)
        {
            _painter.DrawBlast(this, blast);
        }
    }

    /// <summary>
    /// The targets that are not broken, each with a lock mark when a missile in flight homes on it or the next launch
    /// would; a turret's gun aimed at the ship, an enemy's nose glowing before its burst.
    /// </summary>
    private void DrawTargets(Fight fight)
    {
        var locked = new HashSet<int>();
        foreach (var missile in fight.Missiles)
        {
            if (missile.Target is { } target)
            {
                locked.Add(target);
            }
        }

        for (var index = 0; index < fight.Targets.Count; index++)
        {
            var target = fight.Targets[index];
            if (target.IsBroken)
            {
                continue;
            }

            var center = target.Position.ToGodot();
            var radius = (float)target.Shape.Radius;
            var flashing = _effects.IsFlashing(index);
            if (target is Enemy enemy)
            {
                DrawEnemy(enemy, center, radius, flashing);
            }
            else
            {
                _painter.DrawDrone(this, center, radius, (float)target.Condition, flashing);
            }

            if (target is Drone { Placement.Gun: not null })
            {
                var aim = (fight.Ship.Motion.Position - target.Position).ToGodot().Normalized();
                _painter.DrawGun(this, center, radius, aim, (float)target.WindUpFraction);
            }

            if (locked.Contains(index) || _lockPreview == index)
            {
                _painter.DrawLock(this, center, radius, locked.Contains(index));
            }
        }
    }

    private void DrawEnemy(Enemy enemy, Vector2 center, float radius, bool flashing)
    {
        var motion = enemy.Motion;
        var outline = enemy.Kind.HullShape.Placed(motion.Position, motion.Heading).Corners.Select(corner => corner.ToGodot()).ToArray();
        _painter.DrawEnemy(this, outline, center, radius, (float)enemy.Condition, flashing);
        if (enemy.WindUpFraction > 0)
        {
            var forward = Vec2.FromAngle(motion.Heading).ToGodot();
            _painter.DrawNoseGlow(this, center + (forward * radius), forward, (float)enemy.WindUpFraction);
        }
    }
}
