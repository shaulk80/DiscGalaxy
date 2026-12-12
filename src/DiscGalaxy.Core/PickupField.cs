namespace DiscGalaxy.Core;

/// <summary>
/// The arena's pickups during a fight (<see cref="PickupRules"/>). All lie ready at the start. Each step the ones
/// away count down to their return, then the ship's hull takes every ready one it touches, as long as it gives
/// something: an energy pickup with the bar full, or a repair pickup with the hull whole, stays where it is for later.
/// A taken pickup is away for its kind's respawn time.
/// </summary>
public static class PickupField
{
    /// <summary>Every spot's pickup, ready; none without pickup data.</summary>
    public static IReadOnlyList<Pickup> Start(PickupRules? rules)
    {
        if (rules is null)
        {
            return [];
        }

        return [.. rules.Spots.Select(spot => new Pickup(spot.Kind, new Circle(spot.Center, rules.Radius), 0, rules.ValuesOf(spot.Kind).Respawn))];
    }

    /// <param name="ship">The ship where it is after its move in the step.</param>
    /// <param name="parameters">The ship's data: its hull outline and whole hull.</param>
    /// <param name="rules">What each kind gives; without them nothing is taken.</param>
    public static PickupsCollected Collect(Ship ship, ShipParameters parameters, IReadOnlyList<Pickup> pickups, PickupRules? rules, double deltaSeconds)
    {
        if (rules is null || pickups.Count == 0)
        {
            return new PickupsCollected(ship, pickups, []);
        }

        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var next = new List<Pickup>(pickups.Count);
        var taken = new List<PickupTaken>();
        for (var index = 0; index < pickups.Count; index++)
        {
            var pickup = pickups[index] with { Wait = Math.Max(0, pickups[index].Wait - deltaSeconds) };
            var gain = pickup.IsReady && Touches(hull, pickup.Shape) ? Gain(ship, parameters, pickup.Kind, rules.ValuesOf(pickup.Kind).Amount) : 0;
            if (gain > 0)
            {
                ship = Give(ship, pickup.Kind, gain);
                pickup = pickup with { Wait = pickup.Respawn };
                taken.Add(new PickupTaken(index, pickup.Kind, pickup.Shape.Center, gain));
            }

            next.Add(pickup);
        }

        return new PickupsCollected(ship, next, taken);
    }

    /// <summary>True when the circle's center is inside the hull or an edge of the hull reaches the circle.</summary>
    private static bool Touches(Polygon hull, Circle circle)
    {
        return hull.Contains(circle.Center) || (hull.NearestPoint(circle.Center) - circle.Center).Length <= circle.Radius;
    }

    /// <summary>What the pickup would give: its amount, at most the room left in the bar or the hull.</summary>
    private static double Gain(Ship ship, ShipParameters parameters, PickupKind kind, double amount)
    {
        var room = kind == PickupKind.Repair ? parameters.HullPoints - ship.Hull : ship.Energy.Capacity - ship.Energy.Amount;
        return Math.Clamp(room, 0, amount);
    }

    private static Ship Give(Ship ship, PickupKind kind, double gain)
    {
        return kind == PickupKind.Repair ? ship with { Hull = ship.Hull + gain } : ship with { Energy = ship.Energy.Recharge(gain) };
    }
}
