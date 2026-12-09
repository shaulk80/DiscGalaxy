using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The flash of a shot at the muzzle that fired it, drawn for a few frames (<see cref="ShotEffects"/>). It stays at
/// the muzzle while the shooter moves: its place is the shooter's center now plus <see cref="Offset"/>.
/// </summary>
/// <param name="Shooter">Index of the target that fired, in the fight's targets; null for the player's ship.</param>
/// <param name="Offset">From the shooter's center to its muzzle, in pixels.</param>
/// <param name="Direction">Unit vector the shot left along.</param>
/// <param name="Size">Pixels the flash reaches forward at its start.</param>
/// <param name="Age">Seconds since the shot.</param>
/// <param name="Duration">Seconds it is drawn.</param>
public sealed record MuzzleFlash(int? Shooter, Vector2 Offset, Vector2 Direction, float Size, ShotColors Colors, double Age, double Duration)
{
    /// <summary>0 at the shot, 1 when it is gone.</summary>
    public float Progress => (float)(Age / Duration);
}
