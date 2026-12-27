using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Reads the flight keys of the brief: W thrust, S brake, A and D turn, Q and E strafe (a double tap dashes, which
/// Core spots from the strafe axis, <see cref="Dash"/>), Ctrl drift (held, or a press when it is a toggle, <see cref="DriftKey"/>),
/// Shift (hold) afterburner, the right mouse button (hold) for the shield, and F for the hull's signature system
/// (Core starts it on the press, <see cref="Signature"/>). Physical keys, so the layout stays in place on any keyboard language.
/// </summary>
public static class ShipControls
{
    public static ShipInput Read()
    {
        return new ShipInput(
            Thrust: Held(Key.W),
            Brake: Held(Key.S),
            Turn: Axis(Key.A, Key.D),
            Strafe: Axis(Key.Q, Key.E),
            Drift: Input.IsPhysicalKeyPressed(Key.Ctrl),
            Afterburner: Input.IsPhysicalKeyPressed(Key.Shift),
            Shield: Input.IsMouseButtonPressed(MouseButton.Right),
            Signature: Input.IsPhysicalKeyPressed(Key.F));
    }

    private static double Held(Key key)
    {
        return Input.IsPhysicalKeyPressed(key) ? 1 : 0;
    }

    private static double Axis(Key negative, Key positive)
    {
        return Held(positive) - Held(negative);
    }
}
