namespace DiscGalaxy.Core;

/// <summary>
/// A practice drone during a fight: where it is now, the hull points it has left, and how far a bump from the
/// ship has knocked it off its lane (<see cref="Offset"/>, moving at <see cref="Drift"/>).
/// </summary>
public readonly record struct Drone(DronePlacement Placement, Vec2 Position, double Hull, Vec2 Offset, Vec2 Drift)
{
    public static Drone Start(DronePlacement placement)
    {
        return new Drone(placement, placement.Start, placement.Hull, Vec2.Zero, Vec2.Zero);
    }

    public bool IsBroken => Hull <= 0;

    /// <summary>Hull left, 0 to 1.</summary>
    public double Condition => Math.Max(0, Hull) / Placement.Hull;

    public Circle Shape => new(Position, Placement.Radius);

    /// <summary>The drone where its patrol puts it at that time of the fight, plus its knock offset.</summary>
    public Drone At(double seconds)
    {
        return this with { Position = Placement.PositionAt(seconds) + Offset };
    }

    /// <summary>Its velocity at that time: along the lane, plus the drift of a knock.</summary>
    public Vec2 VelocityAt(double seconds)
    {
        return Placement.VelocityAt(seconds) + Drift;
    }

    /// <summary>
    /// One step of settling back onto the lane: a critically damped spring pulls the offset to zero, so the drone
    /// slows, turns back and stops on its lane without swinging past it.
    /// </summary>
    public Drone Recovered(double recovery, double deltaSeconds)
    {
        var pull = (Offset * -(recovery * recovery)) - (Drift * (2 * recovery));
        var drift = Drift + (pull * deltaSeconds);
        return this with { Offset = Offset + (drift * deltaSeconds), Drift = drift };
    }

    /// <summary>Moved by the shift, off its lane, with the velocity change added to its drift.</summary>
    public Drone Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this with { Position = Position + shift, Offset = Offset + shift, Drift = Drift + velocityChange };
    }

    public Drone Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }
}
