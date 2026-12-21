using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The pointers to the targets' missiles out of view (decision 0047): a red dart each at the screen's edge toward the
/// missile, larger and brighter the nearer it is to the ship, so a missile from off the screen is no surprise. Hidden in
/// the tactical pause and once the fight is decided.
/// </summary>
public partial class MissilePointers : Control
{
    private const float EdgeMargin = 12;

    /// <summary>Length of the dart to a missile <see cref="FarDistance"/> away or farther, in screen pixels.</summary>
    private const float SmallestDart = 12;

    /// <summary>How strong the dart to such a missile is.</summary>
    private const float FaintestDart = 0.45f;

    /// <summary>World pixels from the ship from which a missile's dart grows no smaller.</summary>
    private const double FarDistance = 1200;

    /// <summary>World pixels from the ship at which a missile's dart is as large as it gets: about where it comes into view.</summary>
    private const double NearDistance = 400;

    private static readonly Color DartColor = new(1f, 0.3f, 0.25f);

    private IReadOnlyList<HostileMissile> _missiles = [];

    private Vec2 _ship;

    /// <summary>How many missiles the darts pointed to when it was last drawn; read by the rocket boat check.</summary>
    public int Pointing { get; private set; }

    /// <param name="active">False in the tactical pause and once the fight is decided.</param>
    public void Show(Fight fight, bool active)
    {
        _missiles = active ? fight.HostileMissiles : [];
        _ship = fight.Ship.Motion.Position;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Pointing = 0;
        foreach (var missile in _missiles)
        {
            if (EdgeSpot.Toward(this, missile.Shape, EdgeMargin) is not { } spot)
            {
                continue;
            }

            var distance = (missile.Position - _ship).Length;
            var nearness = (float)Mathf.Clamp((FarDistance - distance) / (FarDistance - NearDistance), 0, 1);
            var color = DartColor with { A = Mathf.Lerp(FaintestDart, 1, nearness) };
            Dart.Draw(this, spot.Tip, spot.Along, color, Mathf.Lerp(SmallestDart, Dart.Size, nearness));
            Pointing++;
        }
    }
}
