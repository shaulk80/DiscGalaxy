using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// What each flight key must do, independent of the tuning values in ship.json: only directions and
/// "faster or slower" are checked, never amounts. The scenarios without a variant hold in all of them; the turn
/// scenarios select theirs with F5 and need a grip and a steering rate above zero.
/// </summary>
public static class FlightScenarios
{
    private const int HoldFrames = 30;

    /// <summary>A short turn (well under 90 degrees at any sane turn rate), so the nose still points ahead.</summary>
    private const int ShortTurnFrames = 12;

    /// <summary>Below this speed (px/s) the ship counts as standing still.</summary>
    private const double AtRestSpeed = 1;

    /// <summary>The velocity must point within about 8 degrees of the expected direction.</summary>
    private const double SameDirection = 0.99;

    private static readonly Key[] None = [];

    public static FlightScenario[] All =>
    [
        Hold("W thrusts forward", None, [Key.W], (_, after) => MovesAlong(after, Forward(after))),
        Hold("D turns clockwise", None, [Key.D], (_, after) => after.Heading > 0),
        Hold("A turns counter-clockwise", None, [Key.A], (_, after) => after.Heading < 0),
        Hold("E strafes to the right without turning", None, [Key.E], (_, after) => MovesAlong(after, Right(after)) && after.Heading == 0),
        Hold("Q strafes to the left without turning", None, [Key.Q], (_, after) => MovesAlong(after, Right(after) * -1) && after.Heading == 0),
        Hold("S at rest does not fly backwards", None, [Key.S], (_, after) => after.Velocity.Length < AtRestSpeed),
        Hold("Flight assist slows a coasting ship", [Key.W], None, (before, after) => IsMoving(before) && Slower(before, after)),
        Hold("Ctrl drift keeps the momentum", [Key.W], [Key.Ctrl], (before, after) => IsMoving(before) && SameSpeed(before, after)),
        Hold("S brakes, also while drifting", [Key.W], [Key.S, Key.Ctrl], (before, after) => IsMoving(before) && Slower(before, after)),
        TurnWhileCoasting("A drag only: turning while coasting keeps the flight direction", FlightAssistMode.Drag, KeepsDirection),
        TurnWhileCoasting("B side grip: turning while coasting bends the flight toward the nose", FlightAssistMode.SideGrip, BendsTowardNose),
        TurnWhileCoasting("C steering: turning while coasting bends the flight toward the nose", FlightAssistMode.Steering, BendsTowardNose),
    ];

    private static FlightScenario Hold(string name, Key[] warmup, Key[] keys, Func<ShipState, ShipState, bool> passes)
    {
        return new FlightScenario(name, null, warmup, keys, HoldFrames, passes);
    }

    private static FlightScenario TurnWhileCoasting(string name, FlightAssistMode assist, Func<ShipState, ShipState, bool> passes)
    {
        return new FlightScenario(name, assist, [Key.W], [Key.D], ShortTurnFrames, (before, after) => IsMoving(before) && passes(before, after));
    }

    private static Vec2 Forward(ShipState state)
    {
        return Vec2.FromAngle(state.Heading);
    }

    private static Vec2 Right(ShipState state)
    {
        return Vec2.FromAngle(state.Heading + (Math.PI / 2));
    }

    private static bool IsMoving(ShipState state)
    {
        return state.Velocity.Length >= AtRestSpeed;
    }

    private static bool MovesAlong(ShipState state, Vec2 direction)
    {
        return IsMoving(state) && state.Velocity.Dot(direction) >= SameDirection * state.Velocity.Length;
    }

    private static bool Slower(ShipState before, ShipState after)
    {
        return after.Velocity.Length < before.Velocity.Length - AtRestSpeed;
    }

    private static bool SameSpeed(ShipState before, ShipState after)
    {
        return Math.Abs(after.Velocity.Length - before.Velocity.Length) < AtRestSpeed;
    }

    private static bool KeepsDirection(ShipState before, ShipState after)
    {
        return Math.Abs(after.Velocity.Angle - before.Velocity.Angle) < 0.001;
    }

    /// <summary>The flight direction is closer to where the nose points after the turn than it was before.</summary>
    private static bool BendsTowardNose(ShipState before, ShipState after)
    {
        var nose = Forward(after);
        var alignedBefore = before.Velocity.Dot(nose) / before.Velocity.Length;
        var alignedAfter = after.Velocity.Dot(nose) / after.Velocity.Length;
        return alignedAfter > alignedBefore + 0.01;
    }
}
