using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The slot rows of the loadout screen: for each slot its key and a list of every weapon, set to the loadout's
/// pick. Choosing a weapon reports the slot and the weapon's id; <see cref="Setup"/> comes before the panel enters the tree.
/// </summary>
public partial class LoadoutPanel : GridContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "LoadoutPanel";

    private readonly List<OptionButton> _pickers = [];

    private IReadOnlyList<WeaponParameters> _weapons = [];

    private Loadout _loadout = new([]);

    /// <summary>A slot and the id of the weapon picked for it.</summary>
    public event Action<int, string>? SlotPicked;

    public void Setup(IReadOnlyList<WeaponParameters> weapons, Loadout loadout)
    {
        _weapons = weapons;
        _loadout = loadout;
    }

    public override void _Ready()
    {
        Name = NodeName;
        Columns = 2;
        AddThemeConstantOverride("h_separation", 16);
        for (var slot = 0; slot < _loadout.Slots.Count; slot++)
        {
            AddChild(new Label { Text = $"Slot {slot + 1} (key {slot + 1})" });
            var picker = CreatePicker(slot);
            _pickers.Add(picker);
            AddChild(picker);
        }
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

    private OptionButton CreatePicker(int slot)
    {
        var picker = new OptionButton { CustomMinimumSize = new Vector2(200, 0) };
        foreach (var weapon in _weapons)
        {
            picker.AddItem(weapon.Name);
        }

        picker.Selected = IndexOf(_loadout.Slots[slot]);
        picker.ItemSelected += index => SlotPicked?.Invoke(slot, _weapons[(int)index].Id);
        return picker;
    }

    private int IndexOf(string weaponId)
    {
        return _weapons.Select(weapon => weapon.Id).ToList().IndexOf(weaponId);
    }
}
