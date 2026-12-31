namespace DiscGalaxy.Core;

/// <summary>What gravity does to a ship at a point of the arena (<see cref="ArenaLayout.PullAt"/>); the default is an arena without any.</summary>
/// <param name="Acceleration">Speed gained per second, toward the body that pulls.</param>
/// <param name="FallDrag">See <see cref="GravityParameters.FallDrag"/>.</param>
/// <param name="BoostFade">See <see cref="GravityParameters.BoostFade"/>.</param>
public readonly record struct Pull(Vec2 Acceleration, double FallDrag, double BoostFade)
{
    /// <summary>The pull on an enemy that feels only a share of it (<see cref="EnemyKind.GravityShare"/>).</summary>
    public Pull Shared(double share)
    {
        return this with { Acceleration = Acceleration * share };
    }
}
