using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// One step of the flight check: in a fresh arena, select the <paramref name="Assist"/> variant with F5,
/// hold <paramref name="Warmup"/> keys (to get the ship moving), put the ship at <paramref name="Start"/> if
/// given, then hold <paramref name="Keys"/> for
/// <paramref name="Frames"/> physics frames, and test the ship (motion, energy, afterburner) before and after
/// that second hold.
/// </summary>
/// <param name="Name">What the keys should do, as printed in the check's log.</param>
/// <param name="Assist">The flight assist variant to fly with, or null for the one ship.json starts with.</param>
/// <param name="Warmup">Keys held first; empty to start the second hold at rest.</param>
/// <param name="Keys">Keys whose effect is checked.</param>
/// <param name="Frames">How long the checked keys are held.</param>
/// <param name="Passes">Takes the ship before and after the second hold.</param>
/// <param name="Start">Where to put the ship after the warmup, or null to leave it where the warmup took it.</param>
public sealed record FlightScenario(
    string Name,
    FlightAssistMode? Assist,
    Key[] Warmup,
    Key[] Keys,
    int Frames,
    Func<Ship, Ship, bool> Passes,
    ShipState? Start = null);
