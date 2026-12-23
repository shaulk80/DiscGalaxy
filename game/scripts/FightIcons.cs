using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>The small icons of the fight list: a symbol for each group, and for a fight the ships it brings.</summary>
public static class FightIcons
{
    public static Control Of(FightGroup group)
    {
        return Symbol(group switch
        {
            FightGroup.Training => Glyph.Target,
            FightGroup.Mixed => Glyph.ManyShips,
            FightGroup.Random => Glyph.Die,
            _ => Glyph.OneShip,
        });
    }

    /// <summary>A ship per kind the fight brings; a symbol for a random fight and the custom fight, whose ships are not known yet.</summary>
    public static IReadOnlyList<Control> Of(FightPreview preview)
    {
        if (preview.Fight.HasRandomStarts)
        {
            return [Symbol(preview.Fight.Custom is null ? Glyph.Die : Glyph.Sliders)];
        }

        return [.. preview.Roster.Select(Ship)];
    }

    private static Control Ship(RosterLine line)
    {
        var icon = new RosterIcon();
        icon.Setup(line, PickButton.IconSize);
        return icon;
    }

    private static Control Symbol(Glyph glyph)
    {
        var icon = new GlyphIcon();
        icon.Setup(glyph, PickButton.IconSize);
        return icon;
    }
}
