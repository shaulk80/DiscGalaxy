using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the hull bars below the damaged ships (decision 0064) over the arena and all ships; which ships have one is
/// decided in Core (<see cref="HullBar"/>), and how they look is in game/data/art/hull-bar.json (<see cref="HullBarLook"/>).
/// None show in the tactical pause, whose marks have hull bars of their own (<see cref="TargetMarks"/>).
/// </summary>
public partial class HullBarLayer : Node2D
{
    /// <summary>Pixels the dark backing reaches past the bar on every side.</summary>
    private const float BackingMargin = 1;

    /// <summary>The bars on the screen now; read by the fight HUD check.</summary>
    public IReadOnlyList<HullBar> Shown { get; private set; } = [];

    /// <summary>The data of the player's hull, for its reach and full hull points. Set by the arena screen; no bars show without it.</summary>
    public ShipParameters? Ship { get; set; }

    /// <summary>Which ships' bars the player wants to see; set by the arena screen.</summary>
    public HullBarChoice Choice { get; set; } = HullBarChoice.All;

    public void Show(Fight fight)
    {
        Shown = fight.Paused || Ship is null ? [] : HullBar.Of(fight, Ship, Choice);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var art = ArtStore.Current;
        foreach (var bar in Shown)
        {
            DrawBar(bar, art.HullBar, FillColor(bar, art));
        }
    }

    private static Color FillColor(HullBar bar, ArtLooks art)
    {
        return bar.Kind switch
        {
            HullBarKind.Repaired => art.Repair,
            HullBarKind.Player => (bar.IsLow ? art.HullBar.PlayerLow : art.HullBar.Player).ToGodot(),
            _ => art.HullBar.Target.ToGodot(),
        };
    }

    /// <summary>The hull left from the left end, then the hull lost, fainter: black would not show over the sky, and the bar would look short and off center. The dark backing is for the star and the planet, where both parts would fade into the ground (decision 0073).</summary>
    private void DrawBar(HullBar bar, HullBarLook look, Color fill)
    {
        var center = bar.Center.ToGodot();
        var length = (float)look.Length(bar.Radius);
        var left = length * (float)bar.Fraction;
        var start = center + new Vector2(-length / 2, (float)(bar.Radius + look.Gap));
        var height = (float)look.Height;
        DrawRect(new Rect2(start, length, height).Grow(BackingMargin), Colors.Black with { A = (float)look.Backing });
        DrawRect(new Rect2(start, left, height), fill with { A = (float)look.Strength });
        DrawRect(new Rect2(start.X + left, start.Y, length - left, height), fill with { A = (float)look.LostStrength });
    }
}
