namespace DiscGalaxy.Core;

/// <summary>A beam fired in one step (<see cref="Gunnery.Fire"/>), before it meets anything (<see cref="BeamStrike"/>).</summary>
/// <param name="Ray">From its slot's gun pod along the slot's aim, as long as the beam's range: the middle of a wide beam's strip.</param>
/// <param name="Damage">Hull points it takes in this step from each target it touches: a held beam's share of the step, or a pulse's whole.</param>
/// <param name="Width">Pixels across its strip (<see cref="BeamParameters.Width"/>); 0 for a ray that stops at the first target.</param>
/// <param name="Loop">
/// The id of the sound that loops while a held beam burns (<see cref="WeaponParameters.Sound"/>); null for a pulse,
/// which sounds as a shot (<see cref="FiredShot"/>).
/// </param>
public readonly record struct BeamShot(Segment Ray, double Damage, double Width = 0, string? Loop = FightSounds.Beam)
{
    public bool IsPulse => Loop is null;
}
