using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the hits of the fight look like for a moment. A hit on a hull flashes it white-hot and throws sparks off it
/// (<see cref="SparkBurst"/>), more and farther for a heavier hit; a hit on an enemy's shield flashes the shield and
/// ripples along it from where it struck (<see cref="ShieldRipples"/>), with no sparks, so the two read apart at a
/// glance. Rounds and blasts on an asteroid or the wall throw sparks too; a beam's hits throw none, since the beam
/// burns where it stops. A target that breaks bursts (<see cref="Explosion"/>) over its wreck (<see cref="Wreck"/>),
/// and so does the player's ship when its hull is gone; a hostile round or a strike on the ship's hull throws sparks
/// (the ship's own flash and its shield's ripples are <see cref="ShipNode"/>'s). A missile's blast is a shockwave
/// (<see cref="BlastArt"/>), and a raider's strike flashes as a white ring around it. Only drawing; the hits
/// themselves are Core rules.
/// </summary>
public sealed class HitEffects
{
    private const double FlashSeconds = 0.08;

    /// <summary>Seconds a wreck takes to fall apart and fade.</summary>
    public const double WreckSeconds = 1.4;

    private const double DischargeSeconds = 0.35;

    private readonly Dictionary<int, double> _flashes = [];

    private readonly Dictionary<int, double> _shieldFlashes = [];

    private readonly Dictionary<int, double> _discharges = [];

    private readonly ShieldRipples _ripples = new();

    private List<SparkBurst> _sparks = [];

    private List<FadingMark> _blasts = [];

    private List<Wreck> _wrecks = [];

    private List<Explosion> _explosions = [];

    public IReadOnlyList<SparkBurst> Sparks => _sparks;

    public IReadOnlyList<FadingMark> Blasts => _blasts;

    /// <summary>Targets and the player's ship breaking up.</summary>
    public IReadOnlyList<Wreck> Wrecks => _wrecks;

    /// <summary>The bursts over the wrecks.</summary>
    public IReadOnlyList<Explosion> Explosions => _explosions;

    /// <summary>Hits on the enemies' shields.</summary>
    public ShieldRipples Ripples => _ripples;

    public bool IsEmpty =>
        _flashes.Count == 0 && _shieldFlashes.Count == 0 && _discharges.Count == 0 && _sparks.Count == 0 && _blasts.Count == 0
        && _wrecks.Count == 0 && _explosions.Count == 0 && _ripples.IsEmpty;

    /// <summary>
    /// A hostile round or a strike on the player's ship: sparks off the hull when it reached the hull, and a burst and
    /// a break-up when it was the last hit.
    /// </summary>
    /// <param name="ship">The ship after the hit.</param>
    /// <param name="hull">The ship's hull outline from the ship data (<see cref="ShipParameters.HullShape"/>).</param>
    public void Add(ShipHit hit, Ship ship, Polygon hull)
    {
        if (hit.Damage > hit.Absorbed)
        {
            AddSparks(hit.Position.ToGodot(), Off(hit.Position, ship.Motion.Position), hit.Damage);
        }

        if (hit.Destroyed)
        {
            AddWreck(Wreck.Of(ship, hull, WreckSeconds));
        }
    }

    /// <summary>A missile's blast: a shockwave out to its radius.</summary>
    public void Add(Blast blast)
    {
        _blasts.Add(new FadingMark(blast.Center.ToGodot(), (float)blast.Radius, 0, BlastArt.Seconds));
    }

