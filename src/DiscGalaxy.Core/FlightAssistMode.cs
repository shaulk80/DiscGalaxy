namespace DiscGalaxy.Core;

/// <summary>
/// How flight assist holds the ship, on top of the aether drag. Candidates for the owner to compare in M2
/// (F5 in the arena); the one kept is decided in the M2 playtest.
/// </summary>
public enum FlightAssistMode
{
    /// <summary>Only the drag: the ship slides on in its old direction after a turn, like a puck on ice.</summary>
    Drag,

    /// <summary>Sideways speed fades fast and forward speed is kept, like a boat with a keel: turns cost speed.</summary>
    SideGrip,

    /// <summary>The velocity swings toward the nose and keeps its speed, like a car on a road.</summary>
    Steering,
}
