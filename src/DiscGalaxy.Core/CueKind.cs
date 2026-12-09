namespace DiscGalaxy.Core;

/// <summary>What a fight step started or ended, besides the shots and hits it reports on their own (<see cref="FightCue"/>).</summary>
public enum CueKind
{
    /// <summary>The ship's beam began to burn in this step.</summary>
    BeamStart,

    /// <summary>The ship's beam burned in the last step and not in this one: the button was released, the bar ran dry, or the fight was decided.</summary>
    BeamStop,

    /// <summary>A target began its signal before an attack: a gun's wind-up, or a raider's signal before its rush.</summary>
    WindUp,

    /// <summary>A target's gun fired the first round of its burst.</summary>
    Burst,
}
