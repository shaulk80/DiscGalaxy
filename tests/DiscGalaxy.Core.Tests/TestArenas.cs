using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Arenas for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestArenas
{
    /// <summary>Drones as heavy as the ship, settling back onto their lane at rate 2.</summary>
    public static readonly DroneKnockParameters EvenKnock = new(Mass: 1, Recovery: 2);

    /// <summary>So large and empty that no test ship reaches anything: flight tests are not disturbed.</summary>
    public static readonly ArenaLayout Open = new("open", "Open", Radius: 1_000_000, Bounce: 0.5, Asteroids: [], Drones: [], DroneKnock: EvenKnock);

    /// <summary>The arena's practice drones at their start, as a fight's targets.</summary>
    public static IReadOnlyList<ITarget> Targets(ArenaLayout arena)
    {
        return [.. arena.Drones.Select(placement => (ITarget)Drone.Start(placement))];
    }

    /// <summary>Wall at 1000 px, half the speed into a surface bounces back, one asteroid of radius 50 at (300, 0).</summary>
    public static readonly ArenaLayout OneAsteroid = new("one-asteroid", "One asteroid", Radius: 1000, Bounce: 0.5, Asteroids: [new Asteroid(300, 0, 50)], Drones: [], DroneKnock: EvenKnock);
}
