namespace DiscGalaxy.Core;

/// <summary>
/// What the player asks the shell to do. The three Fight actions end a fight; until combat exists (M3 to M5)
/// the arena offers them as placeholder keys.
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
    Refit,
    ToMainMenu,
}
