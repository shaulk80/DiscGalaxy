namespace DiscGalaxy.Core;

/// <summary>Which ships show a hull bar in the fight, as the player sets it on the Settings screen (decision 0065).</summary>
public enum HullBarChoice
{
    All,

    /// <summary>The targets only, the practice drones included.</summary>
    Enemies,

    /// <summary>The player's ship only.</summary>
    Player,

    None,
}
