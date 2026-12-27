using System;
using System.Linq;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The texts of the shell screens: the menus, the session screen, the arena's legend and status lines, the settings.</summary>
public static class ScreenTexts
{
    /// <summary>Shown for a while as a fight starts, in place of the hidden legend.</summary>
    public const string LegendPrompt = "F1: controls";

    /// <param name="driftToggles">Ctrl starts and ends the drift with a press instead of being held.</param>
    public static string ArenaLegend(bool driftToggles)
    {
        var drift = driftToggles ? "Ctrl to start or end a drift" : "hold Ctrl to drift";
        return
            "Arena: a red wall rings it, asteroids stop ships and shots, drones are targets (the grey one shoots back); cyan orbs give energy, green ones repair.\n" +
            $"Fly: W thrust, S brake, A and D turn, Q and E strafe (double-tap W, Q or E to dash), {drift} (flight assist off), hold Shift for afterburner.\n" +
            "Fight: the mouse aims, the left button fires the active slots. 1 and 2 pick one slot; Alt+1 and Alt+2 add or remove one (combined fire costs extra energy).\n" +
            "Hold the right button for the shield as a shot comes; it is short. F: signature. Space: pause. Esc: give up. F1: hide this. Break every target, or leave by the portal.";
    }

    /// <summary>On the drift's sign: what the key does to end it.</summary>
    public static string DriftEnd(bool toggles)
    {
        return toggles ? "press Ctrl to end" : "Ctrl held";
    }

    public const string GiveUpTitle = "Give up the fight?";

    public const string GiveUpBody = "It counts as a loss.";

    public const string GiveUpKeys = "Enter: give up        Esc: back to the fight";

    public static string ArenaStatus(FightNode fight)
    {
        var limit = fight.MaxSpeed is { } max ? $" of {max:0}" : string.Empty;
        var assist = fight.Drifting ? "off, drifting" : "on";
        var ship = fight.Current;
        var afterburner = HeldSystemName(ship.Afterburner, "burning", "Shift");
        var shield = fight.Shield is { } parameters ? ShieldStatus(ship.Shield, parameters) : "ready";
        return $"Speed {ship.Motion.Velocity.Length:0}{limit}    Flight assist: {assist}    Afterburner: {afterburner}    Shield: {shield}    Dash: {DashName(ship.Dash)}";
    }

    /// <summary>The exit portal on the HUD: its countdown, then how to leave, then the charge left.</summary>
    public static string PortalStatus(Portal portal)
    {
        if (!portal.IsOpen)
        {
            return $"Exit portal: opens in {Countdown(portal.Wait)}";
        }

        return portal.IsCharging
            ? $"Exit portal: leaving in {portal.Charge - portal.Charged:0.0} s"
            : $"Exit portal: open, fly in and stay {portal.Charge:0.#} s to leave";
    }

    /// <summary>Whole seconds left, rounded up, as minutes and seconds, such as "0:23".</summary>
    public static string Countdown(double seconds)
    {
        var whole = (int)Math.Ceiling(seconds);
        return $"{whole / 60}:{whole % 60:00}";
    }

    /// <summary>What the pointer to the exit portal says beside its arrow when the portal is out of view.</summary>
    public static string PortalPointer(Portal portal)
    {
        return portal.IsOpen ? "Portal open" : $"Portal {Countdown(portal.Wait)}";
    }

    private static string DashName(Dash dash)
    {
        if (dash.Active)
        {
            return "dashing";
        }

        return dash.Cooldown > 0 ? $"in {dash.Cooldown:0.0} s" : "ready";
    }