    /// <param name="targets">The targets after the hit, for the place and size of a break-up and the heading of a shield.</param>
    public void Add(ShotHit hit, IReadOnlyList<ITarget> targets)
    {
        var position = hit.Position.ToGodot();
        var target = hit.TargetIndex is { } index && index < targets.Count ? targets[index] : null;
        if (hit.Target == HitTarget.Shield && target is not null)
        {
            _shieldFlashes[hit.TargetIndex!.Value] = FlashSeconds;
            var heading = target is Enemy enemy ? (float)enemy.Motion.Heading : 0;
            _ripples.Add(hit.TargetIndex, target.Position.ToGodot(), heading, position);
            return;
        }

        if (hit.Weapon != WeaponKind.Beam)
        {
            AddSparks(position, Normal(hit, target), hit.Damage);
        }

        if (target is null)
        {
            return;
        }

        _flashes[hit.TargetIndex!.Value] = FlashSeconds;
        if (hit.BrokeTarget)
        {
            AddWreck(Wreck.Of(target, WreckSeconds));
        }
    }

    /// <summary>A target struck the ship (<see cref="FightStep.Strikers"/>): its discharge ring flashes around it.</summary>
    public void AddStrike(int targetIndex)
    {
        _discharges[targetIndex] = DischargeSeconds;
    }

    /// <summary>How far the target's discharge ring has faded, 0 at the strike to 1; null when it shows none.</summary>
    public float? DischargeProgress(int targetIndex)
    {
        return _discharges.TryGetValue(targetIndex, out var left) ? (float)(1 - (left / DischargeSeconds)) : null;
    }

    public bool IsFlashing(int targetIndex)
    {
        return _flashes.ContainsKey(targetIndex);
    }

    /// <summary>True for a moment after the target's shield stopped a shot.</summary>
    public bool IsShieldFlashing(int targetIndex)
    {
        return _shieldFlashes.ContainsKey(targetIndex);
    }

    public void Advance(double delta)
    {
        Fade(_flashes, delta);
        Fade(_shieldFlashes, delta);
        Fade(_discharges, delta);
        _ripples.Advance(delta);

        _sparks = [.. _sparks.Select(burst => burst with { Mark = Older(burst.Mark, delta) }).Where(burst => burst.Mark.Progress < 1)];
        _blasts = [.. _blasts.Select(mark => Older(mark, delta)).Where(mark => mark.Progress < 1)];
        _wrecks = [.. _wrecks.Select(wreck => wreck with { Mark = Older(wreck.Mark, delta) }).Where(wreck => wreck.Mark.Progress < 1)];
        _explosions = [.. _explosions.Select(burst => burst with { Mark = Older(burst.Mark, delta) }).Where(burst => burst.Mark.Progress < 1)];
    }

    private void AddSparks(Vector2 position, Vector2 normal, double damage)
    {
        var mark = new FadingMark(position, SparkArt.Reach * ShotWeight.Of(damage), 0, SparkArt.Seconds);
        _sparks.Add(new SparkBurst(mark, normal, SeedNoise.At(position) ^ (ulong)_sparks.Count));
    }

    private void AddWreck(Wreck wreck)
    {
        _wrecks.Add(wreck);
        _explosions.Add(Explosion.Over(wreck, ExplosionArt.Seconds));
    }

    /// <summary>Which way the sparks fly: off the target's hull, in from the wall, all around off an asteroid.</summary>
    private static Vector2 Normal(ShotHit hit, ITarget? target)
    {
        if (target is not null)
        {
            return Off(hit.Position, target.Position);
        }

        // The arena's wall is a circle around the origin.
        return hit.Target == HitTarget.Wall ? Off(Vec2.Zero, hit.Position) : Vector2.Zero;
    }

    /// <summary>Unit vector from the center out through the point; zero when they meet.</summary>
    private static Vector2 Off(Vec2 point, Vec2 center)
    {
        return (point - center).ToGodot().Normalized();
    }

    private static void Fade(Dictionary<int, double> flashes, double delta)
    {
        foreach (var index in flashes.Keys.ToList())
        {
            flashes[index] -= delta;
            if (flashes[index] <= 0)
            {
                flashes.Remove(index);
            }
        }
    }

    private static FadingMark Older(FadingMark mark, double delta)
    {
        return mark with { Age = mark.Age + delta };
    }
}
