using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The fight list of the session screen: a tab per group, and below them the fights of one group at a time
/// (<see cref="FightPage"/>), so the list stays as large however many groups there are (decision 0055). A tab picks the
/// fight picked last in its group, or its first, so the picked fight is always on show. It is as wide for every group.
/// </summary>
public partial class FightListView : VBoxContainer
{
    /// <summary>The node name, so the loadout check can find the list.</summary>
    public const string NodeName = "FightListView";

    private const int Separation = 8;

    /// <summary>Two columns of fights (<see cref="FightPage.ButtonWidth"/>), and a little more for the tabs.</summary>
    private const float Width = 540;

    private readonly ButtonGroup _shownTab = new();

    private readonly ButtonGroup _pickedFight = new();

    private readonly Dictionary<FightGroup, Button> _tabs = [];

    private readonly Dictionary<FightGroup, FightPage> _pages = [];

    /// <summary>The fight each group's tab picks.</summary>
    private readonly Dictionary<FightGroup, FightPreview> _lastPicked = [];

    private IReadOnlyList<FightGroupPreview> _groups = [];

    private string? _fightId;

    /// <summary>Sets the fights to list; call it before the list enters the tree.</summary>
    /// <param name="fightId">The fight picked so far; its group is on show and its button starts pressed.</param>
    public void Setup(IReadOnlyList<FightGroupPreview> groups, string? fightId)
    {
        _groups = groups;
        _fightId = fightId;
    }

    /// <summary>The fight picked, by its own button or by its group's tab.</summary>
    public event Action<FightPreview>? FightPicked;

    /// <summary>The tab of each group; read by the loadout checks.</summary>
    public IReadOnlyDictionary<FightGroup, Button> Tabs => _tabs;

    /// <summary>The fights of each group; read by the loadout checks.</summary>
    public IReadOnlyDictionary<FightGroup, FightPage> Pages => _pages;

    public override void _Ready()
    {
        Name = NodeName;
        CustomMinimumSize = new Vector2(Width, 0);
        AddThemeConstantOverride("separation", Separation);
        var tabs = new HBoxContainer();
        AddChild(tabs);
        foreach (var group in _groups)
        {
            tabs.AddChild(CreateTab(group));
            AddChild(CreatePage(group));
        }

        if ((Find(_fightId) ?? _groups.SelectMany(group => group.Fights).FirstOrDefault()) is { } picked)
        {
            Show(picked);
        }
    }

    /// <summary>Picks the fight as the player would; false, and nothing changes, for an id the list does not have.</summary>
    public bool Pick(string fightId)
    {
        if (Find(fightId) is not { } preview)
        {
            return false;
        }

        OnPicked(preview);
        return true;
    }

    private Button CreateTab(FightGroupPreview group)
    {
        _lastPicked[group.Group] = group.Fights[0];
        var tab = new PickButton();
        tab.Setup(ScreenTexts.GroupName(group.Group), _shownTab, [FightIcons.Of(group.Group)], iconsFirst: true);
        tab.Pressed += () => OnPicked(_lastPicked[group.Group]);
        _tabs[group.Group] = tab;
        return tab;
    }

    private FightPage CreatePage(FightGroupPreview group)
    {
        var page = new FightPage();
        page.Setup(group.Fights, _pickedFight, _fightId);
        page.FightPicked += OnPicked;
        _pages[group.Group] = page;
        return page;
    }

    private void OnPicked(FightPreview preview)
    {
        Show(preview);
        FightPicked?.Invoke(preview);
    }

    /// <summary>Shows the fight's group with the fight picked; reports nothing.</summary>
    private void Show(FightPreview preview)
    {
        var shown = preview.Fight.Group;
        _lastPicked[shown] = preview;
        _tabs[shown].ButtonPressed = true;
        _pages[shown].Press(preview.Fight.Id);
        foreach (var (group, page) in _pages)
        {
            page.Visible = group == shown;
        }
    }

    private FightPreview? Find(string? fightId)
    {
        return _groups.SelectMany(group => group.Fights).FirstOrDefault(preview => preview.Fight.Id == fightId);
    }
}
