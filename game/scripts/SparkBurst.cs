using Godot;

namespace DiscGalaxy.Game;

/// <summary>A spray of sparks where a round or a blast met a hull, an asteroid or the wall. Only drawing.</summary>
/// <param name="Mark">Where it struck, how far the sparks fly (from the hit's damage) and its age.</param>
/// <param name="Normal">Unit vector off the surface the sparks fly around; zero sprays them all around.</param>
/// <param name="Seed">Picks the sparks' paths (<see cref="SeedNoise"/>).</param>
public sealed record SparkBurst(FadingMark Mark, Vector2 Normal, ulong Seed);
