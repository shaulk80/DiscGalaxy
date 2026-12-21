namespace DiscGalaxy.Core;

/// <summary>A target after one step of its gun or mortar (<see cref="ITarget.Aimed"/>) and the round it fired or the shell it lobbed in it, if any.</summary>
/// <param name="Direction">Unit vector of the gun's aim when it fired the round (<see cref="Muzzle.Direction"/>), or toward the shell's spot; zero when it did not fire.</param>
/// <param name="OpensBurst">True when the round or shell is the first of its burst (<see cref="CycleStep.OpensBurst"/>).</param>
public sealed record TargetShot(ITarget Target, Round? Round, Vec2 Direction = default, bool OpensBurst = false)
{
    /// <summary>The shell its mortar lobbed in the step; null when it lobbed none.</summary>
    public MortarShell? Shell { get; init; }
}
