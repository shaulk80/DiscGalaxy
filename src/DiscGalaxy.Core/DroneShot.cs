namespace DiscGalaxy.Core;

/// <summary>A drone after one step of its gun (<see cref="Drone.Aimed"/>) and the round it fired in it, if any.</summary>
public readonly record struct DroneShot(Drone Drone, Round? Round);