    /// <summary>Where the shield stands: the seconds it can stay up, its cooldown, the button to release first, or ready.</summary>
    public static string ShieldStatus(Shield shield, ShieldParameters parameters)
    {
        if (shield.On)
        {
            return $"up {Math.Max(0, parameters.MaxSeconds - shield.UpSeconds):0.0} s";
        }

        if (shield.Cooldown > 0)
        {
            return $"in {shield.Cooldown:0.0} s";
        }

        return shield.LockedOut ? "release the button" : "ready";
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
                "Pick a fight, a hull and a weapon for each slot. In the fight, the number keys select a slot, Alt with a number combines them.",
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

    /// <summary>The tab of a group in the fight list.</summary>
    public static string GroupName(FightGroup group)
    {
        return group switch
        {
            FightGroup.Training => "Training",
            FightGroup.Mixed => "Mixed",
            FightGroup.Random => "Random and custom",
            _ => "One enemy",
        };
    }

    public const string DifficultyHeading = "Difficulty";

    public static string DifficultyName(Difficulty difficulty)
    {
        return difficulty switch
        {
            Difficulty.Normal => "Normal",
            Difficulty.Hard => "Hard",
            _ => "Easy",
        };
    }

    public const string PreviewHeading = "In this fight";

    /// <summary>How the preview names a roster line: the enemy's name from its file in data/enemies, or the practice target.</summary>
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
        var attack = source.Attack switch
        {
            ShipAttack.Strike => "discharge",
            ShipAttack.Mortar => "shells",
            ShipAttack.Missile => "missiles",
            ShipAttack.Mine => "mines",
            ShipAttack.Branch => "branch",
            ShipAttack.OwnRounds => "your own rounds",
            _ => "gun",
        };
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

    /// <summary>How many of a roster line's ships come: "x 3", or "up to 3" in a random fight.</summary>
    public static string RosterCount(RosterLine line)
    {
        return line.UpTo ? $"up to {line.Count}" : $"x {line.Count}";
    }

    /// <summary>On the custom fight's counters, for one ship less and one more.</summary>
    public const string OneLess = "-";

    public const string OneMore = "+";

    /// <summary>The line under the custom fight's counters: "2 of 8 ships, cost 11 (random: 11)", or what an empty lineup needs.</summary>
    public static string LineupSummary(Lineup lineup, double? randomBudget)
    {
        if (lineup.IsEmpty)
        {
            return "Pick at least one ship to launch.";
        }

        var random = randomBudget is { } budget ? $" (random: {budget:0.#})" : string.Empty;
        return $"{lineup.Ships} of {lineup.Most} ships, cost {lineup.Cost:0.#}{random}";
    }

    /// <summary>The seed that drew a random fight, or the starts of a custom one, on its result screen.</summary>
    public static string Seed(int seed, bool custom = false)
    {
        return $"{(custom ? "Custom" : "Random")} fight, seed {seed}";
    }

    /// <summary>How the session screen names a weapon slot, counted from 0, and its mount: "Slot 1 (key 1), fixed".</summary>
    public static string SlotName(int slot, MountKind mount)
    {
        return $"Slot {slot + 1} (key {slot + 1}), {MountName(mount)}";
    }

    /// <summary>A hull card's numbers: "Hull 100    Speed 600".</summary>
    public static string HullNumbers(ShipParameters hull)
    {
        return $"Hull {hull.HullPoints:0}    Speed {hull.MaxSpeed:0}";
    }

    /// <summary>A hull card's signature system on F, or that it has none.</summary>
    public static string SignatureLine(ShipParameters hull)
    {
        return hull.Signature is { } signature ? $"F: {signature.Name}" : "No signature system";
    }

    /// <summary>A hull card's slots by mount, in the order the mounts first come: "Slots: 1 fixed, 2 turrets".</summary>
    public static string MountsLine(ShipParameters hull)
    {
        var counts = hull.Slots.GroupBy(slot => slot.Mount).Select(group => MountCount(group.Key, group.Count()));
        return $"Slots: {string.Join(", ", counts)}";
    }

    private static string MountCount(MountKind mount, int count)
    {
        var plural = count > 1 && mount == MountKind.Turret ? "s" : string.Empty;
        return $"{count} {MountName(mount)}{plural}";
    }

    private static string MountName(MountKind mount)
    {
        return mount == MountKind.Fixed ? "fixed" : "turret";
    }

    private static string ResultLine(FightOutcome? outcome)
    {
        return outcome switch
        {
            FightOutcome.Won => "Every target is down.",
            FightOutcome.Lost => "Your hull is gone.",
            FightOutcome.Fled => "You left through the exit portal.",
            FightOutcome.GaveUp => "You gave up the fight.",
            _ => string.Empty,
        };
    }

    private static string ResultTitle(FightOutcome? outcome)
    {
        return outcome switch
        {
            FightOutcome.Won => "Victory",
            FightOutcome.Lost => "Defeat",
            FightOutcome.GaveUp => "Defeat",
            FightOutcome.Fled => "You left the fight",
            _ => "Fight over",
        };
    }
}
