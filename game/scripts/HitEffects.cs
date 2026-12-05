using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What the hits of the fight look like for a moment: a drone that is hit flashes, every hit throws a spark, a
/// drone that breaks up bursts into pieces, and a missile's blast flares as a ring. Only drawing; the hits
/// themselves are Core rules.
/// </summary>
public sealed class HitEffects
{
    private const double FlashSeconds = 0.08;

    private const double SparkSeconds = 0.25;

    private const double BurstSeconds = 0.7;

    private const double BlastSeconds = 0.45;

    private const float SparkSize = 6;

    private readonly Dictionary<int, double> _flashes = [];

    private List<FadingMark> _sparks = [];

    private List<FadingMark> _bursts = [];

    private List<FadingMark> _blasts = [];

    public IReadOnlyList<FadingMark> Sparks => _sparks;

    public IReadOnlyList<FadingMark> Bursts => _bursts;

    public IReadOnlyList<FadingMark> Blasts => _blasts;

    public bool IsEmpty => _flashes.Count == 0 && _sparks.Count == 0 && _bursts.Count == 0 && _blasts.Count == 0;

    /// <summary>A missile's blast: a ring of its radius that flares and fades.</summary>
    public void Add(Blast blast)
    {
        _blasts.Add(new FadingMark(blast.Center.ToGodot(), (float)blast.Radius, 0, BlastSeconds));
    }

    /// <param name="drones">The drones after the hit, for the place and size of a break-up.</param>
    public void Add(ShotHit hit, IReadOnlyList<Drone> drones)
    {
        _sparks.Add(new FadingMark(hit.Position.ToGodot(), SparkSize, 0, SparkSeconds));
        if (hit.DroneIndex is not { } index)
        {
            return;
        }

        _flashes[index] = FlashSeconds;
        if (hit.BrokeDrone)
        {
            var drone = drones[index];
            _bursts.Add(new FadingMark(drone.Position.ToGodot(), (float)drone.Placement.Radius, 0, BurstSeconds));
        }
    }

    public bool IsFlashing(int droneIndex)
    {
        return _flashes.ContainsKey(droneIndex);
    }

    public void Advance(double delta)
    {
        foreach (var index in _flashes.Keys.ToList())
        {
            _flashes[index] -= delta;
            if (_flashes[index] <= 0)
            {
                _flashes.Remove(index);
            }
        }

        _sparks = Aged(_sparks, delta);
        _bursts = Aged(_bursts, delta);
        _blasts = Aged(_blasts, delta);
    }

    private static List<FadingMark> Aged(List<FadingMark> marks, double delta)
    {
        return [.. marks.Select(mark => mark with { Age = mark.Age + delta }).Where(mark => mark.Age < mark.Duration)];
    }
}
