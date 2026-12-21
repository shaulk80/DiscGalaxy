namespace DiscGalaxy.Core;

/// <summary>How a missile turns toward what it homes on, shared by the ship's (<see cref="Missile"/>) and the targets' (<see cref="HostileMissile"/>).</summary>
public static class Homing
{
    /// <summary>The heading after one step: turned toward the goal by at most the turn rate; the same when the missile is on it.</summary>
    /// <param name="turnRate">Radians per second.</param>
    public static double Turned(Vec2 position, double heading, Vec2 goal, double turnRate, double deltaSeconds)
    {
        var offset = goal - position;
        if (offset.Length == 0)
        {
            return heading;
        }

        var turn = Math.IEEERemainder(offset.Angle - heading, Math.Tau);
        var limit = turnRate * deltaSeconds;
        return Math.IEEERemainder(heading + Math.Clamp(turn, -limit, limit), Math.Tau);
    }
}
