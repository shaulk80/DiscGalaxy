namespace DiscGalaxy.Core;

/// <summary>A beam between two enemies on opposite sides of the ship (<see cref="Crossbeams"/>, decision 0057), warning or burning.</summary>
/// <param name="First">Index in <see cref="Fight.Targets"/> of the one listed first.</param>
/// <param name="Second">Index of its partner.</param>
/// <param name="Line">From the first one's center to its partner's.</param>
/// <param name="Warning">How far the warning has come, 0 to 1; 1 from the end of the warning to the end of the burn.</param>
/// <param name="Part">Its values.</param>
/// <param name="Cover">What lies in it: from where the first one's half meets an asteroid to where its partner's half does; null while it is clear.</param>
public readonly record struct Crossbeam(int First, int Second, Segment Line, double Warning, CrossbeamPart Part, Segment? Cover = null)
{
    /// <summary>True while it hurts a ship that touches it: the warning is over and no asteroid lies in it.</summary>
    public bool IsBurning => Warning >= 1 && Cover is null;
}
