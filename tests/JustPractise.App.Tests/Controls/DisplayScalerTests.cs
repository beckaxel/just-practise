using Avalonia;
using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Tests.Controls;

public sealed class DisplayScalerTests
{
    [Theory]
    [InlineData(1, 1280, 720)]
    [InlineData(0.8, 1600, 900)]
    [InlineData(1.25, 1024, 576)]
    public void TheContentGetsMoreRoomTheSmallerItIsShown(double scale, double width, double height)
    {
        var content = new Border();
        var scaler = new DisplayScaler { Scale = scale, Child = content };
        scaler.Measure(new Size(1280, 720));
        scaler.Arrange(new Rect(0, 0, 1280, 720));
        Assert.Equal((width, height), (Math.Round(content.Bounds.Width), Math.Round(content.Bounds.Height)));
    }
}
