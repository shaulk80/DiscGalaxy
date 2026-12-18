namespace DiscGalaxy.Core;

/// <summary>How an enemy's phase stands after a step (<see cref="IPhasePart.Outcome"/>); it decides which phase follows (<see cref="PhaseRunner"/>).</summary>
public enum PhaseOutcome
{
    /// <summary>The phase goes on.</summary>
    Going,

    /// <summary>It did what it was for; the phase named by <see cref="EnemyPhase.OnSuccess"/> follows.</summary>
    Success,

    /// <summary>It ended without that; the phase named by <see cref="EnemyPhase.OnMiss"/> follows.</summary>
    Miss,
}
