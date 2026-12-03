using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>Placeholder texts of the shell screens. Real wording and layout come with the features behind them.</summary>
public static class ScreenTexts
{
    public const string ArenaHint =
        "Empty arena. Fly: W thrust, A and D turn. Other views: F2 camera, F3 style, F4 dust trails.\n" +
        "End the fight (placeholder keys): F7 win, F8 lose, Esc leave through the exit portal.";

    public static string ArenaStatus(ViewOptions view, float speed, double? maxSpeed)
    {
        var limit = maxSpeed is { } max ? $" of {max:0}" : string.Empty;
        var trails = view.DustTrails ? "on" : "off";
        return $"Speed {speed:0}{limit}    Camera (F2): {CameraName(view.Camera)}    Style (F3): {StyleName(view.Style)}    Trails (F4): {trails}";
    }

    public static string CameraName(CameraMode mode)
    {
        return mode switch
        {
            CameraMode.NorthUp => "north up",
            CameraMode.NorthUpLead => "north up, leads toward the mouse",
            CameraMode.ShipUp => "turns with the ship",
            _ => mode.ToString(),
        };
    }

    public static string StyleName(VisualStyle style)
    {
        return style switch
        {
            VisualStyle.LineArt => "line art",
            VisualStyle.FlatShapes => "flat shapes",
            VisualStyle.PixelArt => "pixel art",
            _ => style.ToString(),
        };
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
