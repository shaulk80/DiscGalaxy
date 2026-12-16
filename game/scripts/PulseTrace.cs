using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A pulse beam's pulse, which hits in one step, drawn fading for a moment after it (<see cref="ShotEffects"/>, decision
/// 0037). Its start stays at the muzzle while the ship moves: the ship's center now plus <see cref="Offset"/>; its end
/// stays where the pulse stopped.
/// </summary>
/// <param name="Trace">The pulse as it burned in its step.</param>
/// <param name="Offset">From the ship's center to the pulse's start when it fired, in pixels.</param>
/// <param name="Age">Seconds since the pulse.</param>
public sealed record PulseTrace(BeamTrace Trace, Vector2 Offset, double Age)
{
    /// <summary>Seconds a pulse is drawn.</summary>
    public const double Seconds = 0.2;

    /// <summary>0 at the pulse, 1 when it is gone.</summary>
    public float Progress => (float)(Age / Seconds);
}
