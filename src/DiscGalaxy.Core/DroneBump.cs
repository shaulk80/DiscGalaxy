namespace DiscGalaxy.Core;

/// <summary>The ship and the drones after they bumped into each other (<see cref="DroneCollisions.Bump"/>).</summary>
public sealed record DroneBump(ShipState Ship, IReadOnlyList<Drone> Drones);
