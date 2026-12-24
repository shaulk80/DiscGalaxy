namespace DiscGalaxy.Core;

/// <summary>A target after one step of its gun, mortar, launcher, mine layer or thrower (<see cref="ITarget.Aimed"/>) and the round, shell, missile, mine or branch it fired in it, if any.</summary>
/// <param name="Direction">Unit vector of the gun's aim when it fired the round (<see cref="Muzzle.Direction"/>), toward the shell's spot, or the missile's; zero when it did not fire and for a mine.</param>
/// <param name="OpensBurst">True when the round, shell, missile or mine is the first of its burst (<see cref="CycleStep.OpensBurst"/>).</param>
public sealed record TargetShot(ITarget Target, Round? Round, Vec2 Direction = default, bool OpensBurst = false)
{
    /// <summary>The shell its mortar lobbed in the step; null when it lobbed none.</summary>
    public MortarShell? Shell { get; init; }

    /// <summary>The missile its launcher launched in the step; null when it launched none.</summary>
    public HostileMissile? Missile { get; init; }

    /// <summary>The mine its layer laid in the step; null when it laid none.</summary>
    public HostileMine? Mine { get; init; }

    /// <summary>The branch its thrower threw in the step; null when it threw none.</summary>
    public HostileBranch? Branch { get; init; }
}
