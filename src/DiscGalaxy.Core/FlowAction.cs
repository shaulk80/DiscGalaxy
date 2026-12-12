namespace DiscGalaxy.Core;

/// <summary>
/// What the player asks the shell to do. The Fight actions end a fight, one for each <see cref="FightOutcome"/>.
/// </summary>
public enum FlowAction
{
    Start,
    About,
    Settings,
    Quit,
    Launch,
    Back,
    FightWon,
    FightLost,
    FightFled,
    FightGivenUp,
    Refit,
    ToMainMenu,
}
