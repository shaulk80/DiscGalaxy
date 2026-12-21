using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// What firing looks like for a moment: a muzzle flash for every round, shell and missile a step fired
/// (<see cref="FightStep.Fired"/>), at the muzzle of the ship or the target that fired it, and the exhaust trail
/// every missile in flight leaves behind, and each pulse of a pulse beam fading after its step. Sized from the shot's damage in the data (<see cref="ShotWeight"/>). Only
/// drawing; the shots themselves are Core rules.
/// </summary>
public sealed class ShotEffects
{
    private const double FlashSeconds = 0.07;

    /// <summary>A launch flares a little longer than a round's flash.</summary>
    private const double LaunchSeconds = 0.12;

    /// <summary>Pixels a round's flash reaches forward at weight 1.</summary>
    private const float FlashSize = 16;

    /// <summary>A launch's flash as a share of a round's of the same weight; the missile's flame and trail carry the rest.</summary>
    private const float LaunchShare = 0.75f;

    private const double PuffSeconds = 0.55;

    /// <summary>Pixels a puff of exhaust widens to, at weight 1.</summary>
    private const float PuffSize = 6;

    /// <summary>Puffs each missile leaves per fight step, spread along its move, so the trail has no gaps.</summary>
    private const int PuffsPerStep = 2;

    private List<MuzzleFlash> _flashes = [];

    private List<FadingMark> _puffs = [];

    private List<PulseTrace> _pulses = [];

    public IReadOnlyList<MuzzleFlash> Flashes => _flashes;

    /// <summary>The missiles' exhaust trails.</summary>
    public IReadOnlyList<FadingMark> Puffs => _puffs;

    /// <summary>The pulse beams' pulses, fading.</summary>
    public IReadOnlyList<PulseTrace> Pulses => _pulses;

    public bool IsEmpty => _flashes.Count == 0 && _puffs.Count == 0 && _pulses.Count == 0;

    /// <param name="shipPosition">The center of the player's ship now, which a flash of its own shot follows.</param>
    /// <param name="targets">The fight's targets, for the muzzle of a target that fired.</param>
    public void Add(FiredShot shot, Vec2 shipPosition, IReadOnlyList<ITarget> targets)
    {
        // A mine is laid, not fired: it shows as itself where it lies (MineArt), with no flash at a gun's tip.
        if (shot.Kind == WeaponKind.Mine)
        {
            return;
        }

        var direction = shot.Direction.ToGodot();
        var launch = shot.Kind == WeaponKind.Missile;
        var size = FlashSize * ShotWeight.Of(shot.Damage) * (launch ? LaunchShare : 1);
        var colors = shot.IsHostile ? ShotColors.Hostile : launch ? ShotColors.Missile : ShotColors.Player;
        var shooter = shot.Shooter is { } index && index < targets.Count ? targets[index].Position : shipPosition;
        var offset = (shot.Position - shooter).ToGodot() + (direction * MuzzleReach(shot.Shooter, targets));
        _flashes.Add(new MuzzleFlash(shot.Shooter, offset, direction, size, colors, 0, launch ? LaunchSeconds : FlashSeconds));
    }

    /// <summary>A pulse beam's pulse of the last step, to fade from the ship's muzzle.</summary>
    /// <param name="shipPosition">The center of the player's ship now, which the pulse's start follows.</param>
    public void AddPulse(BeamTrace pulse, Vec2 shipPosition)
    {
        _pulses.Add(new PulseTrace(pulse, (pulse.Ray.From - shipPosition).ToGodot(), 0));
    }

    /// <summary>The puffs the ship's and the targets' missiles leave in one fight step of the given length, from their tails back along their move.</summary>
    public void AddExhaust(IReadOnlyList<Missile> missiles, IReadOnlyList<HostileMissile> hostile, double stepSeconds)
    {
        foreach (var missile in missiles)
        {
            AddExhaust(missile.Position.ToGodot(), missile.Velocity.ToGodot(), missile.Weapon.Damage, stepSeconds);
        }

        foreach (var missile in hostile)
        {
            AddExhaust(missile.Position.ToGodot(), missile.Velocity.ToGodot(), missile.Launcher.Damage, stepSeconds);
        }
    }

    private void AddExhaust(Vector2 position, Vector2 velocity, double damage, double stepSeconds)
    {
        var weight = ShotWeight.Of(damage);
        var tail = MissileArt.Tail(position, velocity, weight);
        for (var puff = 0; puff < PuffsPerStep; puff++)
        {
            var back = velocity * (float)(stepSeconds * puff / PuffsPerStep);
            _puffs.Add(new FadingMark(tail - back, PuffSize * weight, 0, PuffSeconds));
        }
    }

    public void Advance(double delta)
    {
        _flashes = [.. _flashes.Select(flash => flash with { Age = flash.Age + delta }).Where(flash => flash.Progress < 1)];
        _puffs = [.. _puffs.Select(puff => puff with { Age = puff.Age + delta }).Where(puff => puff.Progress < 1)];
        _pulses = [.. _pulses.Select(pulse => pulse with { Age = pulse.Age + delta }).Where(pulse => pulse.Progress < 1)];
    }

    /// <summary>
    /// Pixels from where the shot left to the muzzle: from a slot's pod to the tip of its gun, from a target's center
    /// to the end of a practice turret's barrel or to an enemy's nose.
    /// </summary>
    private static float MuzzleReach(int? shooter, IReadOnlyList<ITarget> targets)
    {
        if (shooter is not { } index || index >= targets.Count)
        {
            return StylePainter.TurretReach;
        }

        var target = targets[index];
        var barrel = target is Drone { Placement.Gun: not null } ? StylePainter.GunReach : 0;
        return (float)target.Shape.Radius + barrel;
    }
}
