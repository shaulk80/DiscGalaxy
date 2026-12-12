namespace DiscGalaxy.Core;

/// <summary>The portal after one step of <see cref="PortalGate.Step"/>, and what the step started or ended at it, for the sounds.</summary>
public sealed record PortalStep(Portal Portal, IReadOnlyList<FightCue> Cues);
