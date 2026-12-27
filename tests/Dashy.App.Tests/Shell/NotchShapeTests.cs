using System.Windows;
using Dashy.App.Shell;
using Dashy.Core.Notch;

namespace Dashy.App.Tests.Shell;

public class NotchShapeTests
{
    [Theory]
    [InlineData(144, 32)]
    [InlineData(624, 200)]
    [InlineData(120, 4)]
    [InlineData(120, 0.5)]
    [InlineData(20, 200)]
    public void Fills_exactly_the_space_it_is_given(double width, double height)
    {
        var bounds = NotchShape.Create(width, height).Bounds;

        Assert.Equal(0, bounds.X, 3);
        Assert.Equal(0, bounds.Y, 3);
        Assert.Equal(width, bounds.Width, 3);
        Assert.Equal(height, bounds.Height, 3);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    public void Is_empty_without_space(double width, double height) =>
        Assert.True(NotchShape.Create(width, height).IsEmpty());

    [Fact]
    public void Flares_out_at_the_top_and_curves_in_at_the_bottom()
    {
        var shape = NotchShape.Create(144, 32);

        Assert.True(shape.FillContains(new Point(4, 0.3)), "flare touches the screen edge");
        Assert.False(shape.FillContains(new Point(4, 10)), "area beside the notch lets clicks through");
        Assert.False(shape.FillContains(new Point(13, 31)), "bottom corner is curved");
        Assert.True(shape.FillContains(new Point(72, 31)), "bottom edge is straight in the middle");
    }

    [Fact]
    public void Every_state_fits_in_the_window()
    {
        foreach (var state in Enum.GetValues<NotchState>())
        {
            var size = NotchLayout.SizeOf(state);
            Assert.True(size.Width <= NotchLayout.Largest.Width && size.Height <= NotchLayout.Largest.Height, state.ToString());
        }
    }
}
