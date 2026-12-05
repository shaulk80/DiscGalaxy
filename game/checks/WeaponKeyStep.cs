using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>One step of the gunnery check's key test: press a key (with Alt or not), then expect this set of active slots as a bit mask.</summary>
public sealed record WeaponKeyStep(Key Key, bool Alt, int ExpectedMask);
