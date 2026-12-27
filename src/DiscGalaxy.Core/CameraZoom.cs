namespace DiscGalaxy.Core;

/// <summary>
/// How close the arena camera is (decision 0066): the player steps through the levels of <see cref="ZoomLook"/>, and the
/// view eases to the level picked.
/// </summary>
/// <param name="Level">The level picked, an index into <see cref="ZoomLook.Levels"/>: 0 is the closest view.</param>
/// <param name="Scale">Screen pixels per arena pixel now, on its way to the level's.</param>
public readonly record struct CameraZoom(int Level, double Scale)
{
    /// <summary>This near to the level, as a share of it, the view takes it exactly.</summary>
    private const double Settled = 0.001;

    /// <summary>The closest view: how every fight starts.</summary>
    public static CameraZoom Start(ZoomLook look)
    {
        return new CameraZoom(0, look.Levels[0]);
    }

    /// <summary>Picks a level some steps wider, or closer when negative; the closest and the widest are the ends.</summary>
    public CameraZoom Step(int wider, ZoomLook look)
    {
        return this with { Level = Math.Clamp(Level + wider, 0, look.Levels.Count - 1) };
    }

    /// <summary>
    /// Moves the view toward the level picked. After 1/rate seconds about 63% of the way is done, independent of the
    /// frame rate and in even ratios, so zooming in and out look alike.
    /// </summary>
    public CameraZoom Approach(ZoomLook look, double deltaSeconds)
    {
        // The levels can get fewer while the fight runs, when the art files are reloaded.
        var level = Math.Min(Level, look.Levels.Count - 1);
        var target = look.Levels[level];
        var share = 1 - Math.Exp(-look.Rate * Math.Max(0, deltaSeconds));
        var scale = Scale * Math.Pow(target / Scale, share);
        var settled = Math.Abs(scale - target) <= Settled * target;
        return new CameraZoom(level, settled ? target : scale);
    }
}
