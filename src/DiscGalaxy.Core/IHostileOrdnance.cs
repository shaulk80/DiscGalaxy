namespace DiscGalaxy.Core;

/// <summary>
/// What a target has fired or laid that the ship's weapons can shoot: a missile (<see cref="HostileMissile"/>) or a mine
/// (<see cref="HostileMine"/>). To the ship's rounds, beams, blasts and mines it is one more target, a small circle with
/// a few hull points (<see cref="MissileScreen"/>). It is not among the fight's targets: no missile locks on it and the
/// fight is won without it. What only those do (moving itself, firing, bumping the ship) it answers with nothing.
/// </summary>
public interface IHostileOrdnance : ITarget
{
    double? ITarget.Mass => null;

    double ITarget.WindUpFraction => 0;

    double? ITarget.ShotDamage => null;

    double ITarget.Condition => Math.Max(0, Hull) / FullHull;

    TargetContact? ITarget.Meets(Segment path)
    {
        return path.EntersAt(Shape) is { } fraction ? new TargetContact(fraction, false) : null;
    }

    Vec2 ITarget.NearestPoint(Vec2 point)
    {
        return Shape.NearestPoint(point);
    }

    bool ITarget.Guards(Vec2 point)
    {
        return false;
    }

    HullContact? ITarget.Contact(ShipState ship, Polygon hull)
    {
        return null;
    }

    ITarget ITarget.Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this;
    }

    ITarget ITarget.Moved(Surroundings around, double deltaSeconds)
    {
        return this;
    }

    TargetShot ITarget.Aimed(ShipState ship, double deltaSeconds)
    {
        return new TargetShot(this, null);
    }
}
