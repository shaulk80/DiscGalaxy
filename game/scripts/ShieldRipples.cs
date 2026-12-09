using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The ripples of hits on shields for a moment, the player's ring (<see cref="ShipNode"/>) or the enemies' front
/// shields (<see cref="HitEffects"/>): each where it struck, in the owner's frame. Only drawing.
/// </summary>
public sealed class ShieldRipples
{
    /// <summary>Seconds a ripple runs along the shield and fades.</summary>
    public const double Seconds = 0.45;

    private List<ShieldRipple> _ripples = [];

    public IReadOnlyList<ShieldRipple> All => _ripples;

    public bool IsEmpty => _ripples.Count == 0;

    /// <param name="owner">Index of the target whose shield was struck; null for the player's ship.</param>
    /// <param name="center">The owner's center.</param>
    /// <param name="heading">Radians the owner points along.</param>
    /// <param name="struck">Where the hit met the shield.</param>
    public void Add(int? owner, Vector2 center, float heading, Vector2 struck)
    {
        var angle = Mathf.AngleDifference(heading, (struck - center).Angle());
        _ripples.Add(new ShieldRipple(owner, angle, 0, Seconds));
    }

    /// <summary>The ripples on one owner's shield.</summary>
    public IEnumerable<ShieldRipple> On(int? owner)
    {
        return _ripples.Where(ripple => ripple.Owner == owner);
    }

    public void Advance(double delta)
    {
        _ripples = [.. _ripples.Select(ripple => ripple with { Age = ripple.Age + delta }).Where(ripple => ripple.Progress < 1)];
    }
}
