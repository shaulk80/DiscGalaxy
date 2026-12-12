using System;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The texts of the shell screens: the menus, the session screen, the arena's hints and status line, the settings.</summary>
public static class ScreenTexts
{
    public const string ArenaHint =
        "Arena: the red ring is a wall, asteroids block the way and stop shots; orange and white drones are practice targets, the grey one with a red barrel shoots back; every other ship is an enemy.\n" +
        "Fly: W thrust, S brake, A and D turn, Q and E strafe (double-tap W, Q or E to dash), hold Ctrl to drift (flight assist off), hold Shift for afterburner.\n" +
        "Fight: the mouse aims, the left button fires the active slots. 1 and 2 pick one slot; Alt+1 and Alt+2 add or remove one (combined fire costs extra energy).\n" +
        "Hold the right button to raise the shield when a turret or an enemy's nose glows red. Space: tactical pause. Break every target to win; lose the hull and you lose; Esc leaves.";

    public static string ArenaStatus(FightNode fight)
    {
        var limit = fight.MaxSpeed is { } max ? $" of {max:0}" : string.Empty;
        var assist = fight.Drifting ? "off, drifting" : "on";
        var ship = fight.Current;
        var afterburner = HeldSystemName(ship.Afterburner, "burning", "Shift");
        var shield = HeldSystemName(ship.Shield, "raised", "the right button");
        return $"Speed {ship.Motion.Velocity.Length:0}{limit}    Flight assist: {assist}    Afterburner: {afterburner}    Shield: {shield}    Dash: {DashName(ship.Dash)}";
    }

    private static string DashName(Dash dash)
    {
        if (dash.Active)
        {
            return "dashing";
        }

        return dash.Cooldown > 0 ? $"in {dash.Cooldown:0.0} s" : "ready";
    }

    /// <param name="on">What the system is doing while it works, such as "burning".</param>
    /// <param name="key">What to release after a lockout, such as "Shift".</param>
    public static string HeldSystemName(HeldSystem system, string on, string key)
    {
        if (system.On)
        {
            return on;
        }

        return system.LockedOut ? $"out of energy, release {key}" : "ready";
    }

    public static MenuContent MenuFor(FlowState state)
    {
        var actions = ScreenFlow.ActionsFor(state.Screen);
        return state.Screen switch
        {
            Screen.MainMenu => new MenuContent(
                LegalTexts.ProductName,
                $"Combat sandbox\nVersion {ProductVersion.Current}",
                actions,
                null),
            Screen.Loadout => new MenuContent(
                "Loadout",
                "Pick a fight and fill the weapon slots; a weapon may fill more than one.\nIn the fight, the number keys select a slot and Alt with a number key combines them.",
                actions,
                FlowAction.Back),
            _ => new MenuContent(
                ResultTitle(state.LastOutcome),
                ResultLine(state.LastOutcome),
                actions,
                FlowAction.ToMainMenu),
        };
    }

    public const string SettingsTitle = "Settings";

    public const string SettingsBody = "Up and Down pick a volume, Left and Right change it. Saved when you leave this screen.";

    public static string VolumeName(VolumeChannel channel)
    {
        return channel switch
        {
            VolumeChannel.Effects => "Effects",
            VolumeChannel.Music => "Music",
            _ => "Master",
        };
    }

    public static string Percent(int percent)
    {
        return $"{percent} %";
    }

    public static string ButtonLabel(FlowAction action)
    {
        return action switch
        {
            FlowAction.Start => "Start",
            FlowAction.Settings => "Settings",
            FlowAction.About => "About",
            FlowAction.Quit => "Quit",
            FlowAction.Launch => "Launch",
            FlowAction.Back => "Back",
            FlowAction.Refit => "Refit",
            FlowAction.ToMainMenu => "Main menu",
            _ => action.ToString(),
        };
    }

    /// <summary>The heading above the fight list's group.</summary>
    public static string GroupName(FightGroup group)
    {
        return group switch
        {
            FightGroup.Training => "Training",
            FightGroup.Mixed => "Mixed fights",
            _ => "One enemy type",
        };
    }

    public const string PreviewHeading = "In this fight";

    /// <summary>How the preview names a roster line: the enemy's name from enemies.json, or the practice target.</summary>
    public static string RosterName(RosterLine line)
    {
        return TargetName(line.Ship, line.Kind);
    }

    /// <summary>The fight's time as minutes and seconds, and the targets broken of all it brought.</summary>
    public static string FightSummary(FightReport report)
    {
        var seconds = (int)Math.Floor(report.Seconds);
        return $"Time {seconds / 60}:{seconds % 60:00}    Kills {report.Kills} of {report.Targets}";
    }

    public static string KillingBlow(DamageSource source)
    {
        return $"Killing blow: {SourceName(source)}";
    }

    /// <summary>How the result screen names what hurt the ship: the target and its attack, such as "Pirate fighter, gun".</summary>
    public static string SourceName(DamageSource source)
    {
        var attack = source.Attack == ShipAttack.Strike ? "discharge" : "gun";
        return $"{TargetName(source.Ship, source.Kind)}, {attack}";
    }

    public static string DamageAmount(double damage)
    {
        return $"{damage:0}";
    }

    public const string DamageHeading = "Damage taken";

    public const string ShieldColumn = "Shield";

    public const string HullColumn = "Hull";

    public const string NoDamage = "No damage taken.";

    private static string TargetName(RosterShip ship, EnemyKind? kind)
    {
        return kind?.Name ?? (ship == RosterShip.Turret ? "Practice turret" : "Practice drone");
    }

    public static string RosterCount(int count)
    {
        return $"x {count}";
    }

    /// <summary>How the session screen names a weapon slot, counted from 0.</summary>
    public static string SlotName(int slot)
    {
        return $"Slot {slot + 1} (key {slot + 1})";
    }

    private static string ResultLine(FightOutcome? outcome)
    {
        return outcome switch
        {
            FightOutcome.Won => "Every target is down.",
            FightOutcome.Lost => "Your hull is gone.",
            FightOutcome.Fled => "You left the arena.",
            _ => string.Empty,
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
