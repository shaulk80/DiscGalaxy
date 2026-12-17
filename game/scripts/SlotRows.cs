using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The session screen's weapon slots of one hull, side by side: for each slot its key and mount (turret or fixed) above
/// a list of the weapons that can go in it (<see cref="WeaponCatalog.Fitting"/>), set to the loadout's pick. Choosing a
/// weapon reports the slot and the weapon's id; <see cref="Setup"/> comes before the rows enter the tree.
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
        AddThemeConstantOverride("h_separation", 16);
        if (_hull is null || _catalog is null || _loadout is null)
        {
            return;
        }

        // The grid fills row by row: the slots' names first, then their lists below them.
        Columns = _hull.Slots.Count;
        for (var slot = 0; slot < _hull.Slots.Count; slot++)
        {
            AddChild(new Label { Text = ScreenTexts.SlotName(slot, _hull.Slots[slot].Mount) });
            _choices.Add(_catalog.Fitting(_hull, slot));
        }

        for (var slot = 0; slot < _hull.Slots.Count; slot++)
        {
            var picker = CreatePicker(slot);
            _pickers.Add(picker);
            AddChild(picker);
        }
    }

    /// <summary>The names a slot's list offers, top to bottom; empty for a slot that is not there. Read by the loadout check.</summary>
    public IReadOnlyList<string> Offered(int slot)
    {
        if (slot < 0 || slot >= _pickers.Count)
        {
            return [];
        }

        var picker = _pickers[slot];
        return [.. Enumerable.Range(0, picker.ItemCount).Select(picker.GetItemText)];
    }

    /// <summary>The name a slot's list shows as picked; empty for a slot that is not there. Read by the loadout check.</summary>
    public string Shown(int slot)
    {
        return slot >= 0 && slot < _pickers.Count ? _pickers[slot].Text : string.Empty;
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
