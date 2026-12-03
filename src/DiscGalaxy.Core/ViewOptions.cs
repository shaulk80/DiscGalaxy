namespace DiscGalaxy.Core;

/// <summary>
/// The camera and visual style the arena shows, and whether dust specks draw speed trails. Camera and style
/// can be stepped to the next candidate, wrapping around. The default is the owner's pick (decision 0003).
/// </summary>
public readonly record struct ViewOptions(CameraMode Camera, VisualStyle Style, bool DustTrails)
{
    public static ViewOptions Default { get; } = new(CameraMode.NorthUpLead, VisualStyle.LineArt, false);

    public ViewOptions WithNextCamera()
    {
        return this with { Camera = NextOf(Camera) };
    }

    public ViewOptions WithNextStyle()
    {
        return this with { Style = NextOf(Style) };
    }

    public ViewOptions WithTrailsToggled()
    {
        return this with { DustTrails = !DustTrails };
    }

    private static T NextOf<T>(T value)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        var index = Array.IndexOf(values, value);
        return values[(index + 1) % values.Length];
    }
}
