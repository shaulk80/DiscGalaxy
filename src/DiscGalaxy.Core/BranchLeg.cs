namespace DiscGalaxy.Core;

/// <summary>Where a thrown branch is on its way (<see cref="HostileBranch"/>).</summary>
public enum BranchLeg
{
    /// <summary>Flying straight out, ever slower.</summary>
    Out,

    /// <summary>Hanging at the end of its reach.</summary>
    Hang,

    /// <summary>Flying back to its thrower, ever faster.</summary>
    Back,
}
