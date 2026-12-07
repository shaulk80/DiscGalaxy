namespace DiscGalaxy.Game.Checks;

/// <summary>Pixel sizes from the data at hull size 1, which the spike check expects to grow by the picked size.</summary>
/// <param name="Ship">The ship's hull reach.</param>
/// <param name="Shield">The ship's shield radius.</param>
/// <param name="Gunship">The gunship's hull reach.</param>
/// <param name="FrontShield">The gunship's front shield radius.</param>
/// <param name="Drone">The largest practice drone's radius.</param>
public sealed record SpikeSizes(double Ship, double Shield, double Gunship, double FrontShield, double Drone);
