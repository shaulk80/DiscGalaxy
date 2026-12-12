using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ScreenFlowTests
{
    [Theory]
    [InlineData(Screen.MainMenu, FlowAction.Start, Screen.Loadout)]
    [InlineData(Screen.MainMenu, FlowAction.Quit, Screen.Exit)]
    [InlineData(Screen.MainMenu, FlowAction.About, Screen.About)]
    [InlineData(Screen.About, FlowAction.Back, Screen.MainMenu)]
    [InlineData(Screen.MainMenu, FlowAction.Settings, Screen.Settings)]
    [InlineData(Screen.Settings, FlowAction.Back, Screen.MainMenu)]
    [InlineData(Screen.Loadout, FlowAction.Launch, Screen.Arena)]
    [InlineData(Screen.Loadout, FlowAction.Back, Screen.MainMenu)]
    [InlineData(Screen.Arena, FlowAction.FightWon, Screen.Result)]
    [InlineData(Screen.Arena, FlowAction.FightLost, Screen.Result)]
    [InlineData(Screen.Arena, FlowAction.FightFled, Screen.Result)]
    [InlineData(Screen.Arena, FlowAction.FightGivenUp, Screen.Result)]
    [InlineData(Screen.Result, FlowAction.Refit, Screen.Loadout)]
    [InlineData(Screen.Result, FlowAction.ToMainMenu, Screen.MainMenu)]
    public void Offered_action_leads_to_its_screen(Screen from, FlowAction action, Screen expected)
    {
        var result = ScreenFlow.Apply(new FlowState(from, null), action);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.Screen);
    }

    [Theory]
    [InlineData(Screen.MainMenu, FlowAction.Launch)]
    [InlineData(Screen.Loadout, FlowAction.FightWon)]
    [InlineData(Screen.Arena, FlowAction.Back)]
    [InlineData(Screen.Result, FlowAction.Launch)]
    [InlineData(Screen.Exit, FlowAction.Start)]
    [InlineData(Screen.About, FlowAction.Start)]
    [InlineData(Screen.Loadout, FlowAction.About)]
    [InlineData(Screen.Settings, FlowAction.Start)]
    [InlineData(Screen.Result, FlowAction.Settings)]
    public void Action_not_offered_by_the_screen_returns_an_error(Screen from, FlowAction action)
    {
        var state = new FlowState(from, null);

        var result = ScreenFlow.Apply(state, action);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Theory]
    [InlineData(FlowAction.FightWon, FightOutcome.Won)]
    [InlineData(FlowAction.FightLost, FightOutcome.Lost)]
    [InlineData(FlowAction.FightFled, FightOutcome.Fled)]
    [InlineData(FlowAction.FightGivenUp, FightOutcome.GaveUp)]
    public void Ending_a_fight_records_its_outcome(FlowAction action, FightOutcome expected)
    {
        var result = ScreenFlow.Apply(new FlowState(Screen.Arena, FightOutcome.Lost), action);

        Assert.Equal(expected, result.Value.LastOutcome);
    }

    [Fact]
    public void Outcome_is_kept_while_moving_between_other_screens()
    {
        var state = new FlowState(Screen.Result, FightOutcome.Won);

        var result = ScreenFlow.Apply(state, FlowAction.Refit);

        Assert.Equal(FightOutcome.Won, result.Value.LastOutcome);
    }

    [Fact]
    public void Full_loop_returns_to_the_loadout()
    {
        FlowAction[] actions = [FlowAction.Start, FlowAction.Launch, FlowAction.FightWon, FlowAction.Refit];
        var state = FlowState.Initial;

        foreach (var action in actions)
        {
            state = ScreenFlow.Apply(state, action).Value;
        }

        Assert.Equal(Screen.Loadout, state.Screen);
    }

    [Fact]
    public void Every_screen_but_exit_offers_at_least_one_action()
    {
        var screens = Enum.GetValues<Screen>().Where(screen => screen != Screen.Exit);

        Assert.All(screens, screen => Assert.NotEmpty(ScreenFlow.ActionsFor(screen)));
    }
}
