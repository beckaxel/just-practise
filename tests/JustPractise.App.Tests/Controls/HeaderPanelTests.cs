using Avalonia;
using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Tests.Controls;

public sealed class HeaderPanelTests
{
    [Theory]
    [InlineData(1400)]
    [InlineData(944)] // das kleinste Fenster
    public void TheMiddleBlockIsExactlyInTheMiddle(double width)
    {
        var left = new Border { Child = new Border { Width = 190, Height = 40 } };
        var middle = new Border { MinWidth = 172, MaxWidth = 340 };
        var right = new Border { MinWidth = 224, MaxWidth = 356 };
        var panel = new HeaderPanel { Children = { left, middle, right } };
        panel.Measure(new Size(width, 60));
        panel.Arrange(new Rect(0, 0, width, 60));

        Assert.Equal(width / 2, middle.Bounds.Center.X, tolerance: 0.5); // gerundet auf ganze Pixel
        Assert.Equal((0, width), (left.Bounds.Left, right.Bounds.Right));
        Assert.True(middle.Bounds.Left >= left.Bounds.Right && middle.Bounds.Right <= right.Bounds.Left);
        Assert.InRange(middle.Bounds.Width, 172, 340);
    }
}
