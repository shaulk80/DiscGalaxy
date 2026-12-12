using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The middle of the session screen: the fight list by group (<see cref="FightListView"/>) beside what the picked
/// fight brings (<see cref="EnemyPreview"/>), then for each slot its key and a list of every weapon, set to the
/// loadout's pick. Choosing a fight reports its id, choosing a weapon the slot and the weapon's id;
/// <see cref="Setup"/> comes before the panel enters the tree.
/// </summary>
public partial class LoadoutPanel : VBoxContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "LoadoutPanel";

    private const int ColumnSeparation = 48;

    private readonly List<OptionButton> _pickers = [];

    private FightListView? _fightList;

    private EnemyPreview? _preview;

    private IReadOnlyList<WeaponParameters> _weapons = [];

    private Loadout _loadout = new([]);

    private IReadOnlyList<FightGroupPreview> _groups = [];

    private string? _fightId;

    /// <summary>A slot and the id of the weapon picked for it.</summary>
    public event Action<int, string>? SlotPicked;

    /// <summary>The id of the fight picked.</summary>
    public event Action<string>? FightPicked;

    /// <param name="groups">The fights to offer by group; empty when the fight data did not load, and then the list and preview are left out.</param>
    /// <param name="fightId">The fight picked so far.</param>
    public void Setup(IReadOnlyList<WeaponParameters> weapons, Loadout loadout, IReadOnlyList<FightGroupPreview> groups, string? fightId)
    {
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

        AddChild(CreateSlotRows());
    }

    /// <summary>Picks a weapon as the player would; the shell flow check uses it. An unknown slot or id is logged and changes nothing.</summary>
    public void Pick(int slot, string weaponId)
    {
        var index = IndexOf(weaponId);
        if (slot < 0 || slot >= _pickers.Count || index < 0)
        {
            GD.PushError($"Loadout: no slot {slot} or no weapon '{weaponId}' to pick.");
            return;
        }

        _pickers[slot].Selected = index;
        SlotPicked?.Invoke(slot, weaponId);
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

    private GridContainer CreateSlotRows()
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 16);
        for (var slot = 0; slot < _loadout.Slots.Count; slot++)
        {
            grid.AddChild(new Label { Text = ScreenTexts.SlotName(slot) });
            var picker = CreatePicker(slot);
            _pickers.Add(picker);
            grid.AddChild(picker);
        }

        return grid;
    }

    private OptionButton CreatePicker(int slot)
    {
        var picker = new OptionButton { CustomMinimumSize = new Vector2(200, 0) };
        foreach (var weapon in _weapons)
        {
            picker.AddItem(weapon.Name);
        }

        picker.Selected = Math.Max(0, IndexOf(_loadout.Slots[slot]));
        picker.ItemSelected += index => SlotPicked?.Invoke(slot, _weapons[(int)index].Id);
        return picker;
    }

    private int IndexOf(string weaponId)
    {
        return _weapons.Select(weapon => weapon.Id).ToList().IndexOf(weaponId);
    }
}
