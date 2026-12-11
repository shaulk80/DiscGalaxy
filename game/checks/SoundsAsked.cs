using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// Collects the ids of the sounds a fight's steps ask for (<see cref="FightSounds.Of"/>), so a check can tell that an
/// event it saw also sounded. Starts collecting when made.
/// </summary>
public sealed class SoundsAsked
{
    private readonly HashSet<string> _ids = [];

    public SoundsAsked(FightNode fight)
    {
        var catalog = DataFiles.LoadSounds();
        if (catalog.Error is not null)
        {
            GD.PushError($"The sound data did not load, so no round sounds heavy: {catalog.Error}");
        }

        var heavyRoundDamage = catalog.Value?.HeavyRoundDamage ?? double.MaxValue;
        fight.Stepped += step => _ids.UnionWith(FightSounds.Of(step, heavyRoundDamage).Select(cue => cue.Sound));
    }

    /// <summary>Reports each wanted id as asked for or missing; true when all were asked for.</summary>
    public bool Report(string what, params string[] wanted)
    {
        var missing = wanted.Where(id => !_ids.Contains(id)).ToList();
        var detail = missing.Count == 0 ? "all asked for" : $"missing {string.Join(", ", missing)}";
        return CheckTools.Report(missing.Count == 0, $"Sounds of {what} ({string.Join(", ", wanted)}): {detail}.");
    }
}
