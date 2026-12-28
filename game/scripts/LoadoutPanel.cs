using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The middle of the session screen: the fight list, a group at a time (<see cref="FightListView"/>) beside what the picked
/// fight brings (<see cref="EnemyPreview"/>, where the player also sets the custom fight's enemies), a card per hull (<see cref="HullCards"/>), then the picked hull's slots
/// (<see cref="SlotRows"/>) beside the difficulty (<see cref="DifficultyRow"/>) and under it the arena (<see cref="ArenaRow"/>). Choosing a fight reports its id,
/// choosing a difficulty its level, choosing an arena its id; choosing a hull or a weapon reports the new hangar, in
/// which each hull keeps the weapons picked for it (<see cref="Hangar"/>). <see cref="Setup"/> comes before the panel
/// enters the tree.
/// </summary>
public partial class LoadoutPanel : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "LoadoutPanel";

    /// <summary>The slot rows' node name, so the loadout check can find them.</summary>
    public const string SlotRowsName = "SlotRows";

    private const int ColumnSeparation = 40;

    /// <summary>Pixels between the fights, the hulls and the slots.</summary>
    private const int RowSeparation = 12;

    /// <summary>Room for a group's fights and for ten kinds in the preview, so what is below stays in place whatever fight is picked.</summary>
    private const float FightRowHeight = 278;

    private FightListView? _fightList;

    private EnemyPreview? _preview;

    private HullCards? _hullCards;

    private SlotRows? _slotRows;

    /// <summary>The slots on the left, the difficulty and the arena on the right.</summary>
    private HBoxContainer? _bottomRow;

    private HullCatalog? _hulls;

    private WeaponCatalog? _weapons;

    private Hangar? _hangar;

    private FightOffer _offer = FightOffer.None;

    private string? _fightId;

    private Lineup? _lineup;

    private Difficulty _difficulty;

    private string? _arenaId;

    /// <summary>The hangar after a hull or a weapon was picked.</summary>
    public event Action<Hangar>? HangarChanged;

    /// <summary>The id of the fight picked.</summary>
    public event Action<string>? FightPicked;

    /// <summary>The custom fight's enemies after the player changed them.</summary>
    public event Action<Lineup>? LineupChanged;

    /// <summary>The difficulty level picked.</summary>
    public event Action<Difficulty>? DifficultyPicked;

    /// <summary>The id of the arena picked.</summary>
    public event Action<string>? ArenaPicked;

    /// <param name="hangar">The hull picked so far and the weapons picked for each hull.</param>
    /// <param name="offer">The fights and arenas to offer; <see cref="FightOffer.None"/> when the fight data did not load, and then the list, the preview and the arenas are left out.</param>
    /// <param name="fightId">The fight picked so far.</param>
    /// <param name="lineup">The enemies picked for the custom fight so far; null without one.</param>
    /// <param name="difficulty">The difficulty picked so far.</param>
    /// <param name="arenaId">The arena picked so far; null for the first.</param>
    public void Setup(HullCatalog hulls, WeaponCatalog weapons, Hangar hangar, FightOffer offer, string? fightId, Lineup? lineup, Difficulty difficulty, string? arenaId)
    {
        _hulls = hulls;
        _weapons = weapons;
        _hangar = hangar;
        _offer = offer;
        _fightId = fightId;
        _lineup = lineup;
        _difficulty = difficulty;
        _arenaId = arenaId;
    }

    public override void _Ready()
    {
        Name = NodeName;
        AddThemeConstantOverride("separation", RowSeparation);
        if ((_offer.Find(_fightId) ?? _offer.First) is { } picked)
        {
            AddChild(CreateFightRow(picked));
        }

        if (_hulls is not null && _hangar is not null)
        {
            _hullCards = new HullCards();
            _hullCards.Setup(_hulls.Hulls, _hangar.Picked);
            _hullCards.HullPicked += OnHullPicked;
            AddChild(_hullCards);
        }

        AddChild(CreateBottomRow());
        ShowSlots();
    }

    /// <summary>Picks a hull as the player would; the loadout check uses it. An unknown id is logged and changes nothing.</summary>
    public void PickHull(string hullId)
    {
        if (_hullCards is null || !_hullCards.Pick(hullId))
        {
            GD.PushError($"Loadout: no hull '{hullId}' to pick.");
        }
    }

    /// <summary>Picks a weapon as the player would; the shell flow check uses it. An unknown slot, or a weapon that does not fit it, is logged and changes nothing.</summary>
    public void Pick(int slot, string weaponId)
    {
        if (_slotRows is null || !_slotRows.Pick(slot, weaponId))
        {
            GD.PushError($"Loadout: no slot {slot} or no weapon '{weaponId}' that fits it to pick.");
        }
    }

    /// <summary>Picks a fight as the player would; the shell flow check uses it. An unknown id is logged and changes nothing.</summary>
    public void PickFight(string fightId)
    {
        if (_fightList is null || !_fightList.Pick(fightId))
        {
            GD.PushError($"Loadout: no fight '{fightId}' to pick.");
        }
    }

    private HBoxContainer CreateFightRow(FightPreview picked)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, FightRowHeight) };
        row.AddThemeConstantOverride("separation", ColumnSeparation);
        _fightList = new FightListView();
        _fightList.Setup(_offer.Groups, _fightId);
        _fightList.FightPicked += OnFightPicked;
        _preview = new EnemyPreview();
        _preview.Setup(_lineup, _offer.RandomBudget);
        _preview.LineupChanged += lineup => LineupChanged?.Invoke(lineup);
        _preview.Show(picked);
        row.AddChild(_fightList);
        row.AddChild(_preview);
        return row;
    }

    /// <summary>The row of the slots (<see cref="ShowSlots"/> adds them) and, at its right end, the difficulty above the arena.</summary>
    private HBoxContainer CreateBottomRow()
    {
        _bottomRow = new HBoxContainer();
        var choices = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkEnd | SizeFlags.Expand };
        _bottomRow.AddChild(choices);
        choices.AddChild(CreateDifficultyRow());
        if (_offer.Arenas.Count > 0)
        {
            choices.AddChild(CreateArenaRow());
        }

        return _bottomRow;
    }

    private DifficultyRow CreateDifficultyRow()
    {
        var row = new DifficultyRow();
        row.Setup(_difficulty);
        row.DifficultyPicked += picked => DifficultyPicked?.Invoke(picked);
        return row;
    }

    private ArenaRow CreateArenaRow()
    {
        var row = new ArenaRow();
        row.Setup(_offer.Arenas, _arenaId);
        row.ArenaPicked += picked => ArenaPicked?.Invoke(picked);
        return row;
    }

    private void OnFightPicked(FightPreview preview)
    {
        _preview?.Show(preview);
        FightPicked?.Invoke(preview.Fight.Id);
    }

    private void OnHullPicked(string hullId)
    {
        var picked = _hangar?.PickHull(hullId);
        if (picked?.Value is null)
        {
            GD.PushError($"Loadout: {picked?.Error ?? "no hangar to pick a hull in"}.");
            return;
        }

        ChangeHangar(picked.Value);
        ShowSlots();
    }

    private void OnWeaponPicked(int slot, string weaponId)
    {
        if (_hangar is not null)
        {
            ChangeHangar(_hangar.Pick(slot, weaponId));
        }
    }

    private void ChangeHangar(Hangar hangar)
    {
        _hangar = hangar;
        HangarChanged?.Invoke(hangar);
    }

    /// <summary>Puts the slots of the picked hull at the left of the bottom row, in place of those shown before.</summary>
    private void ShowSlots()
    {
        if (_slotRows is not null)
        {
            // Out of the tree at once, so the new rows take the name while the old ones wait to be freed.
            _bottomRow?.RemoveChild(_slotRows);
            _slotRows.QueueFree();
            _slotRows = null;
        }

        var loadout = _hangar?.Current;
        var hull = loadout is null ? null : _hulls?.Find(loadout.Hull);
        if (hull is null || _weapons is null || loadout is null)
        {
            GD.PushError($"Loadout: no hull '{loadout?.Hull}' or no weapon data to show the slots.");
            return;
        }

        _slotRows = new SlotRows { Name = SlotRowsName };
        _slotRows.Setup(hull, _weapons, loadout);
        _slotRows.WeaponPicked += OnWeaponPicked;
        _bottomRow?.AddChild(_slotRows);
        _bottomRow?.MoveChild(_slotRows, 0);
    }
}
