namespace DiscGalaxy.Core;

/// <summary>The current screen and the outcome of the last fight, if a fight has ended this session.</summary>
public readonly record struct FlowState(Screen Screen, FightOutcome? LastOutcome)
{
    public static FlowState Initial { get; } = new(Screen.MainMenu, null);
}
