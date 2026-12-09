namespace DiscGalaxy.Core;

/// <summary>A sound to play for something a fight step did (<see cref="FightSounds.Of"/>).</summary>
/// <param name="Sound">The id of the sound in game/data/sounds.json (<see cref="SoundParameters.Id"/>).</param>
/// <param name="Position">Where it happened in the arena.</param>
public readonly record struct SoundCue(string Sound, Vec2 Position);
