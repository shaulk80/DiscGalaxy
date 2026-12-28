using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the loadout screen's room (M11 task 1, decision 0055), run headless by scripts/build.ps1: shows the
/// session screen with as much as it has room for, ten kinds of enemy (those of data/enemies; with fewer, some repeated under other ids)
/// twelve fights in a group and four arenas. The full group, the random and the custom fight are picked in turn: every button and the
/// preview must lie inside the view, both drawn fights must show ten kinds, and nothing below the fights may move.
/// Exits with code 0 when every step passed, 1 otherwise.
/// Run in a window with "-- --shots=&lt;folder&gt;", it saves the screen as room-&lt;fight&gt;.png.
/// Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class LoadoutRoomCheck : Node
{
    private const int Kinds = 10;

    private const int FightsInAGroup = 12;

    /// <summary>The longest name of a fight in fights.json.</summary>
    private const string LongestName = "Brakk renegade gunship";

    /// <summary>The names of the four arenas planned for M12, as the arena row shows them.</summary>
    private static readonly string[] ArenaNames = ["Asteroid field", "Debris field", "Planet", "Star"];

    private const string FirstFight = "fight-1";

    private const string RandomId = "random";

    private const string CustomId = "custom";

    private const int FramesBetweenSteps = 3;

    private SubViewport? _screen;

    private LoadoutPanel? _panel;

    public override async void _Ready()
    {
        var passed = await RunSteps();
        GD.Print(passed ? "Loadout room check passed." : "Loadout room check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps()
    {
        var hulls = DataFiles.LoadHulls();
        var weapons = DataFiles.LoadWeapons();
        var enemies = DataFiles.LoadEnemies();
        var arena = DataFiles.LoadArena();
        var loaded = hulls.Value is not null && weapons.Value is not null && enemies.Value is not null && arena.Value is not null;
        if (!CheckTools.Report(loaded, $"Data loads ({hulls.Error ?? weapons.Error ?? enemies.Error ?? arena.Error ?? "ok"})."))
        {
            return false;
        }

        var kinds = ManyKinds(enemies.Value!);
        var offer = ManyFights(kinds, arena.Value!);
        _screen = CheckTools.AddGameViewport(this);
        _panel = new LoadoutPanel();
        _panel.Setup(hulls.Value!, weapons.Value!, Hangar.Starting(hulls.Value!), offer, null, offer.StartingLineup, Difficulty.Easy, null);
        var menu = new MenuScreen();
        menu.Setup(ScreenTexts.MenuFor(new FlowState(Screen.Loadout, null)), _panel);
        _screen.AddChild(menu);
        await CheckTools.WaitFrames(this, FramesBetweenSteps);
        var below = Below();
        foreach (var fightId in offer.Groups.SelectMany(group => group.Fights).Select(preview => preview.Fight.Id).Where(id => id is FirstFight or RandomId or CustomId))
        {
            _panel.PickFight(fightId);
            await CheckTools.WaitFrames(this, FramesBetweenSteps);
            CheckTools.SaveShot(_screen, $"room-{fightId}");
            if (!ExpectRoom(fightId, below))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The kinds of the game, then the first ones again under other ids and drawn plain, until there are ten.</summary>
    private static EnemyCatalog ManyKinds(EnemyCatalog enemies)
    {
        var known = enemies.Enemies;
        var added = Enumerable.Range(0, Kinds - known.Count).Select(index => known[index % known.Count] with { Id = $"added-{index}" });
        return new EnemyCatalog([.. known, .. added]);
    }

    /// <summary>A group of twelve fights with one enemy each, a random fight and a custom one with every kind. They are not flown, so their starts do not matter.</summary>
    private static FightOffer ManyFights(EnemyCatalog enemies, ArenaLayout arena)
    {
        var ids = enemies.Enemies.Select(kind => kind.Id).ToList();
        var fights = Enumerable.Range(1, FightsInAGroup)
            .Select(number => new FightPlan($"fight-{number}", LongestName, Enemies: [new EnemyPlacement(ids[number % ids.Count], 0, 0)]));
        var random = new FightPlan(RandomId, "Random mix", Random: new RandomFight(11, 1200, 2000, 800, 100, [.. ids.Select(id => new RandomKind(id, 2))]));
        var custom = new FightPlan(CustomId, "Custom", Custom: new CustomFight(8, 1200, 2000, 800, [.. ids.Select(id => new CustomKind(id, 2, 0, 100))]));
        var groups = new List<FightGroupPreview>
        {
            new(FightGroup.SingleEnemy, [.. fights.Select(Preview)]),
            new(FightGroup.Random, [Preview(random), Preview(custom)]),
        };
        return new FightOffer(groups, custom.Custom!.StartingLineup(enemies), random.Random!.Budget, [.. ArenaNames.Select((name, index) => arena with { Id = $"arena-{index}", Name = name })]);

        FightPreview Preview(FightPlan fight)
        {
            return new FightPreview(fight, fight.Roster(arena, enemies));
        }
    }

    private bool ExpectRoom(string fightId, IReadOnlyList<Rect2> below)
    {
        var view = new Rect2(Vector2.Zero, _screen!.Size);
        var preview = _panel!.FindChild(EnemyPreview.NodeName, true, false) as EnemyPreview;
        var kinds = preview?.Shown.Count ?? 0;
        var buttons = _screen.FindChildren("*", nameof(BaseButton), true, false).OfType<BaseButton>().Where(button => button.IsVisibleInTree()).ToList();
        var outside = buttons.Count(button => !view.Encloses(button.GetGlobalRect()));
        var fits = preview is not null && view.Encloses(preview.GetGlobalRect()) && outside == 0;
        var stays = Below().SequenceEqual(below);
        var counted = fightId == FirstFight ? kinds == 1 : kinds == Kinds;
        return CheckTools.Report(fits && stays && counted, $"Room {fightId}: {kinds} kinds, the preview at {preview?.GetGlobalRect()}, {buttons.Count} buttons, {outside} outside the view, those below stay: {stays}.");
    }

    /// <summary>Where the hull cards are, which lie right below the fights.</summary>
    private List<Rect2> Below()
    {
        return _panel!.FindChild(HullCards.NodeName, true, false) is HullCards shown ? [.. shown.Cards.Select(card => card.GetGlobalRect())] : [];
    }
}
