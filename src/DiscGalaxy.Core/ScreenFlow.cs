namespace DiscGalaxy.Core;

/// <summary>
/// Rules of the game shell: which actions each screen offers and where each one leads.
/// Main menu, loadout, arena, result, then back to the loadout for the next fight; the About and Settings screens hang off the main menu.
/// </summary>
public static class ScreenFlow
{
    private static readonly Dictionary<Screen, IReadOnlyList<FlowAction>> ActionsByScreen = new()
    {
        [Screen.MainMenu] = [FlowAction.Start, FlowAction.Settings, FlowAction.About, FlowAction.Quit],
        [Screen.About] = [FlowAction.Back],
        [Screen.Settings] = [FlowAction.Back],
        [Screen.Loadout] = [FlowAction.Launch, FlowAction.Back],
        [Screen.Arena] = [FlowAction.FightWon, FlowAction.FightLost, FlowAction.FightFled, FlowAction.FightGivenUp],
        [Screen.Result] = [FlowAction.Refit, FlowAction.ToMainMenu],
        [Screen.Exit] = [],
    };

    /// <summary>The actions the given screen offers, in the order they are shown.</summary>
    public static IReadOnlyList<FlowAction> ActionsFor(Screen screen)
    {
        return ActionsByScreen.TryGetValue(screen, out var actions) ? actions : [];
    }

    /// <summary>Applies an action to the state, or explains why the current screen does not offer it.</summary>
    public static Result<FlowState> Apply(FlowState state, FlowAction action)
    {
        if (!ActionsFor(state.Screen).Contains(action))
        {
            return Result<FlowState>.Fail($"The {state.Screen} screen does not offer the {action} action.");
        }

        var outcome = OutcomeOf(action) ?? state.LastOutcome;
        return Result<FlowState>.Ok(new FlowState(TargetOf(action), outcome));
    }

    private static Screen TargetOf(FlowAction action)
    {
        return action switch
        {
            FlowAction.Start => Screen.Loadout,
            FlowAction.About => Screen.About,
            FlowAction.Settings => Screen.Settings,
            FlowAction.Refit => Screen.Loadout,
            FlowAction.Launch => Screen.Arena,
            FlowAction.FightWon => Screen.Result,
            FlowAction.FightLost => Screen.Result,
            FlowAction.FightFled => Screen.Result,
            FlowAction.FightGivenUp => Screen.Result,
            FlowAction.Quit => Screen.Exit,
            _ => Screen.MainMenu,
        };
    }

    private static FightOutcome? OutcomeOf(FlowAction action)
    {
        return action switch
        {
            FlowAction.FightWon => FightOutcome.Won,
            FlowAction.FightLost => FightOutcome.Lost,
            FlowAction.FightFled => FightOutcome.Fled,
            FlowAction.FightGivenUp => FightOutcome.GaveUp,
            _ => null,
        };
    }
}
