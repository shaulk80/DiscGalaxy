namespace DiscGalaxy.Core;

/// <summary>One burn mark on a damaged hull (<see cref="ScorchLayout"/>), in the hull's own frame, nose along +X.</summary>
/// <param name="Center">Where it sits; at least <see cref="Radius"/> inside the outline.</param>
/// <param name="Radius">How far it reaches from its center.</param>
/// <param name="ShowsBelow">It shows while the hull left (0 to 1) is below this share.</param>
public sealed record ScorchMark(Vec2 Center, double Radius, double ShowsBelow);
