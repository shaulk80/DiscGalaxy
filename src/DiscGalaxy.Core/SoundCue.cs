namespace DiscGalaxy.Core;

/// <summary>A sound to play, or a looping one to stop, for something a fight step did (<see cref="FightSounds.Of"/>).</summary>
/// <param name="Sound">The id of the sound in game/data/sounds.json (<see cref="SoundParameters.Id"/>).</param>
/// <param name="Position">Where it happened in the arena.</param>
/// <param name="Stops">True to stop the looping sound (<see cref="SoundParameters.Loop"/>) instead of playing it.</param>
public readonly record struct SoundCue(string Sound, Vec2 Position, bool Stops = false);
