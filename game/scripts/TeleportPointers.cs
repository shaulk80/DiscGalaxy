using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The pointers to the targets' teleport marks out of view (decision 0060): a dart each at the screen's edge toward the spot,
/// in the color of the marks and growing until the landing, so an enemy that lands off the screen is no surprise. Hidden in
/// the tactical pause and once the fight is decided.
/// </summary>
public partial class TeleportPointers : Control
{
    private const float EdgeMargin = 12;

    /// <summary>Length of the dart as the mark appears, in screen pixels.</summary>
    private const float SmallestDart = 14;

    private IReadOnlyList<TeleportMark> _marks = [];

    /// <summary>How many marks the darts pointed to when it was last drawn; read by the marksman check.</summary>
    public int Pointing { get; private set; }

    /// <param name="active">False in the tactical pause and once the fight is decided.</param>
    public void Show(Fight fight, bool active)
    {
        _marks = active ? TeleportMark.Of(fight.Targets) : [];
        QueueRedraw();
    }

    public override void _Draw()
    {
        Pointing = 0;
        foreach (var mark in _marks)
        {
            if (EdgeSpot.Toward(this, mark.Shape, EdgeMargin) is not { } spot)
            {
                continue;
            }

            var color = ArtStore.Current.Teleport.Color.ToGodot();
            Dart.Draw(this, spot.Tip, spot.Along, color, Mathf.Lerp(SmallestDart, Dart.Size, (float)mark.Progress));
            Pointing++;
        }
    }
}
