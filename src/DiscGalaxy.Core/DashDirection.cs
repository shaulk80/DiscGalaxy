namespace DiscGalaxy.Core;

/// <summary>Where a dash throws the ship, seen from its nose (decision 0010).</summary>
public enum DashDirection
{
    /// <summary>No dash runs or starts.</summary>
    None,

    /// <summary>To the left of the nose: a double tap of Q.</summary>
    Left,

    /// <summary>To the right of the nose: a double tap of E.</summary>
    Right,

    /// <summary>Along the nose: a double tap of W.</summary>
    Forward,
}
