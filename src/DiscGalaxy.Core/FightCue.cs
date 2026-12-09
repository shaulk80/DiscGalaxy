namespace DiscGalaxy.Core;

/// <summary>
/// Something a fight step started or ended (<see cref="FightStep.Cues"/>), for the game to sound: a beam's start and
/// stop, a target's wind-up and its burst. The rounds, missiles, strikes and hits of a step are in their own lists.
/// </summary>
/// <param name="Position">Where it happened: the ship for its beam, the target for a wind-up or a burst.</param>
/// <param name="Source">Index of the target in <see cref="Fight.Targets"/>; null for the player's ship.</param>
public readonly record struct FightCue(CueKind Kind, Vec2 Position, int? Source);
