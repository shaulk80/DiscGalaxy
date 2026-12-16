using Godot;

namespace DiscGalaxy.Game;

/// <summary>Where a wide beam's band changes along its length (<see cref="WideBeamArt"/>).</summary>
/// <param name="Beam">The beam being drawn.</param>
/// <param name="Open">The end of the throat, where the band has opened to its full width.</param>
/// <param name="Fade">Where it starts to fade out at the end of its range; its end when cover stopped it.</param>
public readonly record struct WideBeamBand(BeamView Beam, Vector2 Open, Vector2 Fade);
