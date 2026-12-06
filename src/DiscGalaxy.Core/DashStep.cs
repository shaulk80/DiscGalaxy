namespace DiscGalaxy.Core;

/// <summary>
/// The dash after one step (<see cref="Dash.Step"/>), the energy bar after paying for it, and the direction of a
/// dash that started in this step, or <see cref="DashDirection.None"/>, for <see cref="ShipMotion.Kick"/>.
/// </summary>
public readonly record struct DashStep(Dash Dash, EnergyBar Energy, DashDirection Started);
