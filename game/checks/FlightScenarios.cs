using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// What each flight key must do, independent of the tuning values in hulls.json: only directions, "faster or
/// slower" and "more or less energy" are checked, never amounts. The ship flies with the flight assist mode of
/// hulls.json; only the turn scenario depends on it, and for side grip or steering it needs a grip or a steering
/// rate above zero.
/// </summary>
public static class FlightScenarios
{
    private const int HoldFrames = 30;

    /// <summary>A short turn (well under 90 degrees at any sane turn rate), so the nose still points ahead.</summary>
    private const int ShortTurnFrames = 12;

    /// <summary>Physics frames after the last tap before the ship is checked, well inside a dash burst.</summary>
    private const int AfterTapFrames = 1;

    /// <summary>Below this speed (px/s) the ship counts as standing still.</summary>
    private const double AtRestSpeed = 1;

    /// <summary>The velocity must point within about 8 degrees of the expected direction.</summary>
    private const double SameDirection = 0.99;

    private static readonly Key[] None = [];

    /// <param name="assist">The flight assist mode the ship data sets.</param>
    public static FlightScenario[] For(FlightAssistMode assist) =>
    [
        Hold("W thrusts forward", None, [Key.W], (_, after) => MovesAlong(after, Forward(after))),
        Hold("D turns clockwise", None, [Key.D], (_, after) => after.Motion.Heading > 0),
        Hold("A turns counter-clockwise", None, [Key.A], (_, after) => after.Motion.Heading < 0),
        Hold("E strafes to the right without turning", None, [Key.E], (_, after) => MovesAlong(after, Right(after)) && after.Motion.Heading == 0),
        Hold("Q strafes to the left without turning", None, [Key.Q], (_, after) => MovesAlong(after, Right(after) * -1) && after.Motion.Heading == 0),
        Hold("S at rest does not fly backwards", None, [Key.S], (_, after) => after.Motion.Velocity.Length < AtRestSpeed),
        Hold("Flight assist slows a coasting ship", [Key.W], None, (before, after) => IsMoving(before) && Slower(before, after)),
        Hold("Ctrl drift keeps the momentum", [Key.W], [Key.Ctrl], (before, after) => IsMoving(before) && SameSpeed(before, after)),
        Hold("S brakes, also while drifting", [Key.W], [Key.S, Key.Ctrl], (before, after) => IsMoving(before) && Slower(before, after)),
        Hold("Shift burns forward and draws energy", None, [Key.Shift], BurnsForwardOnEnergy),
        Hold("Energy recharges once Shift is released", [Key.Shift], None, (before, after) => !after.Afterburner.On && Gained(before, after)),
        TurnWhileCoasting(assist),
        Tap("Double-tap E dashes right and pays from the bar", Key.E, 2, (before, after) => Dashes(before, after, Right(after))),
        Tap("Double-tap Q dashes left and pays from the bar", Key.Q, 2, (before, after) => Dashes(before, after, Right(after) * -1)),
        Tap("Double-tap W dashes forward and pays from the bar", Key.W, 2, (before, after) => Dashes(before, after, Forward(after))),
        Tap("A single tap of E only strafes", Key.E, 1, (before, after) => !after.Dash.Active && after.Dash.Cooldown == 0 && !Spent(before, after)),
    ];

    /// <summary>Taps the key from rest, then checks the ship right after the last tap.</summary>
    private static FlightScenario Tap(string name, Key key, int taps, Func<Ship, Ship, bool> passes)
    {
        return new FlightScenario(name, None, [key], AfterTapFrames, passes, Taps: taps);
    }

    /// <summary>
    /// A dash started: its cooldown runs, the ship flies that way, and the bar paid. The cooldown is checked
    /// rather than the burst, since the burst may be tuned shorter than the taps take.
    /// </summary>
    /// <param name="direction">Unit vector in world directions the dash should throw the ship.</param>
    private static bool Dashes(Ship before, Ship after, Vec2 direction)
    {
        return after.Dash.Cooldown > 0 && MovesAlong(after, direction) && Spent(before, after);
    }

    private static bool Spent(Ship before, Ship after)
    {
        return after.Energy.Amount < before.Energy.Amount;
    }

    private static FlightScenario Hold(string name, Key[] warmup, Key[] keys, Func<Ship, Ship, bool> passes)
    {
        return new FlightScenario(name, warmup, keys, HoldFrames, passes);
    }

    /// <summary>Drag only keeps the flight direction in a turn; side grip and steering bend it toward the nose.</summary>
    private static FlightScenario TurnWhileCoasting(FlightAssistMode assist)
    {
        var keeps = assist == FlightAssistMode.Drag;
        var name = keeps
            ? $"Flight assist {assist}: turning while coasting keeps the flight direction"
            : $"Flight assist {assist}: turning while coasting bends the flight toward the nose";
        Func<Ship, Ship, bool> passes = keeps ? KeepsDirection : BendsTowardNose;
        return new FlightScenario(name, [Key.W], [Key.D], ShortTurnFrames, (before, after) => IsMoving(before) && passes(before, after));
    }

    private static bool BurnsForwardOnEnergy(Ship before, Ship after)
    {
        return after.Afterburner.On && MovesAlong(after, Forward(after)) && after.Energy.Amount < before.Energy.Amount;
    }

    private static Vec2 Forward(Ship ship)
    {
        return Vec2.FromAngle(ship.Motion.Heading);
    }

    private static Vec2 Right(Ship ship)
    {
        return Vec2.FromAngle(ship.Motion.Heading + (Math.PI / 2));
    }

    private static bool IsMoving(Ship ship)
    {
        return ship.Motion.Velocity.Length >= AtRestSpeed;
    }

    private static bool MovesAlong(Ship ship, Vec2 direction)
    {
        var velocity = ship.Motion.Velocity;
        return IsMoving(ship) && velocity.Dot(direction) >= SameDirection * velocity.Length;
    }

    private static bool Slower(Ship before, Ship after)
    {
        return after.Motion.Velocity.Length < before.Motion.Velocity.Length - AtRestSpeed;
    }

    private static bool SameSpeed(Ship before, Ship after)
    {
        return Math.Abs(after.Motion.Velocity.Length - before.Motion.Velocity.Length) < AtRestSpeed;
    }

    private static bool Gained(Ship before, Ship after)
    {
        return after.Energy.Amount > before.Energy.Amount;
    }

    private static bool KeepsDirection(Ship before, Ship after)
    {
        return Math.Abs(after.Motion.Velocity.Angle - before.Motion.Velocity.Angle) < 0.001;
    }

    /// <summary>The flight direction is closer to where the nose points after the turn than it was before.</summary>
    private static bool BendsTowardNose(Ship before, Ship after)
    {
        var nose = Forward(after);
        var alignedBefore = before.Motion.Velocity.Dot(nose) / before.Motion.Velocity.Length;
        var alignedAfter = after.Motion.Velocity.Dot(nose) / after.Motion.Velocity.Length;
        return alignedAfter > alignedBefore + 0.01;
    }
}
