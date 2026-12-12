using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The flash of a pickup the ship just took (<see cref="PickupArt.DrawFlash"/>).</summary>
/// <param name="Age">Seconds since it was taken.</param>
public sealed record PickupFlash(Vector2 Position, float Radius, PickupKind Kind, double Age)
{
    /// <summary>0 when taken, 1 when the flash is gone.</summary>
    public float Progress => (float)(Age / PickupArt.FlashSeconds);
}
