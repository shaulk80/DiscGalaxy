namespace DiscGalaxy.Game;

/// <summary>How a hull sprite flashes when it is hit (<see cref="HullSprite"/>).</summary>
public enum HullFlash
{
    None,

    /// <summary>A target's hull: white-hot, keeping the sprite's details.</summary>
    WhiteHot,

    /// <summary>
    /// The player's ship: red, so a hit on the hull stands out from the shield's blue ripple and from the white-hot
    /// targets (owner's hand test, 2026-12-09).
    /// </summary>
    Red,
}
