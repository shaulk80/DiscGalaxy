using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>Placeholder texts of the shell screens. Real wording and layout come with the features behind them.</summary>
public static class ScreenTexts
{
    public const string ArenaHint =
        "Empty arena. Fly: W thrust, A and D turn.\n" +
        "End the fight (placeholder keys): F7 win, F8 lose, Esc leave through the exit portal.";

    public static MenuContent MenuFor(FlowState state)
    {
        var actions = ScreenFlow.ActionsFor(state.Screen);
        return state.Screen switch
        {
            Screen.MainMenu => new MenuContent(
                "DiscGalaxy",
                "Combat sandbox. All screens are placeholders.",
                actions,
                null),
            Screen.Loadout => new MenuContent(
                "Loadout",
                "Fill the two weapon slots and preview the enemies.\nPlaceholder: weapons come in M3, enemies in M4.",
                actions,
                FlowAction.Back),
            _ => new MenuContent(
                ResultTitle(state.LastOutcome),
                "Placeholder: the fight summary and what hurt you come in M5.",
                actions,
                FlowAction.ToMainMenu),
        };
    }

    public static string ButtonLabel(FlowAction action)
    {
        return action switch
        {
            FlowAction.Start => "Start",
            FlowAction.Quit => "Quit",
            FlowAction.Launch => "Launch",
            FlowAction.Back => "Back",
            FlowAction.Refit => "Refit",
            FlowAction.ToMainMenu => "Main menu",
            _ => action.ToString(),
        };
    }

    private static string ResultTitle(FightOutcome? outcome)
    {
        return outcome switch
        {
            FightOutcome.Won => "Victory",
            FightOutcome.Lost => "Defeat",
            FightOutcome.Fled => "You left the fight",
            _ => "Fight over",
        };
    }
}
