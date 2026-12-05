using System;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The weapon keys of the brief: 1 to 4 select one slot, Alt with 1 to 4 adds a slot to the firing set or removes
/// it. Physical keys, so they stay in place on any keyboard language.
/// </summary>
public static class WeaponKeys
{
    private static readonly Key[] SlotKeys = [Key.Key1, Key.Key2, Key.Key3, Key.Key4];

    /// <summary>The slot a key stands for, 0 for key 1; null for any other key.</summary>
    public static int? SlotOf(Key physicalKey)
    {
        var slot = Array.IndexOf(SlotKeys, physicalKey);
        return slot >= 0 ? slot : null;
    }
}
