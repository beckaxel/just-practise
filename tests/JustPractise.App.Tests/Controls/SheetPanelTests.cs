using Avalonia;
using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Tests.Controls;

public sealed class SheetPanelTests
{
    private readonly Border _content = new();
    private readonly Border _sheet = new() { Child = new Border { Height = 300 } };

    private void Lay(double height)
    {
        var panel = new SheetPanel { Children = { _content, _sheet } };
        panel.Measure(new Size(900, height));
        panel.Arrange(new Rect(0, 0, 900, height));
    }

    [Fact]
    public void WithEnoughHeightTheContentMakesRoom()
    {
        Lay(300 + SheetPanel.MinContentHeight);
        Assert.Equal((SheetPanel.MinContentHeight, SheetPanel.MinContentHeight, 300), (_content.Bounds.Height, _sheet.Bounds.Y, _sheet.Bounds.Height));
        Assert.DoesNotContain("over", _sheet.Classes);
    }

    [Fact]
    public void WithLessHeightTheSheetCoversTheContentWithoutMovingIt()
    {
        Lay(299 + SheetPanel.MinContentHeight);
        Assert.Equal((299 + SheetPanel.MinContentHeight, SheetPanel.MinContentHeight - 1), (_content.Bounds.Height, _sheet.Bounds.Y));
        Assert.Contains("over", _sheet.Classes);
    }

    [Fact]
    public void TheSheetIsNeverHigherThanThePanel()
    {
        Lay(200);
        Assert.Equal((200, 0), (_content.Bounds.Height, _sheet.Bounds.Y));
        Assert.Equal(200, _sheet.DesiredSize.Height);
    }

    [Fact]
    public void AClosedSheetTakesNoHeight()
    {
        _sheet.IsVisible = false;
        Lay(700);
        Assert.Equal(700, _content.Bounds.Height);
    }
}
