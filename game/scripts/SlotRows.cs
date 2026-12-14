using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The session screen's weapon slots of one hull: for each slot its key and a list of the weapons that fit its mount
/// (<see cref="WeaponCatalog.Fitting"/>), set to the loadout's pick. Choosing a weapon reports the slot and the
/// weapon's id; <see cref="Setup"/> comes before the rows enter the tree.
/// </summary>
public partial class SlotRows : GridContainer
{
    private readonly List<OptionButton> _pickers = [];

    private readonly List<IReadOnlyList<WeaponParameters>> _choices = [];

    private ShipParameters? _hull;

    private WeaponCatalog? _catalog;

    private Loadout? _loadout;

    /// <summary>A slot and the id of the weapon picked for it.</summary>
    public event Action<int, string>? WeaponPicked;

    /// <param name="hull">The hull whose slots are shown.</param>
    /// <param name="loadout">The weapons picked so far for that hull.</param>
    public void Setup(ShipParameters hull, WeaponCatalog catalog, Loadout loadout)
    {
        _hull = hull;
        _catalog = catalog;
        _loadout = loadout;
    }

    public override void _Ready()
    {
        Columns = 2;
        AddThemeConstantOverride("h_separation", 16);
        if (_hull is null || _catalog is null || _loadout is null)
        {
            return;
        }

        for (var slot = 0; slot < _hull.Slots.Count; slot++)
        {
            AddChild(new Label { Text = ScreenTexts.SlotName(slot) });
            _choices.Add(_catalog.Fitting(_hull.Slots[slot].Mount));
            var picker = CreatePicker(slot);
            _pickers.Add(picker);
            AddChild(picker);
        }
    }

    /// <summary>Picks a weapon as the player would; false when the slot is not there or the weapon does not fit it.</summary>
    public bool Pick(int slot, string weaponId)
    {
        var index = slot >= 0 && slot < _pickers.Count ? IndexOf(slot, weaponId) : -1;
        if (index < 0)
        {
            return false;
        }

        _pickers[slot].Selected = index;
        WeaponPicked?.Invoke(slot, weaponId);
        return true;
    }

    private OptionButton CreatePicker(int slot)
    {
        var picker = new OptionButton { CustomMinimumSize = new Vector2(200, 0) };
        foreach (var weapon in _choices[slot])
        {
            picker.AddItem(weapon.Name);
        }

        var picked = _loadout is not null && slot < _loadout.Slots.Count ? _loadout.Slots[slot] : string.Empty;
        picker.Selected = Math.Max(0, IndexOf(slot, picked));
        picker.ItemSelected += index => WeaponPicked?.Invoke(slot, _choices[slot][(int)index].Id);
        return picker;
    }

    private int IndexOf(int slot, string weaponId)
    {
        return _choices[slot].Select(weapon => weapon.Id).ToList().IndexOf(weaponId);
    }
}
