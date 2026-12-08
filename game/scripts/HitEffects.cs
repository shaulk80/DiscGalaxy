using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the hits of the fight look like for a moment: a target that is hit flashes (its hull, or the shield that
/// stopped the shot), every hit throws a spark, a target that breaks up falls apart as a wreck (<see cref="Wreck"/>),
/// and a missile's blast flares as a ring. A raider's strike flashes as a white ring around it. A hostile round or a
/// strike on the ship flares where it struck, the shield's ring or the hull, and the ship falls apart when its hull is
/// gone. Only drawing; the hits themselves are Core rules.
/// </summary>
public sealed class HitEffects
{
    private const double FlashSeconds = 0.08;

    private const double SparkSeconds = 0.25;

    /// <summary>Seconds a wreck takes to fall apart and fade.</summary>
    public const double WreckSeconds = 1.4;

    private const double BlastSeconds = 0.45;

    private const double ImpactSeconds = 0.5;

    private const double DischargeSeconds = 0.35;

    private const float SparkSize = 6;

    private const float ImpactSize = 18;

    private readonly Dictionary<int, double> _flashes = [];

    private readonly Dictionary<int, double> _shieldFlashes = [];

    private readonly Dictionary<int, double> _discharges = [];

    private List<FadingMark> _sparks = [];

    private List<FadingMark> _blasts = [];

    private List<Wreck> _wrecks = [];

    private List<FadingMark> _hullImpacts = [];

    private List<FadingMark> _shieldImpacts = [];

    public IReadOnlyList<FadingMark> Sparks => _sparks;

    public IReadOnlyList<FadingMark> Blasts => _blasts;

    /// <summary>Targets and the player's ship breaking up.</summary>
    public IReadOnlyList<Wreck> Wrecks => _wrecks;

    /// <summary>Hostile rounds that reached the hull.</summary>
    public IReadOnlyList<FadingMark> HullImpacts => _hullImpacts;

    /// <summary>Hostile rounds that the shield stopped at its ring.</summary>
    public IReadOnlyList<FadingMark> ShieldImpacts => _shieldImpacts;

    public bool IsEmpty =>
        _flashes.Count == 0 && _shieldFlashes.Count == 0 && _discharges.Count == 0 && _sparks.Count == 0 && _blasts.Count == 0
        && _wrecks.Count == 0 && _hullImpacts.Count == 0 && _shieldImpacts.Count == 0;

    /// <summary>
    /// A hostile round on the player's ship: an impact flare where it met the shield's ring or the hull, and a
    /// break-up when it was the last hit.
    /// </summary>
    /// <param name="ship">The ship after the hit.</param>
    /// <param name="hull">The ship's hull outline from the ship data (<see cref="ShipParameters.HullShape"/>).</param>
    public void Add(ShipHit hit, Ship ship, Polygon hull)
    {
        var impact = new FadingMark(hit.Position.ToGodot(), ImpactSize, 0, ImpactSeconds);
        (hit.IsShielded ? _shieldImpacts : _hullImpacts).Add(impact);
        if (hit.Destroyed)
        {
            _wrecks.Add(Wreck.Of(ship, hull, WreckSeconds));
        }
    }

    /// <summary>A missile's blast: a ring of its radius that flares and fades.</summary>
    public void Add(Blast blast)
    {
        _blasts.Add(new FadingMark(blast.Center.ToGodot(), (float)blast.Radius, 0, BlastSeconds));
    }

    /// <param name="targets">The targets after the hit, for the place and size of a break-up.</param>
    public void Add(ShotHit hit, IReadOnlyList<ITarget> targets)
    {
        _sparks.Add(new FadingMark(hit.Position.ToGodot(), SparkSize, 0, SparkSeconds));
        if (hit.TargetIndex is not { } index)
        {
            return;
        }

        (hit.Target == HitTarget.Shield ? _shieldFlashes : _flashes)[index] = FlashSeconds;
        if (hit.BrokeTarget)
        {
            _wrecks.Add(Wreck.Of(targets[index], WreckSeconds));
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

        _sparks = Aged(_sparks, delta);
        _blasts = Aged(_blasts, delta);
        _wrecks = [.. _wrecks.Select(wreck => wreck with { Mark = Older(wreck.Mark, delta) }).Where(wreck => wreck.Mark.Progress < 1)];
        _hullImpacts = Aged(_hullImpacts, delta);
        _shieldImpacts = Aged(_shieldImpacts, delta);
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

    private static List<FadingMark> Aged(List<FadingMark> marks, double delta)
    {
        return [.. marks.Select(mark => Older(mark, delta)).Where(mark => mark.Progress < 1)];
    }

    private static FadingMark Older(FadingMark mark, double delta)
    {
        return mark with { Age = mark.Age + delta };
    }
}
