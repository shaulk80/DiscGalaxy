using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the loadout screen (M8 task 11, decision 0039), run headless by scripts/build.ps1: starts the real main
/// scene and opens the session screen; checks a card per hull of hulls.json, in order, with its name, hull points,
/// speed, signature and slots by mount, the first hull's card pressed; picks each hull in turn and checks that each of
/// its slots offers exactly the weapons that fit it, set to its starting weapon, with every button inside the view; picks
/// each fight in turn, whose group must be the only one on show with its button pressed, and whose preview must lie inside the view too and leave
/// every button but the fights' where it was; presses the tab of each group, which must pick the fight picked last there; then picks weapons for two hulls and
/// checks that each hull keeps its own, also after going back to the main menu and to the session screen again. The difficulty starts as Easy and the arena as the first of data/arenas; the check picks
/// Hard and the last arena, finds both kept on the second visit, and launches an enemy fight, whose enemies must have their values at Hard and which must be flown in that arena.
/// Exits with code 0 when every step passed, 1 otherwise.
/// Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen with each hull picked as loadout-&lt;hull&gt;.png.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class LoadoutCheck : Node
{
    private const string MainScenePath = "res://scenes/Main.tscn";

    /// <summary>The check's own settings file, so the player's is never read or written.</summary>
    private const string SettingsPath = "user://checks/loadout-settings.json";

    /// <summary>The fight launched at the picked difficulty (fights.json): it brings every kind of enemy.</summary>
    private const string EnemyFight = "war-party";

    /// <summary>Pixels the screen keeps free at the window's left and right edge.</summary>
    private const float SideMargin = 24;

    private const int FramesBetweenSteps = 3;

    /// <summary>The game quits 0.1 s after its music stops (ScreenRouter); the check waits as long.</summary>
    private const double QuitDelaySeconds = 0.1;

    /// <summary>The picks of the session: a weapon for a slot of a hull, each kept when the other hull is flown.</summary>
    private static readonly LoadoutCheckPick[] Picks =
    [
        new("heavy", 1, "beam"),
        new("balanced", 0, "pulse-beam"),
    ];

    private ScreenRouter? _router;

    private SubViewport? _screen;

    private HullCatalog? _hulls;

    private WeaponCatalog? _weapons;

    /// <summary>The arenas' ids in the order the screen offers them.</summary>
    private List<string> _arenas = [];

    /// <summary>The hull picked last, which the session screen shows when it comes back.</summary>
    private string? _lastHull;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Loadout check passed." : "Loadout check FAILED.");
        _router?.Music?.StopAll();
        await ToSignal(GetTree().CreateTimer(QuitDelaySeconds), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var hulls = DataFiles.LoadHulls();
        var weapons = DataFiles.LoadWeapons();
        var arenas = DataFiles.LoadArenas();
        _arenas = arenas.Value?.Arenas.Select(arena => arena.Id).ToList() ?? [];
        _hulls = hulls.Value;
        _weapons = weapons.Value;
        _router = GD.Load<PackedScene>(MainScenePath)?.Instantiate() as ScreenRouter;
        if (!CheckTools.Report(_hulls is not null && _weapons is not null && _arenas.Count > 1 && _router is not null, $"Data and {MainScenePath} load ({hulls.Error ?? weapons.Error ?? arenas.Error ?? "ok"})."))
        {
            return false;
        }

        _router!.SettingsPath = SettingsPath;
        var saved = SettingsFile.Save(SettingsPath, PlayerSettings.Defaults);
        if (!CheckTools.Report(saved.IsSuccess, $"Settings: the check's file {SettingsPath} is written ({saved.Error ?? "ok"})."))
        {
            return false;
        }

        _screen = CheckTools.AddGameViewport(this);
        _screen.AddChild(_router);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        return await Press(Key.Enter, Screen.Loadout)
            && ExpectTheCards()
            && ExpectTheDifficulty(Difficulty.Easy)
            && PickTheDifficulty(Difficulty.Hard)
            && ExpectTheArena(_arenas[0])
            && PickTheArena(_arenas[^1])
            && await ExpectEachHullsSlots()
            && await ExpectEachFightInView()
            && await ExpectEachTab()
            && MakePicks()
            && await ExpectPicksKept("on the same screen")
            && await Press(Key.Escape, Screen.MainMenu)
            && await Press(Key.Enter, Screen.Loadout)
            && ExpectThePressedCard()
            && ExpectTheDifficulty(Difficulty.Hard)
            && ExpectTheArena(_arenas[^1])
            && await ExpectPicksKept("after leaving the screen")
            && await ExpectTheFightAt(Difficulty.Hard)
            && ExpectTheFightIn(_arenas[^1]);
    }

    /// <summary>A button per level, in order; only the picked one is pressed, and the router holds it.</summary>
    private bool ExpectTheDifficulty(Difficulty expected)
    {
        var texts = Texts(DifficultyButtons());
        var pressed = Pressed(DifficultyButtons()).Select(index => (Difficulty)index).ToList();
        var shows = texts.SequenceEqual(["Easy", "Normal", "Hard"]) && pressed.SequenceEqual([expected]) && _router!.Difficulty == expected;
        return CheckTools.Report(shows, $"Difficulty: offers {string.Join(", ", texts)}; pressed {string.Join(", ", pressed)}, the router holds {_router!.Difficulty}, expected {expected}.");
    }

    private bool PickTheDifficulty(Difficulty difficulty)
    {
        DifficultyButtons()?.Pick(difficulty);
        return ExpectTheDifficulty(difficulty);
    }

    /// <summary>A button per arena, in order; only the picked one is pressed, and the router holds it.</summary>
    private bool ExpectTheArena(string expected)
    {
        var texts = Texts(ArenaButtons());
        var pressed = Pressed(ArenaButtons()).Select(index => _arenas[index]).ToList();
        var shows = texts.Count == _arenas.Count && pressed.SequenceEqual([expected]) && _router!.ArenaId == expected;
        return CheckTools.Report(shows, $"Arena: offers {string.Join(", ", texts)}; pressed {string.Join(", ", pressed)}, the router holds {_router!.ArenaId}, expected {expected}.");
    }

    private bool PickTheArena(string arenaId)
    {
        ArenaButtons()?.Pick(arenaId);
        return ExpectTheArena(arenaId);
    }

    /// <summary>
    /// The fight that runs draws the arena of that id, which is the one its rules use (<see cref="FightData.Arena"/>), and has a seed
    /// where that arena draws the enemies' starts (<see cref="FightPlan.NeedsSeed"/>).
    /// </summary>
    private bool ExpectTheFightIn(string arenaId)
    {
        var field = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.FindChildren("*", string.Empty, true, false).OfType<ArenaField>().FirstOrDefault();
        var hasSeed = _router!.Seed is not null;
        var isRight = field?.Layout?.Id == arenaId && hasSeed == (field.Layout.Start is not null);
        return CheckTools.Report(isRight, $"Fight {EnemyFight}: flown in {field?.Layout?.Id} with {field?.Layout?.Asteroids.Count} asteroids and {(hasSeed ? "a" : "no")} seed, expected {arenaId}.");
    }

    private static List<string> Texts(PickRow? row)
    {
        return [.. (row?.Buttons ?? []).Select(button => button.Text)];
    }

    /// <summary>The indices of the row's pressed buttons.</summary>
    private static List<int> Pressed(PickRow? row)
    {
        return [.. (row?.Buttons ?? []).Index().Where(entry => entry.Item.ButtonPressed).Select(entry => entry.Index)];
    }

    /// <summary>Launches the enemy fight; its enemies have the values their files give them at the level, not the ones at Easy.</summary>
    private async Task<bool> ExpectTheFightAt(Difficulty difficulty)
    {
        Panel()?.PickFight(EnemyFight);
        if (!await Press(Key.Enter, Screen.Arena))
        {
            return false;
        }

        var catalog = DataFiles.LoadEnemies().Value;
        var fight = _router!.GetChildren().OfType<ArenaScreen>().FirstOrDefault()?.GetNodeOrNull<FightNode>("Fight");
        var kinds = fight?.State?.Targets.OfType<Enemy>().Select(enemy => enemy.Kind).Distinct().ToList() ?? [];
        var leveled = kinds.Count > 0 && kinds.All(kind => Warning(kind) == Warning(catalog?.At(difficulty).Value?.Find(kind.Id)) && Warning(kind) < Warning(catalog?.Find(kind.Id)));
        return CheckTools.Report(leveled, $"Fight {EnemyFight} at {difficulty}: {string.Join(", ", kinds.Select(kind => $"{kind.Id} warns {Warning(kind)} s"))}.");
    }

    /// <summary>Seconds an enemy warns before it attacks: its gun's wind-up, or its signal.</summary>
    private static double? Warning(EnemyKind? kind)
    {
        return kind?.Gun?.WindUp ?? kind?.Phases.FirstOrDefault(phase => phase.Signal is not null)?.Signal?.Seconds;
    }

    private DifficultyRow? DifficultyButtons()
    {
        return Panel()?.FindChild(DifficultyRow.NodeName, true, false) as DifficultyRow;
    }

    private ArenaRow? ArenaButtons()
    {
        return Panel()?.FindChild(ArenaRow.NodeName, true, false) as ArenaRow;
    }

    private async Task<bool> Press(Key key, Screen expected)
    {
        CheckTools.PressAndRelease(_screen!, key);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        var screen = _router!.State.Screen;
        return CheckTools.Report(screen == expected, $"{key} leads to {screen}, expected {expected}.");
    }

    /// <summary>A card per hull in the data's order, each with its name and numbers; the picked hull's card is pressed.</summary>
    private bool ExpectTheCards()
    {
        var cards = Panel()?.FindChild(HullCards.NodeName, true, false) is HullCards shown ? shown.Cards : [];
        var hulls = _hulls!.Hulls;
        var named = cards.Select(card => card.Hull?.Id).SequenceEqual(hulls.Select(hull => hull.Id));
        var passed = CheckTools.Report(named, $"Cards: {cards.Count} for {hulls.Count} hulls ({string.Join(", ", cards.Select(card => card.Hull?.Id))}).");
        for (var index = 0; passed && index < hulls.Count; index++)
        {
            passed = ExpectTheCard(cards[index], hulls[index]);
        }

        return passed && ExpectThePressedCard();
    }

    /// <summary>Only the card of the hull picked is pressed.</summary>
    private bool ExpectThePressedCard()
    {
        var cards = Panel()?.FindChild(HullCards.NodeName, true, false) is HullCards shown ? shown.Cards : [];
        var pressed = cards.Where(card => card.ButtonPressed).Select(card => card.Hull?.Id).ToList();
        return CheckTools.Report(pressed.SequenceEqual([_router!.Loadout?.Hull]), $"Cards: pressed {string.Join(", ", pressed)}, the picked hull is {_router.Loadout?.Hull}.");
    }

    private static bool ExpectTheCard(HullCard card, ShipParameters hull)
    {
        var lines = card.Lines;
        var mounts = hull.Slots.Select(slot => slot.Mount).Distinct().Select(mount => mount == MountKind.Fixed ? "fixed" : "turret");
        var shows = lines.Length == 4
            && lines[0] == hull.Name
            && lines[1].Contains($"{hull.HullPoints:0}", StringComparison.Ordinal)
            && lines[1].Contains($"{hull.MaxSpeed:0}", StringComparison.Ordinal)
            && lines[2].Contains(hull.Signature?.Name ?? "No signature", StringComparison.Ordinal)
            && mounts.All(mount => lines[3].Contains(mount, StringComparison.Ordinal));
        return CheckTools.Report(shows, $"Card {hull.Id}: {string.Join(" | ", lines)}.");
    }

    /// <summary>Picks each hull: its slots show, each offering exactly the weapons that fit it and set to its starting weapon.</summary>
    private async Task<bool> ExpectEachHullsSlots()
    {
        foreach (var hull in _hulls!.Hulls)
        {
            PickHull(hull.Id);
            await CheckTools.WaitFrames(this, 1);
            if (!ExpectThePressedCard() || !ExpectTheSlots(hull, hull.StartingWeapons))
            {
                return false;
            }

            CheckTools.SaveShot(_screen!, $"loadout-{hull.Id}");
            if (!ExpectTheButtonsInView($"{hull.Id} picked"))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Every button of the screen lies whole in the view, off its sides: a long fight list must not push the slots or Launch out of it.</summary>
    private bool ExpectTheButtonsInView(string when)
    {
        var buttons = VisibleButtons();
        var outside = buttons.Where(button => !IsInView(button)).Select(button => button is Button named ? named.Text : button.Name.ToString()).ToList();
        return CheckTools.Report(buttons.Count > 0 && outside.Count == 0, $"View: {buttons.Count} buttons with {when}, outside it: {(outside.Count == 0 ? "none" : string.Join(", ", outside))}.");
    }

    /// <summary>Picks each fight: its preview lies whole in the view, and every button outside the preview stays where it was with the first one picked.</summary>
    private async Task<bool> ExpectEachFightInView()
    {
        var fights = DataFiles.LoadFightList().Value?.Fights ?? [];
        var places = ButtonPlaces();
        foreach (var fight in fights)
        {
            Panel()?.PickFight(fight.Id);
            await CheckTools.WaitFrames(this, FramesBetweenSteps);
            CheckTools.SaveShot(_screen!, $"fight-{fight.Id}");
            var preview = Panel()?.FindChild(EnemyPreview.NodeName, true, false) as EnemyPreview;
            var stays = ButtonPlaces().SequenceEqual(places);
            var shows = CheckTools.Report(preview is not null && IsInView(preview) && stays, $"View: {fight.Id} picked, its preview of {preview?.Shown.Count} rows at {preview?.GetGlobalRect()}, the buttons stay in place: {stays}.");
            if (!shows || !ExpectTheGroupOf(fight) || !ExpectTheButtonsInView($"{fight.Id} picked"))
            {
                return false;
            }
        }

        return CheckTools.Report(fights.Count > 0, $"View: {fights.Count} fights picked.");
    }

    /// <summary>Only the fight's group is on show, its tab and the fight's own button are pressed, and the router holds the fight.</summary>
    private bool ExpectTheGroupOf(FightPlan fight)
    {
        var list = FightList();
        var shown = list?.Pages.Where(page => page.Value.Visible).Select(page => page.Key).ToList() ?? [];
        var tabs = list?.Tabs.Where(tab => tab.Value.ButtonPressed).Select(tab => tab.Key).ToList() ?? [];
        var pressed = list?.Pages.Values.SelectMany(page => page.Pressed).ToList() ?? [];
        var passed = shown.SequenceEqual([fight.Group]) && tabs.SequenceEqual([fight.Group]) && pressed.SequenceEqual([fight.Id]) && _router!.FightId == fight.Id;
        return CheckTools.Report(passed, $"Fights: shown {string.Join(", ", shown)}, tab {string.Join(", ", tabs)}, pressed {string.Join(", ", pressed)}, the router holds {_router!.FightId}, expected {fight.Id}.");
    }

    /// <summary>Presses each group's tab by focus and Enter: every fight was picked before, so each tab picks the last of its group.</summary>
    private async Task<bool> ExpectEachTab()
    {
        var fights = DataFiles.LoadFightList().Value?.Fights ?? [];
        foreach (var (group, tab) in FightList()?.Tabs ?? new Dictionary<FightGroup, Button>())
        {
            tab.GrabFocus();
            CheckTools.PressAndRelease(_screen!, Key.Enter);
            await CheckTools.WaitFrames(this, 1);
            if (!ExpectTheGroupOf(fights.Last(fight => fight.Group == group)))
            {
                return false;
            }
        }

        // Enter on the next steps must launch, not press a tab.
        VisibleButtons().OfType<Button>().FirstOrDefault(button => button.Text == ScreenTexts.ButtonLabel(FlowAction.Launch))?.GrabFocus();
        return true;
    }

    /// <summary>Where the buttons are, without those of the preview (only the custom fight has some there) and the fights, which change with the group.</summary>
    private List<Rect2> ButtonPlaces()
    {
        var preview = Panel()?.FindChild(EnemyPreview.NodeName, true, false);
        List<Node> changing = [.. FightList()?.Pages.Values ?? [], .. preview is null ? Array.Empty<Node>() : [preview]];
        return [.. VisibleButtons().Where(button => !changing.Any(node => node.IsAncestorOf(button))).Select(button => button.GetGlobalRect())];
    }

    private FightListView? FightList()
    {
        return Panel()?.FindChild(FightListView.NodeName, true, false) as FightListView;
    }

    private List<BaseButton> VisibleButtons()
    {
        return [.. _router!.FindChildren("*", nameof(BaseButton), true, false).OfType<BaseButton>().Where(button => button.IsVisibleInTree())];
    }

    private bool IsInView(Control control)
    {
        return new Rect2(SideMargin, 0, _screen!.Size.X - (2 * SideMargin), _screen.Size.Y).Encloses(control.GetGlobalRect());
    }

    private bool ExpectTheSlots(ShipParameters hull, IReadOnlyList<string> weaponIds)
    {
        var rows = Panel()?.FindChild(LoadoutPanel.SlotRowsName, true, false) as SlotRows;
        var passed = CheckTools.Report(rows is not null && _router!.Loadout?.Hull == hull.Id, $"Slots: {hull.Id} picked, its slot rows shown: {rows is not null}.");
        for (var slot = 0; passed && slot < hull.Slots.Count; slot++)
        {
            var fitting = _weapons!.Fitting(hull, slot).Select(weapon => weapon.Name).ToList();
            var offered = rows!.Offered(slot);
            var picked = _weapons.Weapons.FirstOrDefault(weapon => weapon.Id == weaponIds[slot])?.Name;
            var shows = offered.SequenceEqual(fitting) && rows.Shown(slot) == picked && _router!.Loadout?.Slots[slot] == weaponIds[slot];
            passed = CheckTools.Report(shows, $"Slots: {hull.Id} slot {slot + 1} ({hull.Slots[slot].Mount}) offers {string.Join(", ", offered)}; shows {rows.Shown(slot)}, expected {picked}.");
        }

        return passed && CheckTools.Report(rows!.Offered(hull.Slots.Count).Count == 0, $"Slots: {hull.Id} shows no slot past its {hull.Slots.Count}.");
    }

    /// <summary>Picks each weapon of <see cref="Picks"/> on its hull, one hull after the other.</summary>
    private bool MakePicks()
    {
        foreach (var pick in Picks)
        {
            PickHull(pick.Hull);
            Panel()?.Pick(pick.Slot, pick.Weapon);
        }

        return true;
    }

    /// <summary>
    /// The hull picked last is still picked; then each hull of <see cref="Picks"/>, flown again from the last to the
    /// first, shows its own pick in its slot and its other slots at their starting weapons.
    /// </summary>
    private async Task<bool> ExpectPicksKept(string when)
    {
        var passed = CheckTools.Report(_router!.Loadout?.Hull == _lastHull, $"Picks {when}: the picked hull is {_router.Loadout?.Hull}, expected {_lastHull}.");
        for (var index = Picks.Length - 1; passed && index >= 0; index--)
        {
            var pick = Picks[index];
            PickHull(pick.Hull);
            await CheckTools.WaitFrames(this, 1);
            var hull = _hulls!.Find(pick.Hull)!;
            passed = ExpectTheSlots(hull, Loadout.Starting(hull).Pick(pick.Slot, pick.Weapon).Slots);
        }

        return CheckTools.Report(passed, $"Picks {when}: each hull keeps its own weapons.");
    }

    private void PickHull(string hullId)
    {
        Panel()?.PickHull(hullId);
        _lastHull = hullId;
    }

    private LoadoutPanel? Panel()
    {
        return _router!.FindChild(LoadoutPanel.NodeName, true, false) as LoadoutPanel;
    }
}
