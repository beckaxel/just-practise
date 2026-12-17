using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Tuner;

public sealed class PitchHistoryTests
{
    [Fact]
    public void KeepsTheLastSeconds()
    {
        var history = new PitchHistory();
        for (var i = 0; i <= 130; i++)
        {
            history.Advance(TimeSpan.FromMilliseconds(100));
            history.Add(69, i);
        }

        Assert.Equal(PitchHistory.Length + PitchHistory.Reserve, history.Now - history.Points[0].At);
        Assert.Equal(20, history.Points[0].Cents);
        history.Clear();
        Assert.Empty(history.Points);
    }

    [Fact]
    public void RunsOnWithoutANote()
    {
        var history = new PitchHistory();
        history.Add(69, 0);
        history.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(TimeSpan.FromSeconds(5), history.Now - Assert.Single(history.Points).At);

        history.Advance(TimeSpan.FromSeconds(7));
        Assert.Empty(history.Points);
    }
}
