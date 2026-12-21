using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The colors of one kind of shot: tracers, muzzle flashes and exhaust. Values above 1 are brighter than white and
/// bloom with the 2D glow (<see cref="GlowEnvironment"/>). The values are in game/data/art/colors.json (<see cref="ArtStore"/>).
/// </summary>
/// <param name="Glow">The colored halo around the shot.</param>
/// <param name="Core">The white-hot center, tinted toward the glow.</param>
public sealed record ShotColors(Color Glow, Color Core)
{
    /// <summary>The player's rounds: warm gold.</summary>
    public static ShotColors Player => ArtStore.Current.PlayerShot;

    /// <summary>The targets' rounds, which hurt the player: red, like a gun's warning glow.</summary>
    public static ShotColors Hostile => ArtStore.Current.HostileShot;

    /// <summary>The blast missile: magenta, like its lock marks.</summary>
    public static ShotColors Missile => ArtStore.Current.MissileShot;
}
