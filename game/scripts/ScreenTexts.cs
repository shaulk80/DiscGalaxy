using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>Placeholder texts of the shell screens. Real wording and layout come with the features behind them.</summary>
public static class ScreenTexts
{
    public const string ArenaHint =
        "Arena: the red ring is a wall, asteroids block the way and stop shots; orange drones are practice targets.\n" +
        "Fly: W thrust, S brake, A and D turn, Q and E strafe, hold Ctrl to drift (flight assist off), hold Shift for afterburner.\n" +
        "Fight: the mouse aims, the left button fires the first weapon slot (now the blast missile: it locks the drone nearest the mouse, slow reload).\n" +
        "End the fight (placeholder keys): F7 win, F8 lose, Esc leave.";

    public static string ArenaStatus(FightNode fight)
    {
        var limit = fight.MaxSpeed is { } max ? $" of {max:0}" : string.Empty;
        var assist = fight.Drifting ? "off, drifting" : "on";
        var ship = fight.Current;
        return $"Speed {ship.Motion.Velocity.Length:0}{limit}    Flight assist: {assist}    Afterburner: {AfterburnerName(ship.Afterburner)}";
    }

    public static string AfterburnerName(AfterburnerState afterburner)
    {
        if (afterburner.Burning)
        {
            return "burning";
        }

        return afterburner.LockedOut ? "out of energy, release Shift" : "ready";
    }

    public static MenuContent MenuFor(FlowState state)
    {
        var actions = ScreenFlow.ActionsFor(state.Screen);
        return state.Screen switch
        {
            Screen.MainMenu => new MenuContent(
                LegalTexts.ProductName,
                $"Combat sandbox. All screens are placeholders.\nVersion {ProductVersion.Current}",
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
            FlowAction.About => "About",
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
