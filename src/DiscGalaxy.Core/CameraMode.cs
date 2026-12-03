namespace DiscGalaxy.Core;

/// <summary>
/// Camera candidates for decision 0003. North-up keeps the world fixed and the ship turns on screen;
/// with lead the view also shifts toward the mouse; ship-up rotates the world so the ship always points up.
/// </summary>
public enum CameraMode
{
    NorthUp,
    NorthUpLead,
    ShipUp,
}
