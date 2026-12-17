namespace DiscGalaxy.Game.Checks;

/// <summary>A pick the loadout check makes: a weapon, by id, for a slot (from 0) of a hull, by id.</summary>
public sealed record LoadoutCheckPick(string Hull, int Slot, string Weapon);
