namespace DiscGalaxy.Core;

/// <summary>
/// Camera lead toward the mouse: the view shifts by a fraction of the mouse's distance from the screen center,
/// up to a limit, and eases toward that target so it does not jump.
/// </summary>
public static class CameraLead
{
    /// <summary>The offset the camera aims for, given where the mouse is relative to the screen center.</summary>
    public static Vec2 Target(Vec2 mouseFromCenter, double fraction, double maxLength)
    {
        var target = mouseFromCenter * Math.Max(0, fraction);
        var length = target.Length;
        if (length <= maxLength)
        {
            return target;
        }

        return target * (Math.Max(0, maxLength) / length);
    }

    /// <summary>
    /// Moves the current offset toward the target. Rate is per second: after 1/rate seconds about 63% of the
    /// gap is closed, independent of the frame rate.
    /// </summary>
    public static Vec2 Approach(Vec2 current, Vec2 target, double rate, double deltaSeconds)
    {
        var share = 1 - Math.Exp(-Math.Max(0, rate) * Math.Max(0, deltaSeconds));
        return current + ((target - current) * share);
    }
}
