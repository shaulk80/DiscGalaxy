namespace DiscGalaxy.Core;

/// <summary>
/// The timing of a weapon of the targets that warns before it fires: a wind-up, a burst of shots, a cooldown
/// (<see cref="GunState"/>). Shared by guns (<see cref="GunParameters"/>), mortars (<see cref="MortarParameters"/>),
/// launchers (<see cref="LauncherParameters"/>), mine layers (<see cref="LayerParameters"/>) and throwers (<see cref="ThrowerParameters"/>).
/// </summary>
public interface IFiringCycle
{
    /// <summary>Seconds from the start of the wind-up to the first shot.</summary>
    double WindUp { get; }

    /// <summary>Seconds after the last shot of a burst before the next wind-up can start.</summary>
    double Cooldown { get; }

    /// <summary>Shots in a burst, at least 1.</summary>
    int Shots { get; }

    /// <summary>Seconds between the shots of a burst.</summary>
    double ShotInterval { get; }

    /// <summary>The id in game/data/sounds.json of the sound each shot makes; null for the sound of its kind and weight (<see cref="FightSounds"/>).</summary>
    string? Sound => null;

    /// <summary>The id of the sound its wind-up makes; null for the sound of its weight.</summary>
    string? WindUpSound => null;

    /// <summary>The middle of its mouth in the hull's frame, for a weapon that fires out of the hull; null for the hull's center.</summary>
    HullPoint? Muzzle => null;
}
