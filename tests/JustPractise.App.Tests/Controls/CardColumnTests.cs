using Avalonia;
using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Tests.Controls;

public sealed class CardColumnTests
{
    private readonly Border _above = new() { Height = 80 };
    private readonly Border _filler = new();
    private readonly Border _below = new() { Height = 100 };

    private CardColumn Lay(double viewport)
    {
        var column = new CardColumn { Filler = _filler, ViewportHeight = viewport };
        column.Children.AddRange([_above, _filler, _below]);
        Update(column);
        return column;
    }

    private static void Update(CardColumn column)
    {
        column.Measure(new Size(600, double.PositiveInfinity));
        column.Arrange(new Rect(column.DesiredSize.WithWidth(600)));
    }

    [Fact]
    public void TheFillerTakesTheHeightTheOthersLeave()
    {
        var column = Lay(800);
        Assert.Equal((800, 80, 620, 700), (column.Bounds.Height, _filler.Bounds.Y, _filler.Bounds.Height, _below.Bounds.Y));

        _above.IsVisible = false; // ein Werkzeug ausgeblendet
        Update(column);
        Assert.Equal((0, 700), (_filler.Bounds.Y, _filler.Bounds.Height));
    }

    [Fact]
    public void WithoutEnoughHeightTheColumnGrowsBeyondTheViewport()
    {
        var column = Lay(300);
        Assert.Equal((180 + CardColumn.MinFillHeight, CardColumn.MinFillHeight), (column.Bounds.Height, _filler.Bounds.Height));
    }

    [Theory]
    [InlineData(150, 400, 1.5)]
    [InlineData(1000, 1000, 2)]
    [InlineData(50, 50, 1)]
    public void GrowsOnlyAsFarAsThereIsRoom(double width, double height, double scale) =>
        Assert.Equal(scale, Growing.ScaleFor(new Size(100, 100), new Size(width, height), 2));
}
