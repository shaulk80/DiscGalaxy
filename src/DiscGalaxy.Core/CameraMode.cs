namespace DiscGalaxy.Core;

/// <summary>
/// How the arena camera follows the ship (decision 0003). Both keep north up: the world is fixed and the ship
/// turns on screen. With lead the view also shifts toward the mouse; that is the default, plain north-up is
/// kept for a later settings screen (issue #12).
/// </summary>
public enum CameraMode
{
    NorthUp,
    NorthUpLead,
}
