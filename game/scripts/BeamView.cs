using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>A beam as a painter draws it (<see cref="StylePainter.DrawBeam"/>): a held beam's step, or a pulse fading after its step.</summary>
/// <param name="From">The muzzle.</param>
/// <param name="To">Where it stopped or its range ended.</param>
/// <param name="Stopped">True when something stopped it at <paramref name="To"/>, so it burns there.</param>
/// <param name="HalfWidth">Pixels from a wide beam's middle line to the edge of its strip; 0 for a ray.</param>
/// <param name="Burns">Where a wide beam touches the targets in its strip, each burning; empty for a ray.</param>
/// <param name="Pulse">True for a pulse: it flares thicker and thins as it fades.</param>
/// <param name="Strength">1 for a held beam and a fresh pulse, down to 0 as a pulse fades.</param>
public readonly record struct BeamView(Vector2 From, Vector2 To, bool Stopped, float HalfWidth, IReadOnlyList<Vector2> Burns, bool Pulse, float Strength);
