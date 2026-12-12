using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The <see cref="TestEnemies.Gunship"/> at the origin (box to x = 40, mass 4) against the
/// <see cref="TestEnemies.Raider"/> (diamond of reach 10, no mass of its own, so the arena's drone mass 1) whose tail
/// corner reaches 5 px into the gunship's nose, in an arena with bounce 0.5.
/// </summary>
public class EnemyCollisionsTests
{
    private static readonly Enemy Raider = TestEnemies.RaiderAt(new Vec2(45, 0), 0, new Vec2(-100, 0));

    private static IReadOnlyList<ITarget> Bump(params ITarget[] targets)
    {
        return EnemyCollisions.Bump(targets, TestArenas.OneAsteroid);
    }

    /// <summary>
    /// The 5 px overlap is shared 1 to 4 by mass, and the closing speed of 100 px/s bounces back as 50: of the 150 px/s
    /// change, the gunship takes 30 and the raider 120.
    /// </summary>
    [Fact]
    public void Two_overlapping_enemies_share_the_push_and_the_bounce_by_mass()
    {
        var bumped = Bump(TestEnemies.GunshipAtOrigin(), Raider);

        var gunship = (Enemy)bumped[0];
        var raider = (Enemy)bumped[1];
        Assert.Equal(-1, gunship.Position.X, 9);
        Assert.Equal(49, raider.Position.X, 9);
        Assert.Equal(-30, gunship.Velocity.X, 9);
        Assert.Equal(20, raider.Velocity.X, 9);
    }

    /// <summary>A broken enemy is gone, a drone takes no part, and enemies that do not touch stay as they are.</summary>
    [Theory]
    [InlineData("broken")]
    [InlineData("drone")]
    [InlineData("apart")]
    public void Only_unbroken_enemies_that_overlap_are_pushed(string other)
    {
        ITarget second = other switch
        {
            "broken" => Raider with { Hull = 0 },
            "drone" => Drone.Start(new DronePlacement(45, 0, 10, 20)),
            _ => Raider with { Motion = Raider.Motion with { Position = new Vec2(60, 0) } },
        };

        var bumped = Bump(TestEnemies.GunshipAtOrigin(), second);

        Assert.Equal<ITarget>([TestEnemies.GunshipAtOrigin(), second], bumped);
    }
}
