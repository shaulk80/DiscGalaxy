namespace DiscGalaxy.Core;

/// <summary>A sound to play, or a looping one to stop, for something a fight step did (<see cref="FightSounds.Of"/>).</summary>
/// <param name="Sound">The id of the sound in game/data/sounds.json (<see cref="SoundParameters.Id"/>).</param>
/// <param name="Position">Where it happened in the arena.</param>
/// <param name="Stops">True to stop the sound instead of playing it: a loop (<see cref="SoundParameters.Loop"/>), or the portal charge when it breaks off.</param>
public readonly record struct SoundCue(string Sound, Vec2 Position, bool Stops = false);
