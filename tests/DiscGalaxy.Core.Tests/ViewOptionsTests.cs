using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ViewOptionsTests
{
    [Theory]
    [InlineData(CameraMode.NorthUp, CameraMode.NorthUpLead)]
    [InlineData(CameraMode.NorthUpLead, CameraMode.ShipUp)]
    [InlineData(CameraMode.ShipUp, CameraMode.NorthUp)]
    public void Next_camera_steps_through_all_modes_and_keeps_the_rest(CameraMode current, CameraMode expected)
    {
        var options = new ViewOptions(current, VisualStyle.PixelArt, true);

        var next = options.WithNextCamera();

        Assert.Equal(new ViewOptions(expected, VisualStyle.PixelArt, true), next);
    }

    [Theory]
    [InlineData(VisualStyle.LineArt, VisualStyle.FlatShapes)]
    [InlineData(VisualStyle.FlatShapes, VisualStyle.PixelArt)]
    [InlineData(VisualStyle.PixelArt, VisualStyle.LineArt)]
    public void Next_style_steps_through_all_styles_and_keeps_the_rest(VisualStyle current, VisualStyle expected)
    {
        var options = new ViewOptions(CameraMode.ShipUp, current, true);

        var next = options.WithNextStyle();

        Assert.Equal(new ViewOptions(CameraMode.ShipUp, expected, true), next);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Toggling_trails_flips_only_the_trails(bool current, bool expected)
    {
        var options = new ViewOptions(CameraMode.ShipUp, VisualStyle.FlatShapes, current);

        var next = options.WithTrailsToggled();

        Assert.Equal(new ViewOptions(CameraMode.ShipUp, VisualStyle.FlatShapes, expected), next);
    }

    [Fact]
    public void Default_is_the_pick_of_decision_0003()
    {
        Assert.Equal(new ViewOptions(CameraMode.NorthUpLead, VisualStyle.LineArt, false), ViewOptions.Default);
    }
}
