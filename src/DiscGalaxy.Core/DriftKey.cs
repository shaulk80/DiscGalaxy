namespace DiscGalaxy.Core;

/// <summary>
/// Turns the drift key into drifting or not (decision 0065): the ship drifts while the key is held, or, as a toggle,
/// each press starts or ends the drift.
/// </summary>
/// <param name="On">The ship drifts: flight assist is off.</param>
/// <param name="Held">The key was down in the last step, so a held key counts as one press.</param>
public readonly record struct DriftKey(bool On, bool Held)
{
    /// <summary>Flight assist on, the key up: how every fight starts.</summary>
    public static DriftKey Released => default;

    /// <param name="held">The key is down now.</param>
    /// <param name="toggles">The player set drift to a toggle (<see cref="PlayerSettings.DriftToggle"/>).</param>
    public DriftKey Step(bool held, bool toggles)
    {
        if (!toggles)
        {
            return new DriftKey(held, held);
        }

        var pressed = held && !Held;
        return new DriftKey(pressed ? !On : On, held);
    }
}
