namespace DiscGalaxy.Core;

/// <summary>
/// Where a weapon slot fires from and how it aims (issue #18, decision 0030): its gun pod on the hull and its mount
/// (<see cref="HullSlot"/>). A turret turns full circle and aims from its pod at the aim point, so two turrets
/// converge on it; a fixed mount fires along the nose. The default is a turret at the ship's center.
/// </summary>
/// <param name="Pod">The gun pod in ship coordinates (pixels from the center, nose along +X, +Y to the ship's right).</param>
public readonly record struct Hardpoint(Vec2 Pod, MountKind Mount)
{
    /// <summary>Where a shot from this slot leaves and where it flies, for a ship where it is now.</summary>
    /// <param name="aim">The aim point in the world.</param>
    public Muzzle Muzzle(ShipState ship, Vec2 aim)
    {
        var position = ship.Position + Pod.Rotated(ship.Heading);
        return new Muzzle(position, Direction(ship.Heading, position, aim), ship.Velocity);
    }

    /// <summary>A fixed mount's nose; a turret's unit vector from its pod to the aim, or the nose when the aim is on the pod.</summary>
    private Vec2 Direction(double heading, Vec2 position, Vec2 aim)
    {
        var nose = Vec2.FromAngle(heading);
        if (Mount == MountKind.Fixed)
        {
            return nose;
        }

        var offset = aim - position;
        var distance = offset.Length;
        return distance > 0 ? offset * (1 / distance) : nose;
    }
}
