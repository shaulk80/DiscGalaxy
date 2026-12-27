namespace DiscGalaxy.Core;

/// <summary>
/// How the arena camera follows the ship (decision 0003). Both keep north up: the world is fixed and the ship
/// turns on screen. With lead the view also shifts toward the mouse; that is the default, plain north-up is
/// an option on the Settings screen (<see cref="PlayerSettings.CameraLead"/>, decision 0065).
/// </summary>
public enum CameraMode
{
    NorthUp,
    NorthUpLead,
}
