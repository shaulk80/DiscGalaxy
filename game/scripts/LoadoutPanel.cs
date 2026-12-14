using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The middle of the session screen: the fight list by group (<see cref="FightListView"/>) beside what the picked
/// fight brings (<see cref="EnemyPreview"/>), a hull picker when there is more than one hull, then the hull's slots
/// (<see cref="SlotRows"/>). Choosing a fight reports its id; choosing a hull or a weapon reports the new loadout (a
/// new hull starts with its starting weapons). <see cref="Setup"/> comes before the panel enters the tree.
/// </summary>
public partial class LoadoutPanel : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "LoadoutPanel";

    /// <summary>The hull picker's node name, so the shell flow check can find it.</summary>
    public const string HullPickerName = "HullPicker";

    private const int ColumnSeparation = 48;

    private FightListView? _fightList;

    private EnemyPreview? _preview;

    private SlotRows? _slotRows;

    private HullCatalog? _hulls;

    private WeaponCatalog? _weapons;

    private Loadout? _loadout;

    private IReadOnlyList<FightGroupPreview> _groups = [];

    private string? _fightId;

    /// <summary>The loadout after a hull or a weapon was picked.</summary>
    public event Action<Loadout>? LoadoutChanged;

    /// <summary>The id of the fight picked.</summary>
    public event Action<string>? FightPicked;

    /// <param name="loadout">The hull and weapons picked so far.</param>
    /// <param name="groups">The fights to offer by group; empty when the fight data did not load, and then the list and preview are left out.</param>
    /// <param name="fightId">The fight picked so far.</param>
    public void Setup(HullCatalog hulls, WeaponCatalog weapons, Loadout loadout, IReadOnlyList<FightGroupPreview> groups, string? fightId)
    {
        _hulls = hulls;
        _weapons = weapons;
        _loadout = loadout;
        _groups = groups;
        _fightId = fightId;
    }

    public override void _Ready()
    {
        Name = NodeName;
        AddThemeConstantOverride("separation", 24);
        if (_groups.Count > 0)
        {
            AddChild(CreateFightRow());
        }

        if (_hulls is { Hulls.Count: > 1 })
        {
            AddChild(CreateHullPicker(_hulls));
        }

        ShowSlots();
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

    private HBoxContainer CreateFightRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", ColumnSeparation);
        _fightList = new FightListView();
        _fightList.Setup(_groups, _fightId);
        _fightList.FightPicked += OnFightPicked;
        _preview = new EnemyPreview();
        var fights = _groups.SelectMany(group => group.Fights).ToList();
        _preview.Show(fights.FirstOrDefault(preview => preview.Fight.Id == _fightId) ?? fights[0]);
        row.AddChild(_fightList);
        row.AddChild(_preview);
        return row;
    }

    private void OnFightPicked(FightPreview preview)
    {
        _preview?.Show(preview);
        FightPicked?.Invoke(preview.Fight.Id);
    }

    private OptionButton CreateHullPicker(HullCatalog hulls)
    {
        var picker = new OptionButton { Name = HullPickerName, CustomMinimumSize = new Vector2(200, 0) };
        foreach (var hull in hulls.Hulls)
        {
            picker.AddItem(hull.Name);
        }

        var picked = hulls.Hulls.Select(hull => hull.Id).ToList().IndexOf(_loadout?.Hull ?? string.Empty);
        picker.Selected = Math.Max(0, picked);
        picker.ItemSelected += index => OnHullPicked(hulls.Hulls[(int)index]);
        return picker;
    }

    private void OnHullPicked(ShipParameters hull)
    {
        _loadout = Loadout.Starting(hull);
        ShowSlots();
        LoadoutChanged?.Invoke(_loadout);
    }

    private void OnWeaponPicked(int slot, string weaponId)
    {
        _loadout = _loadout?.Pick(slot, weaponId);
        if (_loadout is not null)
        {
            LoadoutChanged?.Invoke(_loadout);
        }
    }

    /// <summary>Puts the slots of the loadout's hull at the bottom, in place of those shown before.</summary>
    private void ShowSlots()
    {
        _slotRows?.QueueFree();
        _slotRows = null;
        var hull = _loadout is null ? null : _hulls?.Find(_loadout.Hull);
        if (hull is null || _weapons is null || _loadout is null)
        {
            GD.PushError($"Loadout: no hull '{_loadout?.Hull}' or no weapon data to show the slots.");
            return;
        }

        _slotRows = new SlotRows();
        _slotRows.Setup(hull, _weapons, _loadout);
        _slotRows.WeaponPicked += OnWeaponPicked;
        AddChild(_slotRows);
    }
}
