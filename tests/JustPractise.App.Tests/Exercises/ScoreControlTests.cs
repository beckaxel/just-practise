using Avalonia;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Tests.Exercises;

public sealed class ScoreControlTests
{
    private static Size Measure(int up, int down, int eventsPerBar, Size area)
    {
        var bar = new ScoreBar([.. Enumerable.Range(0, eventsPerBar).Select(i => new ScoreEvent(i * 8 / eventsPerBar, 8 / eventsPerBar, new WrittenNote(30, 0), null, false))]);
        var control = new ScoreControl { TwoLineArea = area, Score = new ScaleScore(0, [.. Enumerable.Repeat(bar, up + down)], up) };
        control.Measure(Size.Infinity);
        return control.DesiredSize;
    }

    [Theory]
    [InlineData(702, 243)]
    [InlineData(1170, 603)]
    public void LongScalesStayInTwoLinesOfTheSameSize(double width, double height)
    {
        var area = new Size(width, height);
        var expected = Measure(2, 2, 4, area);
        Assert.True(expected.Height <= height);

        Assert.Equal(expected, Measure(1, 1, 4, area));
        Assert.Equal(expected, Measure(4, 4, 8, area));
        Assert.Equal(expected, Measure(8, 8, 4, area));
    }

    [Fact]
    public void WhereNotesWouldCollideTheScoreGetsWiderInsteadOfHigher()
    {
        var area = new Size(370, double.PositiveInfinity);
        var small = Measure(2, 2, 4, area);
        var wide = Measure(8, 8, 4, area);

        Assert.Equal(370, small.Width);
        Assert.True(wide.Width > 370);
        Assert.Equal(small.Height, wide.Height);
    }
}
