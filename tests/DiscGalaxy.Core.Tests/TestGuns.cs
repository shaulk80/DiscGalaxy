using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Turret guns for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestGuns
{
    /// <summary>Range 300, wind-up 1 s, cooldown 2 s, 10 damage, rounds at 500 px/s (they live 0.6 s).</summary>
    public static readonly GunParameters Gun = new(Range: 300, WindUp: 1, Cooldown: 2, Damage: 10, RoundSpeed: 500);
}
