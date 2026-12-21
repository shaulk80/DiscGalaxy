namespace DiscGalaxy.Core;

/// <summary>What kind of target a line of a fight's roster counts (<see cref="RosterLine"/>).</summary>
public enum RosterShip
{
    /// <summary>A practice drone without a gun.</summary>
    Drone,

    /// <summary>A practice turret, a drone with a gun.</summary>
    Turret,

    /// <summary>An enemy of game/data/enemies; the line names its kind.</summary>
    Enemy,
}
