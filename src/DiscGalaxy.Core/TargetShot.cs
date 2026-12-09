namespace DiscGalaxy.Core;

/// <summary>A target after one step of its gun (<see cref="ITarget.Aimed"/>) and the round it fired in it, if any.</summary>
/// <param name="Direction">Unit vector of the gun's aim when it fired the round (<see cref="Muzzle.Direction"/>); zero when it did not fire.</param>
/// <param name="OpensBurst">True when the round is the first of its burst (<see cref="GunStep.OpensBurst"/>).</param>
public sealed record TargetShot(ITarget Target, Round? Round, Vec2 Direction = default, bool OpensBurst = false);
