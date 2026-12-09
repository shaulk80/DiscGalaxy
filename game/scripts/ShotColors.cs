using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The colors of one kind of shot: tracers, muzzle flashes and exhaust. Values above 1 are brighter than white and
/// bloom with the 2D glow (<see cref="GlowEnvironment"/>).
/// </summary>
/// <param name="Glow">The colored halo around the shot.</param>
/// <param name="Core">The white-hot center, tinted toward the glow.</param>
public sealed record ShotColors(Color Glow, Color Core)
{
    /// <summary>The player's rounds: warm gold.</summary>
    public static readonly ShotColors Player = new(new Color(1f, 0.72f, 0.22f), new Color(2.6f, 2.1f, 1.3f));

    /// <summary>The targets' rounds, which hurt the player: red, like a gun's warning glow.</summary>
    public static readonly ShotColors Hostile = new(new Color(1f, 0.16f, 0.14f), new Color(2.8f, 0.85f, 0.7f));

    /// <summary>The blast missile: magenta, like its lock marks.</summary>
    public static readonly ShotColors Missile = new(new Color(1f, 0.4f, 0.85f), new Color(2.6f, 1.5f, 2.3f));
}
