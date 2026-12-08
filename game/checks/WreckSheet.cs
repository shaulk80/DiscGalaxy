using System.Collections.Generic;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// A sheet for a look at the wrecks (<see cref="WreckCheck"/>): a row per hull, its wreck at several ages from the
/// break to fading out, drawn by the style's painter on the arena's background.
/// </summary>
public partial class WreckSheet : Node2D
{
    private const float RowHeight = 115;

    private const float ColumnWidth = 400;

    private static readonly Vector2 FirstCell = new(200, 70);

    /// <summary>The ages shown, as shares of the wreck's time.</summary>
    private static readonly float[] Ages = [0.02f, 0.2f, 0.6f];

    public IReadOnlyList<SheetRow> Rows { get; set; } = [];

    public override void _Draw()
    {
        var painter = StylePainters.Current;
        DrawRect(GetViewportRect(), painter.Background);
        for (var row = 0; row < Rows.Count; row++)
        {
            for (var column = 0; column < Ages.Length; column++)
            {
                var place = FirstCell + new Vector2(column * ColumnWidth, row * RowHeight);
                var mark = new FadingMark(place, Rows[row].Reach, Ages[column] * HitEffects.WreckSeconds, HitEffects.WreckSeconds);
                painter.DrawWreck(this, new Wreck(mark, Rows[row].SpriteId, 0, Vector2.Zero, Rows[row].SpriteId == ArtSprites.ShipId, Rows[row].Shards));
            }
        }
    }
}
