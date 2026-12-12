using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// One step of the shell flow check: press a key, then expect a screen (and, after a fight, its outcome; in the arena,
/// whether it asks to give the fight up).
/// </summary>
public sealed record ShellCheckStep(Key Key, Screen Expected, FightOutcome? Outcome = null, bool? AsksToGiveUp = null);
