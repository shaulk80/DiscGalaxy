using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Draws a heavy moment of a fight over and over for <see cref="BurstLoadCheck"/>: three kills of practice-drone size
/// and six missile blasts around a point, each at its own age and starting again when it ends, as when a swarm of
/// missiles breaks a group of drones.
/// </summary>
public partial class BurstOverlay : Node2D
{
    private const int Kills = 3;

    private const int Blasts = 6;

    /// <summary>A practice drone's reach, the size of its kill.</summary>
    private const float KillSize = 32;

    /// <summary>The swarm missile's and the blast missile's blast radius.</summary>
    private static readonly float[] BlastSizes = [40, 70];

    private double _clock;

    /// <summary>The world point the bursts sit around.</summary>
    public Vector2 Center { get; set; }

    public override void _Process(double delta)
    {
        _clock += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var painter = StylePainters.Current;
        for (var kill = 0; kill < Kills; kill++)
        {
            var age = Age(kill, Kills, ExplosionArt.Seconds);
            var mark = new FadingMark(Spot(kill, Kills, 60), KillSize, age, ExplosionArt.Seconds);
            painter.DrawExplosion(this, new Explosion(mark, Vector2.Zero, (ulong)(kill + 1)));
        }

        for (var blast = 0; blast < Blasts; blast++)
        {
            var age = Age(blast, Blasts, BlastArt.Seconds);
            painter.DrawBlast(this, new FadingMark(Spot(blast, Blasts, 130), BlastSizes[blast % BlastSizes.Length], age, BlastArt.Seconds));
        }
    }

    /// <summary>The age of one of several effects, spread evenly over its time so some are always young.</summary>
    private double Age(int index, int count, double seconds)
    {
        return (_clock + (seconds * index / count)) % seconds;
    }

    private Vector2 Spot(int index, int count, float distance)
    {
        return Center + (Vector2.Right.Rotated(Mathf.Tau * index / count) * distance);
    }
}
