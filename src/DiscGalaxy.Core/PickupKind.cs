namespace DiscGalaxy.Core;

/// <summary>What a pickup gives the ship when it is taken (<see cref="PickupField"/>).</summary>
public enum PickupKind
{
    /// <summary>Energy into the shared bar.</summary>
    Energy,

    /// <summary>Hull points back, up to the whole hull.</summary>
    Repair,
}
