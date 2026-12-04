using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Draws what the fight puts in the arena besides the ship: the practice drones, the rounds in flight, the beams and the hits.</summary>
public partial class CombatView : Node2D
{
    private readonly StylePainter _painter = StylePainters.Default;

    private readonly HitEffects _effects = new();

    private Fight? _fight;

    private IReadOnlyList<Segment> _beams = [];

    /// <param name="beams">The beams of the last step, each from the ship to where it stopped.</param>
    public void Show(Fight fight, IReadOnlyList<ShotHit> hits, IReadOnlyList<Segment> beams)
    {
        _fight = fight;
        _beams = beams;
        foreach (var hit in hits)
        {
            _effects.Add(hit, fight.Drones);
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

        for (var index = 0; index < _fight.Drones.Count; index++)
        {
            var drone = _fight.Drones[index];
            if (!drone.IsBroken)
            {
                _painter.DrawDrone(this, drone.Position.ToGodot(), (float)drone.Placement.Radius, (float)drone.Condition, _effects.IsFlashing(index));
            }
        }

        foreach (var round in _fight.Rounds)
        {
            _painter.DrawRound(this, round.Position.ToGodot(), round.Velocity.ToGodot());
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
            _painter.DrawBurst(this, burst);
        }
    }
}
