using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A kill: a target or the player's ship bursting where it broke, over its wreck (<see cref="Wreck"/>), drifting on
/// with the wreck. Only drawing; the break itself is a Core rule.
/// </summary>
/// <param name="Mark">Where it broke, its hull's reach, which sizes the burst, and its age.</param>
/// <param name="Velocity">Pixels per second it moved when it broke.</param>
/// <param name="Seed">Picks the embers' paths, so each burst looks its own (<see cref="SeedNoise"/>).</param>
public sealed record Explosion(FadingMark Mark, Vector2 Velocity, ulong Seed)
{
    /// <summary>The burst over a wreck, where and as large as it broke.</summary>
    public static Explosion Over(Wreck wreck, double duration)
    {
        return new Explosion(wreck.Mark with { Age = 0, Duration = duration }, wreck.Velocity, SeedNoise.At(wreck.Mark.Position));
    }
}
