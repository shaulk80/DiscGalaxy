using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The rows of the loadout screen: first the fight list (fights.json), set to the session's pick, then the M5 spike's
/// art style and hull size (<see cref="SpikeSettings"/>, which they set directly), then for each slot
/// its key and a list of every weapon, set to the loadout's pick. Choosing a fight reports its id, choosing a weapon
/// the slot and the weapon's id; <see cref="Setup"/> comes before the panel enters the tree.
/// </summary>
public partial class LoadoutPanel : GridContainer
{
    /// <summary>The node name, so the shell flow check can find the panel.</summary>
    public const string NodeName = "LoadoutPanel";

    private readonly List<OptionButton> _pickers = [];

    private IReadOnlyList<WeaponParameters> _weapons = [];

    private Loadout _loadout = new([]);

    private IReadOnlyList<FightPlan> _fights = [];

    private string? _fightId;

    private OptionButton? _fightPicker;

    /// <summary>A slot and the id of the weapon picked for it.</summary>
    public event Action<int, string>? SlotPicked;

    /// <summary>The id of the fight picked.</summary>
    public event Action<string>? FightPicked;

    /// <param name="fights">The fights to offer; empty when fights.json did not load, and then the row is left out.</param>
    /// <param name="fightId">The fight picked so far, or null for the first.</param>
    public void Setup(IReadOnlyList<WeaponParameters> weapons, Loadout loadout, IReadOnlyList<FightPlan> fights, string? fightId)
    {
        _weapons = weapons;
        _loadout = loadout;
        _fights = fights;
        _fightId = fightId;
    }

    public override void _Ready()
    {
        Name = NodeName;
        Columns = 2;
        AddThemeConstantOverride("h_separation", 16);
        if (_fights.Count > 0)
        {
            AddChild(new Label { Text = "Fight" });
            _fightPicker = CreateFightPicker();
            AddChild(_fightPicker);
        }

        AddSpikeRows();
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

    /// <summary>Picks a fight as the player would; the shell flow check uses it. An unknown id is logged and changes nothing.</summary>
    public void PickFight(string fightId)
    {
        var index = FightIndexOf(fightId);
        if (_fightPicker is null || index < 0)
        {
            GD.PushError($"Loadout: no fight '{fightId}' to pick.");
            return;
        }

        _fightPicker.Selected = index;
        FightPicked?.Invoke(fightId);
    }

    private OptionButton CreateFightPicker()
    {
        return CreateListPicker(_fights.Select(fight => fight.Name), FightIndexOf(_fightId), index => FightPicked?.Invoke(_fights[index].Id));
    }

    /// <summary>Spike of M5: the art style and the hull size for the next fights, kept in <see cref="SpikeSettings"/>.</summary>
    private void AddSpikeRows()
    {
        var styles = Enum.GetValues<SpikeStyle>();
        AddChild(new Label { Text = "Spike: style" });
        AddChild(CreateListPicker(styles.Select(style => style.ToString()), Array.IndexOf(styles, SpikeSettings.Style), index => SpikeSettings.Style = styles[index]));
        var sizes = SpikeSettings.HullSizes;
        AddChild(new Label { Text = "Spike: hull size" });
        AddChild(CreateListPicker(sizes.Select(size => $"{size:0.#}x"), sizes.ToList().IndexOf(SpikeSettings.HullSize), index => SpikeSettings.HullSize = sizes[index]));
    }

    private static OptionButton CreateListPicker(IEnumerable<string> items, int selected, Action<int> picked)
    {
        var picker = new OptionButton { CustomMinimumSize = new Vector2(200, 0) };
        foreach (var item in items)
        {
            picker.AddItem(item);
        }

        picker.Selected = Math.Max(0, selected);
        picker.ItemSelected += index => picked((int)index);
        return picker;
    }

    private int FightIndexOf(string? fightId)
    {
        return _fights.Select(fight => fight.Id).ToList().IndexOf(fightId ?? string.Empty);
    }

    private OptionButton CreatePicker(int slot)
    {
        return CreateListPicker(_weapons.Select(weapon => weapon.Name), IndexOf(_loadout.Slots[slot]), index => SlotPicked?.Invoke(slot, _weapons[index].Id));
    }

    private int IndexOf(string weaponId)
    {
        return _weapons.Select(weapon => weapon.Id).ToList().IndexOf(weaponId);
    }
}
