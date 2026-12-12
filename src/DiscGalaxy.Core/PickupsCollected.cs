namespace DiscGalaxy.Core;

/// <summary>The ship and the pickups after one step of <see cref="PickupField.Collect"/>, and the pickups it took.</summary>
public sealed record PickupsCollected(Ship Ship, IReadOnlyList<Pickup> Pickups, IReadOnlyList<PickupTaken> Taken);
