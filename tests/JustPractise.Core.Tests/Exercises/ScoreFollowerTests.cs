using JustPractise.Core.Exercises;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ScoreFollowerTests
{
    private readonly ScoreFollower _follower = new();

    /// <summary>Der Schlag bei 120 BPM; <paramref name="late"/> Sekunden danach fragt die Oberfläche.</summary>
    private int? At(int beat, int beatsInBar, double late = 0) =>
        _follower.Observe(beat * 24000L, beat % beatsInBar, beatsInBar, 120, TimeSpan.FromSeconds((beat * 0.5) + late));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(7)]
    public void CountsBeatsInEveryMeter(int beatsInBar)
    {
        for (var beat = 0; beat < 20; beat++)
        {
            Assert.Equal(2 * beat, At(beat, beatsInBar));
            Assert.Equal((2 * beat) + 1, At(beat, beatsInBar, late: 0.3));
        }
    }

    [Fact]
    public void WaitsForTheFirstBeatOfTheBar()
    {
        Assert.Null(At(2, 4));
        Assert.Null(At(3, 4));
        Assert.Equal(0, At(4, 4));
        _follower.Restart();
        Assert.Null(At(4, 4, late: 0.1)); // diese Eins ist schon vorbei
        Assert.Null(At(5, 4));
    }

    [Fact]
    public void CatchesUpWithAMissedBeat()
    {
        Assert.Equal(0, _follower.Observe(0, 0, 4, 240, TimeSpan.Zero));
        Assert.Equal(4, _follower.Observe(24000, 2, 4, 240, TimeSpan.FromSeconds(0.4)));
    }

    [Fact]
    public void StartsOverWhenNobodyLookedOrTheMeterChanges()
    {
        Assert.Equal(0, At(0, 4));
        Assert.Equal(2, At(1, 4));
        Assert.Null(At(6, 4));
        Assert.Null(At(7, 4));
        Assert.Equal(0, At(8, 4));
        Assert.Equal(0, At(9, 3));
    }
}
